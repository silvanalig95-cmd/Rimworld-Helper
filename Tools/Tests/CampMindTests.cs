using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// A camp's mind, the first part of the NPC mind (the player, 5 December 2026: "that their action should make kind of
/// sense", "I'm hungry, I don't have food, I need to fish", "I have cut a bunch of trees nearby, now maybe I'm going to slow
/// down a bit", "maybe one wants to explore a cave ... or tame a special animal on the map and then actually tame it";
/// Camps/CampMindMath.cs, CampMind.cs, CampTrips.cs). Checked: their food counted in days for their mouths and how short
/// they are, how many go for it and by what they're best at, a stay of an ordinary camp that brought enough going out only
/// near its end; the day's felling slowed once a morning as the grove thins, and said once; the why in the Doing line and
/// its words; a trip now and then (the hours, the odds, who goes and where, a wild animal worth taming by the game's odds,
/// the animal turning on them at the game's own risk at most, a fall in a cave now and then on an arm or a leg); and the
/// mod's side: what is saved, the order of their needs before their own choice, the colony's terms kept, nothing they were
/// at broken off for a trip, the lines said now and then.
/// </summary>
public static class CampMindTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "camp mind: " + what);
        }

        bool Near(float a, float b, float eps = 0.001f) => Math.Abs(a - b) <= eps;

        // ---------------- Their food ----------------

        C(Near(CampMindMath.Meals(3, 2, 10, 5f), 3 + 2 + 10 + 10f), "the meals they have: carried, cooked at the fire, their provisions, and raw food at half a meal's worth a meal");
        C(Near(CampMindMath.Meals(-1, -4, -2, -3f), 0f), "nothing counted below none");
        C(Near(CampMindMath.FoodDays(12.8f, 6, 2), 1f), "six grown and two children eat 12.8 meals a day: that many is a day's food");
        C(CampMindMath.FoodDays(0f, 0, 0) >= 90f && CampMindMath.FoodDays(5f, 0, 0) >= 90f, "nobody to feed: never short");
        C(Near(CampMindMath.FoodDays(-5f, 4, 0), 0f), "no food is no days, not fewer");
        C(Near(CampMindMath.FoodWanted(0f), 1f) && Near(CampMindMath.FoodWanted(1f), 2f) && Near(CampMindMath.FoodWanted(9f), 3f),
            "the food they want in hand: the rest of the stay and a day for the road, a day at least and three at most");
        C(Near(CampMindMath.FoodUrgency(3f, 9f), 0f) && Near(CampMindMath.FoodUrgency(0f, 9f), 1f) && Near(CampMindMath.FoodUrgency(10f, 2f), 0f),
            "not short with what they want in hand, fully short with nothing");
        bool falls = true;
        for (float d = 0f; d < 3f; d += 0.1f)
            if (CampMindMath.FoodUrgency(d + 0.1f, 5f) > CampMindMath.FoodUrgency(d, 5f)) falls = false;
        C(falls, "the more food, the less short, never the other way");
        C(CampMindMath.FoodHands(CampMindMath.FoodOneGoes - 0.01f, 6) == 0, "a little short: nobody leaves what they'd do for it");
        C(CampMindMath.FoodHands(0.5f, 6) == 1 && CampMindMath.FoodHands(0.8f, 4) == 2 && CampMindMath.FoodHands(0.8f, 6) == 3,
            "a third short, one goes; two thirds short, two, or three of six hands");
        C(CampMindMath.FoodHands(1f, 1) == 1 && CampMindMath.FoodHands(1f, 0) == 0, "never more than their hands");
        bool handsGrow = true;
        for (float u = 0f; u < 1f; u += 0.05f)
            if (CampMindMath.FoodHands(u + 0.05f, 6) < CampMindMath.FoodHands(u, 6)) handsGrow = false;
        C(handsGrow, "more short, never fewer hands");
        C(CampMindMath.FoodWorkMore(0.2f, 8) == 0 && CampMindMath.FoodWorkMore(1f, 8) == 4 && CampMindMath.FoodWorkMore(0.4f, 1) >= 1 && CampMindMath.FoodWorkMore(1f, 0) == 0,
            "the day's food work raised by how short they are and the mouths to feed, at least once when short");

        var order = CampMindMath.FoodOrder(3, 8, 5);
        C(order[0] == CampLabour.Fish && order[1] == CampLabour.Gather && order[2] == CampLabour.Hunt, "the food work they're best at first: a good fisher fishes");
        order = CampMindMath.FoodOrder(4, 4, 4);
        C(order[0] == CampLabour.Hunt && order[1] == CampLabour.Fish && order[2] == CampLabour.Gather, "even: a hunt, then a catch, then gathering");
        order = CampMindMath.FoodOrder(-1, 2, 0);
        C(order[0] == CampLabour.Fish && order[2] == CampLabour.Hunt, "one who can't hunt tries it last");
        bool permutations = true;
        for (int h = -1; h <= 3; h++)
        for (int f = -1; f <= 3; f++)
        for (int g = -1; g <= 3; g++)
        {
            var o = CampMindMath.FoodOrder(h, f, g);
            int Skill(CampLabour w) => w == CampLabour.Hunt ? h : w == CampLabour.Fish ? f : g;
            if (o.Distinct().Count() != 3 || Skill(o[0]) < Skill(o[1]) || Skill(o[1]) < Skill(o[2])) permutations = false;
        }
        C(permutations, "always each food work once, the better first");

        // An ordinary camp's stay: six grown and two children for seven days, with the provisions they bring (CampTracker:
        // 1.6 meals each a day of the stay), eating their meals as they go. They go for food only near the end.
        {
            int adults = 6, children = 2;
            float stay = 7f, meals = (adults + children) * stay * 1.6f, eat = adults * CampMindMath.MealsPerAdultDay + children * CampMindMath.MealsPerChildDay;
            int firstShort = -1;
            for (int day = 0; day < 7; day++)
            {
                float days = CampMindMath.FoodDays(Math.Max(0f, meals - eat * day), adults, children);
                if (CampMindMath.FoodHands(CampMindMath.FoodUrgency(days, stay - day), adults) > 0)
                {
                    firstShort = day;
                    break;
                }
            }
            C(firstShort >= 5, "a camp that brought enough food for its stay goes out for food only in its last days (day " + firstShort + ")");
            float poor = (adults + children) * stay * 0.5f;
            C(CampMindMath.FoodHands(CampMindMath.FoodUrgency(CampMindMath.FoodDays(poor - eat * 2, adults, children), stay - 2), adults) > 0,
                "a camp that came with too little goes out for food within its first days");
        }

        // ---------------- The grove by their camp ----------------

        C(Near(CampMindMath.Thinned(0, 50), 0f) && Near(CampMindMath.Thinned(10, 40), 0.2f) && Near(CampMindMath.Thinned(5, 0), 1f), "the share of the grove they have felled");
        C(Near(CampMindMath.ChopFactor(0f), 1f) && Near(CampMindMath.ChopFactor(CampMindMath.ThinStarts), 1f) && Near(CampMindMath.ChopFactor(CampMindMath.ThinMost), 0.25f)
          && Near(CampMindMath.ChopFactor(0.9f), 0.25f), "all the day's felling until a sixth is gone, a quarter of it once a third is");
        bool slows = true;
        for (float t = 0f; t < 1f; t += 0.02f)
            if (CampMindMath.ChopFactor(t + 0.02f) > CampMindMath.ChopFactor(t) + 1e-5f) slows = false;
        C(slows, "the thinner the grove, the less felling, never more");
        C(CampMindMath.ChopsAfter(0, 0f) == 0 && CampMindMath.ChopsAfter(8, 0f) == 8 && CampMindMath.ChopsAfter(8, 0.5f) == 2 && CampMindMath.ChopsAfter(1, 0.5f) == 1,
            "the day's felling after the thinning, one tree at least while the grove isn't bare");
        C(CampMindMath.ChopsAfter(1, 0.6f) == 0 && CampMindMath.ChopsAfter(8, 0.95f) == 2, "a bare grove: a tree planned left standing, a quarter of more");
        C(CampMindMath.NoticesThinned(0.2f, false) && !CampMindMath.NoticesThinned(0.19f, false) && !CampMindMath.NoticesThinned(0.9f, true), "said once, when a fifth is gone");
        {
            // A wood's edge of 150 trees, eight felled a day as planned: the slowing taken once each morning.
            int grove = 150, felled = 0, planned = 8;
            var days = new List<int>();
            for (int day = 0; day < 7; day++)
            {
                int today = CampMindMath.ChopsAfter(planned, CampMindMath.Thinned(felled, grove - felled));
                days.Add(today);
                felled += today;
            }
            C(days[0] == planned && days.Last() < planned && days.Last() >= 1 && felled < planned * 7, "over a week the felling slows as the grove thins (" + string.Join(", ", days) + ")");
            // The same, taken again each hour of a day (as the first version did): the day's felling would fall to a tree at once.
            int hourly = planned;
            for (int hour = 0; hour < 24; hour++) hourly = CampMindMath.ChopsAfter(hourly, 0.25f);
            C(hourly == 1 && CampMindMath.ChopsAfter(planned, 0.25f) > 1, "taken once a day, not each hour: hourly it would fall to one tree");
        }

        // ---------------- Why ----------------

        C(CampMindMath.WhyKey(CampNeed.Food, 0.2f) == "CC_CampMind_Why_NoFood" && CampMindMath.WhyKey(CampNeed.Food, 1f) == "CC_CampMind_Why_FoodDay"
          && CampMindMath.WhyKey(CampNeed.Food, 2f) == "CC_CampMind_Why_FoodDays", "their food in words: out of it, a day's, some days'");
        C(CampMindMath.WhyKey(CampNeed.Tend, 1f) == "CC_CampMind_Why_Tend" && CampMindMath.WhyKey(CampNeed.Store, 1f) == "CC_CampMind_Why_Store" && CampMindMath.WhyKey(CampNeed.None, 1f) == null,
            "one of them hurt, their goods lying loose; nothing for their own choice");
        C(NpcDoingMath.WithWhy("At their camp: hunting deer.", "the camp has food for a day") == "At their camp: hunting deer (the camp has food for a day).",
            "the why in brackets before the line's full stop");
        C(NpcDoingMath.WithWhy("At their camp: hunting deer", "the camp has food for a day") == "At their camp: hunting deer (the camp has food for a day)", "a line with no full stop gets none");
        C(NpcDoingMath.WithWhy("At their camp: sitting.", null) == "At their camp: sitting." && NpcDoingMath.WithWhy("At their camp: sitting.", "  ") == "At their camp: sitting.",
            "no reason, the line as it was");
        C(NpcDoingMath.WithWhy(null, "the camp is out of food") == null && NpcDoingMath.WithWhy("", "x") == "", "no line, nothing made up");
        C(NpcDoingMath.WithWhy("Fishing.  ", " Cara is hurt ") == "Fishing (Cara is hurt).", "spaces trimmed");
        C(NpcDoingMath.HudLine("Activity", NpcDoingMath.WithWhy("At their camp: fishing.", "the camp is out of food")) == "Activity: <b>At their camp: fishing (the camp is out of food)</b>",
            "RimHUD's line keeps the why");

        // ---------------- Trips ----------------

        C(!CampMindMath.TripHour(CampMindMath.TripFirstHour - 1) && CampMindMath.TripHour(CampMindMath.TripFirstHour)
          && CampMindMath.TripHour(CampMindMath.TripFirstHour + CampMindMath.TripHoursADay - 1) && !CampMindMath.TripHour(CampMindMath.TripFirstHour + CampMindMath.TripHoursADay),
            "set off in the morning to the early afternoon, back before dark");
        float settled = CampMindMath.TripChanceHour(2f, true, false, false, false, 4);
        C(Near(settled * CampMindMath.TripHoursADay, CampMindMath.TripsPerDay) && CampMindMath.TripsPerDay <= 0.5f, "about one trip in two days once settled");
        C(CampMindMath.TripChanceHour(2f, false, false, false, false, 4) == 0f && CampMindMath.TripChanceHour(2f, true, true, false, false, 4) == 0f
          && CampMindMath.TripChanceHour(2f, true, false, true, false, 4) == 0f && CampMindMath.TripChanceHour(2f, true, false, false, true, 4) == 0f
          && CampMindMath.TripChanceHour(2f, true, false, false, false, 1) == 0f && CampMindMath.TripChanceHour(0.2f, true, false, false, false, 4) == 0f,
            "never while setting up or packing, uneasy with the colony, under threat, with one hand only, or just arrived");
        C(CampMindMath.TripMostTicks <= 30000 && CampMindMath.TripMostTicks >= 10000, "a trip given up after half a day at most");

        C(CampMindMath.TripFor(8, false, true, 0, 0.1) == CampTripKind.Tame && CampMindMath.TripFor(8, false, true, 0, 0.9) == CampTripKind.Explore,
            "one good with animals, with an animal worth it, mostly goes after it");
        C(CampMindMath.TripFor(8, false, false, 0, 0.1) == CampTripKind.Explore, "no animal worth it: a look round");
        C(CampMindMath.TripFor(CampMindMath.TameSkillMin - 1, false, true, 0, 0.1) == CampTripKind.Explore
          && CampMindMath.TripFor(CampMindMath.TameSkillMin - 2, true, true, 0, 0.1) == CampTripKind.Tame
          && CampMindMath.TripFor(CampMindMath.TameSkillMin - 3, true, true, 0, 0.1) == CampTripKind.Explore, "a tamer by their skill, or a little less with a passion for animals");
        C(CampMindMath.TripFor(15, true, true, CampMindMath.TamesMost, 0.1) == CampTripKind.Explore, "no more tames than a stay's");

        float plain = CampMindMath.TripPull(0, 0, false, false, 0);
        C(CampMindMath.TripPull(0, 0, false, true, 10) == 0f && CampMindMath.TripPull(0, 0, true, false, 10) == 0f, "never a child, nor their trader");
        C(CampMindMath.TripPull(-1, 0, false, false, 0) > plain && CampMindMath.TripPull(0, -1, false, false, 0) < plain && CampMindMath.TripPull(0, 1, false, false, 0) > plain,
            "the loner and the restless more, the lazy less");
        C(CampMindMath.TripPull(-1, -2, false, false, 0) > 0f && CampMindMath.TripPull(0, 0, false, false, 20) > plain, "every grown one may go; one good with animals a little more");

        C(CampMindMath.PlaceWeight(CampPlace.Cave) >= CampMindMath.PlaceWeight(CampPlace.Ruin) && CampMindMath.PlaceWeight(CampPlace.Tree) >= CampMindMath.PlaceWeight(CampPlace.Geyser)
          && CampMindMath.PlaceWeight(CampPlace.Water) < CampMindMath.PlaceWeight(CampPlace.Geyser), "a cave or a strange tree draws them most, the water's edge least");
        C(CampMindMath.PlaceWeight(CampPlace.None) == 0f && Enum.GetValues(typeof(CampPlace)).Cast<CampPlace>().Where(p => p != CampPlace.None).All(p => CampMindMath.PlaceWeight(p) > 0f),
            "every place may be chosen, nothing for none");
        C(CampMindMath.TripNear > 0f && CampMindMath.TripNear < CampMindMath.TripFar && CampMindMath.SeenWithin < CampMindMath.TripNear && CampMindMath.ExploredMost >= 4,
            "past their own ground, within reach; a place seen kept in mind, a few of them");

        // ---------------- Taming ----------------

        C(!CampMindMath.TameWorthy(900f, 1, true, 0.5f, 0f, 10), "never a beast that hunts people");
        C(!CampMindMath.TameWorthy(900f, 1, false, 1f, 0f, 10), "never one the game won't let anyone tame");
        C(!CampMindMath.TameWorthy(900f, 1, false, 0.5f, 8f, 7), "never beyond the tamer's skill");
        C(CampMindMath.TameWorthy(150f, 9, false, 0.5f, 0f, 5) && CampMindMath.TameWorthy(40f, 2, false, 0.5f, 0f, 5) && !CampMindMath.TameWorthy(40f, 3, false, 0.5f, 0f, 5),
            "something out of the common run: worth 150 silver, or one of two of its kind on the land");
        C(Near(CampMindMath.TameChance(0.3f, 0.5f), 0.15f) && Near(CampMindMath.TameChance(0f, 1f), 0.02f) && Near(CampMindMath.TameChance(3f, 2f), 0.95f)
          && Near(CampMindMath.TameChance(float.NaN, 1f), 0.02f), "a try by the game's odds, never sure and never hopeless");
        {
            // A fair tamer (a tame chance of 0.3) at an animal of middling wildness (factor 0.5): their tries in a stay.
            float miss = (float)Math.Pow(1f - CampMindMath.TameChance(0.3f, 0.5f), CampMindMath.TriesAGo * CampMindMath.GoesMost);
            C(1f - miss > 0.5f && 1f - miss < 0.99f, "a fair tamer more often than not brings a wild animal home in a stay, not always (" + (1f - miss).ToString("0.00") + ")");
        }
        C(Near(CampMindMath.TurnsChance(0.05f), 0.05f) && Near(CampMindMath.TurnsChance(0.9f), 0.2f) && Near(CampMindMath.TurnsChance(-1f), 0f),
            "a failed try turns the animal on them by the game's own chance for its kind, a fifth at most");
        C(CampMindMath.TamesMost >= 1 && CampMindMath.GoesMost >= 1 && CampMindMath.TriesAGo >= 1, "a few tries in a go, a go or two, a tame a stay");
        C(CampMindMath.CaveFallChance > 0f && CampMindMath.CaveFallChance <= 0.05f, "a fall in a cave now and then, rare (harm at the game's rate)");
        C(CampMindMath.SaysChance > 0f && CampMindMath.SaysChance < 0.5f, "a line said now and then when one takes a need on, not each time (the player)");

        // ---------------- The mod's side ----------------

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string camps = Path.Combine(root, "Source", "ColonyCouncil", "Camps");
        string Code(string f) => Regex.Replace(File.ReadAllText(Path.Combine(camps, f)), @"//[^\n]*", "");
        string mind = Code("CampMind.cs"), trips = Code("CampTrips.cs"), work = Code("CampWork.cs"), life = Code("CampLife.cs"), camp = Code("Camp.cs");

        C(camp.Contains("ExposeMind();") && new[] { "\"groveTold\"", "\"tames\"", "\"tameGoes\"", "\"tameTarget\", -1", "\"explored\", LookMode.Value" }.All(mind.Contains)
          && mind.Contains("explored ??= new List<IntVec3>()"), "what the camp keeps in mind is saved, and an old save gets an empty list");
        C(life.Contains("MindHour();") && life.Contains("ThinFelling();"), "the stock-taking each hour, the felling slowed each morning");
        C(Regex.Matches(mind, @"chopsToday\s*=").Count == 1 && mind.Contains("internal void ThinFelling()"), "the felling slowed in one place only, once a day");
        C(mind.Contains("if (termBoundary) huntCap = Math.Min(huntCap, 1);") && mind.Contains("if (termBoundary) gatherCap = Math.Min(gatherCap, 2);")
          && mind.Contains("ShareToday(CampLabour.Hunt)") && mind.Contains("ShareToday(CampLabour.Gather)"),
            "short of food, still within the land's share and the colony's terms");
        C(mind.Contains("kind.huntsPerDay > 0f || Calls(CampLabour.Hunt)") && mind.Contains("kind.work != \"fish\""), "a people who don't hunt aren't sent hunting; a fishing camp keeps to its own catch");
        C(mind.Contains("p.CurJob == s.job"), "the why shows only while they are at the job their need gave them");
        C(mind.Contains("pawn == Cook(camp)) return null;"), "their cook stays for supper once it is due, so what the others bring in is cooked");
        C(trips.Contains("if (want != null && Tameable(want)) return TameOk(want, tamer, skill, all) ? want : null;"),
            "their goes at the animal they want kept while it is on the land, not started over by one who can't tame it");
        C(new[] { "Plant_TreeAnima", "Plant_TreeGauranlen", "Plant_TreePolux", "Plant_TreeArchean", "Plant_TreeHarbinger", "AA_ElderAlienTree" }.All(trips.Contains)
          && trips.Contains("GetNamedSilentFail(name)"), "the strange trees of the game and the player's mods, by name, softly");

        int I(string what) => work.IndexOf(what, StringComparison.Ordinal);
        int jobFor = I("public static Job JobFor(");
        int tend = I("TendOwnJob(camp, pawn)"), errand = I("camp.ErrandJob(pawn)"), food = I("FoodNeedJob(camp, pawn, part)"), trip = I("camp.TripJob(pawn, part)"),
            chosen = I("return camp.Chosen(pawn, own, part);"), sleep = I("NpcRhythmMath.Sleeps(part");
        C(jobFor >= 0 && sleep > jobFor && tend > sleep && errand > tend && food > errand && trip > food && chosen > trip,
            "their own needs and turns first; then their hurt tended, errands, food while short, the one on a trip, and only then their own choice");
        C(work.Contains("camp.Serve(pawn, CampNeed.None);") && work.Contains("camp.Serve(pawn, CampNeed.Store,"), "the need chosen afresh with each job");
        C(!trips.Contains("EndCurrentJob"), "nothing they are at is broken off for a trip: it is their next step");
        C(trips.Contains("CampWeather.Hazard(map) != null") && trips.Contains("SafeTemperatureRange().Includes(outdoors)") && trips.Contains("!p.health.HasHediffsNeedingTend()"),
            "no trip in poisoned air, ash or fire from the sky, in heat or cold they can't stand, or hurt");
        C(trips.Contains("!p.CanReach(tripCell, PathEndMode.OnCell, Danger.Some)") && trips.Contains("tripLook.Thing.Destroyed"), "a place gone or out of reach given up, not tried again and again");
        C(trips.Contains("MovingLimbCore") && trips.Contains("ManipulationLimbCore") && !trips.Contains("coverageAbs > 0f"), "a fall hurts an arm or a leg, never the head or the body");
        C(trips.Contains("QWLand.RockFall(") && trips.Contains("ThrowDustPuffThick"), "stones coming down where they fell (Quiet Wonders, else the game's dust)");
        C(trips.Contains("a.Map.designationManager.DesignationOn(a) != null") && trips.Contains("CampLand.ClearOfColony(map, a.Position)") && trips.Contains("PokeWorldLink.IsPokemon(a)"),
            "never an animal the colony has marked, one near the colony, or a creature with taming of its own");
        C(trips.Contains("JobDefOf.AttackMelee") && !trips.Contains("MentalStateDefOf.Manhunter") && trips.Contains("killIncappedTarget = false"),
            "an animal turned on its tamer goes for them alone, not for the colony, and lets them be once they're down");
        C(trips.Contains("TellTrip(p);") && !Regex.IsMatch(trips, @"StartTrip\([^;]*;\s*SayLine"), "the trip told once they set off, not when it is planned");

        string defs = File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Council_Camp_Misc.xml"));
        var tendDef = Regex.Match(defs, @"<defName>Council_CampTend</defName>.*?</JobDef>", RegexOptions.Singleline).Value;
        C(tendDef.Contains("<holdTarget>true</holdTarget>") && tendDef.Contains("<stayNear>"), "one of their own up and about stands still to be tended; walking off ends it");
        C(work.Contains("beast.Awake()"), "nobody woken to be held for it");
        C(work.Contains("pawn.Position.InHorDistOf(patient.Position, 3f)"), "their own tended only beside them");

        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_CampMind.xml"));
        foreach (var need in new[] { CampNeed.Food, CampNeed.Tend, CampNeed.Store })
            foreach (float days in new[] { 0.2f, 1f, 2f })
            {
                string key = CampMindMath.WhyKey(need, days);
                C(key != null && keyed.Contains("<" + key + ">"), "words for why: " + key);
            }
        C(Regex.IsMatch(keyed, @"<CC_CampMind_Why_FoodDays>[^<]*\{DAYS\}") && Regex.IsMatch(keyed, @"<CC_CampMind_Why_Tend>[^<]*\{PATIENT\}"), "the days and the one hurt named");
        foreach (CampPlace place in Enum.GetValues(typeof(CampPlace)))
            C(keyed.Contains("<CC_CampMind_Place_" + place + ">"), "a place in words: " + place);
        bool lowerWhy = Regex.Matches(keyed, @"<CC_CampMind_Why_\w+>([^<]*)<").Cast<Match>().All(m => m.Groups[1].Value.Length > 0 && !char.IsUpper(m.Groups[1].Value[0]) && !m.Groups[1].Value.EndsWith("."));
        C(lowerWhy, "the why fits inside the Doing line: no capital, no full stop");

        string pool = File.ReadAllText(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_CampDay_Lines.xml"));
        string all = mind + trips;
        foreach (var tag in new[] { "food", "tend", "grove", "explore", "explored", "tame", "tamed" })
        {
            int lines = Regex.Matches(pool, @"<li>\[" + tag + @"\] ").Count;
            C(lines >= 3 && all.Contains("SayLine(") && Regex.IsMatch(all, "SayLine\\([^;]*\"" + tag + "\""), "lines for [" + tag + "], and said (" + lines + ")");
        }
        return n;
    }
}
