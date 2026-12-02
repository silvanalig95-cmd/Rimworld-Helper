using System;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 12's gaps (docs/content-round-12-gaps.md; R12G): when the colony and its land are in the state
    /// each council question and event speaks of, and the sizes of what its answers do. Pure: no game types, read by the tests.
    /// </summary>
    public static class R12GMath
    {
        // ================= The council's questions =================

        // ---- C1: an extra mouth for the winter ----

        /// <summary>A grown person eats about this much a day (the game's own hunger rate at its plainest).</summary>
        public const float NutritionADay = 1.6f;
        /// <summary>The stores feed every mouth, the prisoners' too, for fewer days than this: a winter where each mouth counts.</summary>
        public const float MouthDays = 30f;
        /// <summary>The warden's winter of talk: the prisoner's resistance falls by this much.</summary>
        public const float WinterTalk = 6f;

        public static float FoodDays(float nutrition, int mouths) =>
            mouths <= 0 || float.IsNaN(nutrition) ? float.PositiveInfinity : Math.Max(0f, nutrition) / (mouths * NutritionADay);

        /// <summary>Winter, a prisoner held, and the stores short enough that one more mouth counts.</summary>
        public static bool ExtraMouth(bool winter, int prisoners, float foodDays) => winter && prisoners > 0 && foodDays < MouthDays;

        // ---- C2: the brewer's crop ----

        /// <summary>At least this much of the crop in the stores, and twice what one batch takes.</summary>
        public const int CropFrom = 30;
        public const int BatchesMax = 4;
        /// <summary>At most this much of the crop goes to the neighbours at once.</summary>
        public const int SaleMax = 75;
        /// <summary>What a people at peace pays for a load they asked for, over its worth.</summary>
        public const float SalePremium = 1.15f;
        public const int SaleGoodwill = 3;

        public static bool BrewCrop(int stock, int perBatch) => perBatch > 0 && stock >= Math.Max(CropFrom, 2 * perBatch);

        public static int Batches(int stock, int perBatch) => perBatch <= 0 || stock <= 0 ? 0 : Math.Min(BatchesMax, stock / perBatch);

        public static int SalePrice(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : (int)Math.Round(worth * SalePremium);

        // ---- C3: the children's winter lessons ----

        /// <summary>The teacher knows the letters well enough to teach them.</summary>
        public const int TeacherFrom = 5;

        public static bool WinterLessons(bool winter, int children, int teacherLevel) => winter && children > 0 && teacherLevel >= TeacherFrom;

        // ---- C4: firewood for the neighbours ----

        public const int WoodFrom = 300;
        public const int WoodLoad = 150;
        public const int WoodGoodwill = 8;
        public const int GrainGoodwill = 2;

        public static bool NeighboursWood(bool winter, bool peace, int wood) => winter && peace && wood >= WoodFrom;

        /// <summary>How much of their grain pays for the load: its worth in grain, at least one.</summary>
        public static int GrainFor(float woodWorth, float grainUnit) =>
            woodWorth <= 0f || grainUnit <= 0f || float.IsNaN(woodWorth) || float.IsNaN(grainUnit) ? 0 : Math.Max(1, (int)Math.Round(woodWorth / grainUnit));

        // ---- C5: drink for the long nights ----

        /// <summary>The stores hold at least this much drink.</summary>
        public const int DrinkFrom = 8;
        /// <summary>A cask for the neighbours: this many.</summary>
        public const int CaskSize = 6;

        public static bool LongNights(bool winter, int drink) => winter && drink >= DrinkFrom;

        /// <summary>A cask's goodwill by its worth: 3 at the least, 10 at the most.</summary>
        public static int CaskGoodwill(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : Math.Max(3, Math.Min(10, 3 + (int)(worth / 40f)));

        // ---- C6: a fever in the cell ----

        /// <summary>The colony's medicine is scarce: this many doses or fewer (and one at least, to have something to give).</summary>
        public const int MedicineScarce = 15;
        /// <summary>A prisoner treated with the colony's best softens a little.</summary>
        public const float CaredFor = 2f;

        public static bool PrisonerFever(bool ill, int medicine) => ill && medicine >= 1 && medicine <= MedicineScarce;

        // ---- C7: the children out in the wild ----

        /// <summary>A child seen this far from the colony's middle is out in the wild.</summary>
        public const float RoamFrom = 30f;

        public static bool ChildrenRoam(bool winter, int children, float farthest, bool wildLand) => !winter && children > 0 && wildLand && farthest >= RoamFrom;

        // ---- C8: the youngest's first hunt ----

        public const float YoungFrom = 13f, YoungUntil = 18f;
        public const int YoungShootingAtMost = 5;
        public const int HunterAhead = 4;

        public static bool FirstHunt(float age, int shooting, int hunter, int game) =>
            age >= YoungFrom && age < YoungUntil && shooting <= YoungShootingAtMost && hunter >= shooting + HunterAhead && game > 0;

        // ---- C9: a pair for the neighbours' herd ----

        public const int HerdFrom = 6;
        public const int Pair = 2;

        public static bool HerdPair(bool winter, bool peace, int ofKind) => !winter && peace && ofKind >= HerdFrom;

        /// <summary>A pair given: goodwill by their worth, 4 at the least, 12 at the most.</summary>
        public static int PairGoodwill(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : Math.Max(4, Math.Min(12, 4 + (int)(worth / 100f)));

        // ---- C10: hops or grain ----

        /// <summary>A new field is this big at most.</summary>
        public const int FieldMax = 20;
        /// <summary>And this big at least, else there is no field to speak of.</summary>
        public const int FieldFrom = 8;

        public static bool HopsOrGrain(bool winter, bool brews, int brewCropGrowing, int ground) => !winter && brews && brewCropGrowing == 0 && ground >= FieldFrom;

        // ================= The events =================

        public const string Drunk = "drunk", ColdBarrel = "coldbarrel", OtherFaith = "otherfaith", FineMeals = "finemeals", Priest = "priest", Ready = "ready",
            DarkGate = "darkgate", FaithDrink = "faithdrink";

        public static readonly string[] Needs = { Drunk, ColdBarrel, OtherFaith, FineMeals, Priest, Ready, DarkGate, FaithDrink };

        public static bool IsNeed(string s) => !string.IsNullOrEmpty(s) && Needs.Contains(s);

        /// <summary>An event's hours: from and to (a window past midnight when from is later); -1 for any hour.</summary>
        public static bool HourIn(int hour, int from, int to)
        {
            if (from < 0 || to < 0) return true;
            return from <= to ? hour >= from && hour <= to : hour >= from || hour <= to;
        }

        // ---- E1: a rule on drink ----

        /// <summary>The game's drink in them at least this much (tipsy and past it), or the morning after.</summary>
        public const float DrunkFrom = 0.3f;

        public static bool DrunkNow(float alcohol, bool hangover) => hangover || !float.IsNaN(alcohol) && alcohol >= DrunkFrom;

        // ---- E2: beer in the cold ----

        /// <summary>A barrel this cold or colder works slowly, and nearer the frost it spoils (the game's barrels: ideal from 7 C, ruined below -1 C).</summary>
        public const float ColdBelow = 4f;
        public const float SpoilsBelow = -1f;
        /// <summary>A warm room for them: at least this warm.</summary>
        public const float WarmFrom = 7f;
        public const int BarrelsMax = 6;

        public static bool BarrelCold(float temp, int wort, bool fermented, bool ruined) => wort > 0 && !fermented && !ruined && !float.IsNaN(temp) && temp < ColdBelow;

        // ---- E3: a prisoner of another faith ----

        public const float Respect = 3f;

        public static bool PrisonerOtherFaith(bool ideology, bool sameFaith, bool recruitable, float resistance) => ideology && !sameFaith && recruitable && resistance > 0f;

        // ---- E4: the council's winter rule ----

        public const float LeanDays = 25f;

        public static bool WinterMeals(bool winter, float foodDays, int fineBills) => winter && foodDays < LeanDays && fineBills > 0;

        // ---- E6: the prisoner ready ----

        public const float ReadyAtMost = 1f;

        public static bool PrisonerReady(bool recruitable, float resistance, bool recruiting) => recruitable && !recruiting && !float.IsNaN(resistance) && resistance <= ReadyAtMost;

        // ---- E7: lamps for the long nights ----

        /// <summary>An outer door with no light of the colony's within this many cells is a dark one.</summary>
        public const float LitWithin = 5f;
        public const int LampsMax = 3;

        public static bool DarkDoors(bool winter, int darkDoors) => winter && darkDoors > 0;

        // ---- E8: the faith and the drink ----

        public const int DrinkInStores = 5;
        public const int SoldMax = 40;
        public const int ShelfCells = 6;

        public static bool DrinkForbidden(bool forbids, int drink) => forbids && drink >= DrinkInStores;
    }
}
