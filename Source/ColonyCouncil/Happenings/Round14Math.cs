using System;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 14, faith, drink and the neighbours (docs/content-round-14-faith-drink-neighbours.md; R14): when
    /// the colony is in the state each event speaks of, and the sizes of what its answers do. Pure: no game types, read by the tests.
    /// </summary>
    public static class R14Math
    {
        // ================= The events' needs =================

        public const string RitePlace = "riteplace", PrayerHour = "prayerhour", FaithGuest = "faithguest", EmptyRole = "emptyrole", FaithQuarrel = "faithquarrel",
            Hangover = "hangover", FeastDrink = "feastdrink", NightCup = "nightcup",
            HarvestHands = "harvesthands", SeedLoan = "seedloan", SharedHunt = "sharedhunt", Woodcutters = "woodcutters";

        public static readonly string[] Needs =
            { RitePlace, PrayerHour, FaithGuest, EmptyRole, FaithQuarrel, Hangover, FeastDrink, NightCup, HarvestHands, SeedLoan, SharedHunt, Woodcutters };

        /// <summary>The needs that are about the colonists' faith (never the gods).</summary>
        public static readonly string[] FaithNeeds = { RitePlace, PrayerHour, FaithGuest, EmptyRole, FaithQuarrel };

        /// <summary>The faith needs that only Ideology has (its roles, two faiths side by side); the others have a plain form without it.</summary>
        public static readonly string[] IdeologyOnly = { EmptyRole, FaithQuarrel };

        public static bool IsNeed(string s) => !string.IsNullOrEmpty(s) && Needs.Contains(s);

        /// <summary>An event's hours: from and to (a window past midnight when from is later); -1 for any hour.</summary>
        public static bool HourIn(int hour, int from, int to) => R12GMath.HourIn(hour, from, to);

        // ================= Faith =================

        // ---- E1: a place for the rites ----

        /// <summary>At least this many grown people at home.</summary>
        public const int GrownFrom = 3;

        /// <summary>
        /// With Ideology's faiths: nowhere the game's rites can be held (no ritual spot, altar or ideogram). Without them: no set place
        /// for the colony to gather and pray (no gathering spot, altar or shrine).
        /// </summary>
        public static bool NoRitePlace(bool faiths, bool ritePlace, bool gatherSpot, int grown) =>
            grown >= GrownFrom && !ritePlace && (faiths || !gatherSpot);

        // ---- E2: an hour for prayer ----

        /// <summary>The evening hours an hour of prayer may take, the first that someone works in.</summary>
        public static readonly int[] PrayerHours = { 18, 19, 17 };

        /// <summary>Someone of the faith works through the hour, and there is a place to pray.</summary>
        public static bool WantsPrayerHour(int workingThen, bool place) => workingThen >= 1 && place;

        /// <summary>Hours of work a day the colony gives up: one for each of those whose timetable changes.</summary>
        public static int HoursLost(int people) => Math.Max(0, people);

        // ---- E3: a guest of another faith ----

        /// <summary>Without Ideology every guest is "of another faith" as the words have it; with it, only one whose faith isn't the colony's.</summary>
        public static bool OtherFaith(bool faiths, bool sameAsColony) => !faiths || !sameAsColony;

        /// <summary>How hard a guest's prayers sway a wavering colonist of another faith toward the guest's (half a wish's sway).</summary>
        public const float GuestSway = 0.06f;

        // ---- E4: a role left empty ----

        /// <summary>A role nobody holds, with two at home who could take it (so the council has a choice).</summary>
        public static bool RoleOpen(bool empty, int fit) => empty && fit >= 2;

        // ---- E5: two faiths, one quarrel ----

        /// <summary>How hard the talk sways the one of the other faith (a wish's sway), and how far the sit-down eases them.</summary>
        public const float QuarrelSway = 0.12f, MendAmount = 8f;

        public static bool FaithQuarrelNow(bool faiths, bool differ, bool quarrelled, bool palmerHolds) => faiths && differ && quarrelled && !palmerHolds;

        // ================= Drink =================

        // ---- E6: a hangover on a working day ----

        /// <summary>The morning: from seven to noon.</summary>
        public const int MorningFrom = 7, MorningTo = 12;
        /// <summary>The work is handed over for the rest of the day.</summary>
        public const float HangoverHandDays = 1f;

        /// <summary>Hung over (not still drunk), and their working hours now.</summary>
        public static bool HangoverOnWorkday(bool hangover, bool drunk, bool workingHour) => hangover && !drunk && workingHour;

        // ---- E7: drink for the feast ----

        /// <summary>A feast of the colony's calendar this many days ahead.</summary>
        public const int FeastFrom = 1, FeastTo = 3;
        /// <summary>A cask: two cups for each grown person, at least six and at most thirty; its price a share above its worth.</summary>
        public const int CaskMin = 6, CaskMax = 30, BrewMax = 12;
        public const float CaskPremium = 1.15f;

        public static bool FeastAhead(int daysAhead) => daysAhead >= FeastFrom && daysAhead <= FeastTo;

        /// <summary>Less than a cup each in the stores.</summary>
        public static bool ShortOfDrink(int drinks, int people) => people > 0 && drinks < people;

        public static int Cask(int people) => Math.Max(CaskMin, Math.Min(CaskMax, people * 2));

        public static int CaskPrice(float worthEach, int n) => worthEach <= 0f || float.IsNaN(worthEach) || n <= 0 ? 0 : (int)Math.Round(worthEach * n * CaskPremium);

        /// <summary>What the colony's own bench should make: the cups missing, a dozen at most.</summary>
        public static int BrewFor(int people, int have) => Math.Max(1, Math.Min(BrewMax, people - Math.Max(0, have)));

        // ---- E8: a cup every night ----

        /// <summary>The game's alcohol tolerance at least this far along: a nightly habit.</summary>
        public const float ToleranceFrom = 0.25f;

        public static bool NightlyCup(float tolerance, bool addicted, bool forPleasure, int drinkInStores) =>
            !float.IsNaN(tolerance) && tolerance >= ToleranceFrom && !addicted && forPleasure && drinkInStores > 0;

        // ================= The neighbours =================

        // ---- E9: the neighbours' harvest ----

        /// <summary>At least this many grown at home to spare two, the days at their fields, and what each hand brings home.</summary>
        public const int HandsFrom = 4;
        public const float HarvestDays = 2f;
        public const int HarvestPay = 50, HarvestGoodwill = 4;

        public static bool CanSpareHands(int grown, int sent) => sent >= 1 && grown - sent >= Math.Max(2, HandsFrom - 2);

        // ---- E10: seed grain lent ----

        /// <summary>Raw plant food in store to lend from, the loan, what comes back, after how many days.</summary>
        public const int LoanFrom = 120, Loan = 60, Gift = 20;
        public const float LoanDays = 10f;
        public const int LoanGoodwill = 3, GiftGoodwill = 4;

        public static bool CanLend(int plantFood) => plantFood >= LoanFrom;

        /// <summary>A third more than was lent.</summary>
        public static int LoanBack(int lent) => lent <= 0 ? 0 : (int)Math.Round(lent * 4f / 3f);

        // ---- E11: a shared hunt ----

        /// <summary>A hunter good enough to go, the days out, and the share of the meat they bring home.</summary>
        public const int HunterFrom = 5;
        public const float HuntDays = 2f;
        public const int HuntMeat = 50, HuntGift = 30, HuntGoodwill = 4, MeatGoodwill = 3;

        public static bool HunterFit(int shooting, bool hunts, bool armed) => shooting >= HunterFrom && hunts && armed;

        // ---- E12: the neighbours' woodcutters ----

        /// <summary>Trees enough near the colony to spare, the logs they leave, and the logs sold from the woodpile.</summary>
        public const int TreesFrom = 6, Logs = 40, SoldLogs = 75, WoodGoodwill = 4, SoldGoodwill = 2;

        /// <summary>
        /// How far out the trees are counted (from the colony's middle) and how far the woodcutters' felling reaches for them (from
        /// where they stand): the same, so the felling finds the trees the event counted (the review of the open ends: it reached
        /// twenty-four cells, and in thin woods set the logs down with no tree cut).
        /// </summary>
        public const float TreesReach = 40f;

        public static bool TreesToSpare(int treesNear, bool feltWrong) => treesNear >= TreesFrom && !feltWrong;

        public static int LogPrice(float worthEach, int n) => worthEach <= 0f || float.IsNaN(worthEach) || n <= 0 ? 0 : (int)Math.Round(worthEach * n);
    }
}
