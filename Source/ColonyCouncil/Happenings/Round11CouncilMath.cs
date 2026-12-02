using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 11's council questions and events on the map (docs/content-round-11-council.md), without
    /// game types, so Tools/Tests/Round11CouncilTests.cs runs them: when the colony and its land are in the state each of the
    /// ten council questions and eight events speaks of, and how much each answer marks, lays, pays or takes. The answers are
    /// trade-offs (goods, silver, work, skills, goodwill, the land, a building or a zone, a risk), never a mood alone.
    /// </summary>
    public static class R11CMath
    {
        /// <summary>The hour is within the window (from and to both in it); a window that wraps past midnight too; -1 any hour.</summary>
        public static bool HourIn(int hour, int from, int to)
        {
            if (from < 0 || to < 0) return true;
            return from <= to ? hour >= from && hour <= to : hour >= from || hour <= to;
        }

        // ================= Council questions (R11C-C1 to R11C-C10) =================

        // ---------------- C1: the rich ground ----------------

        /// <summary>Ground this fertile is rich (the game's rich soil is 1.4, plain soil 1.0), and at least this much above the fields' own.</summary>
        public const float RichFertility = 1.3f, RicherBy = 0.2f;

        /// <summary>How far from the colony's fields the rich ground may lie (cells), and how much of it in one piece before it is a field.</summary>
        public const float RichReach = 70f;

        public const int RichFrom = 16, FarField = 30, NearField = 20;

        /// <summary>Ground is rich enough to speak of: well above plain soil, and above what the fields stand on now.</summary>
        public static bool Richer(float fertility, float fieldsFertility) =>
            !float.IsNaN(fertility) && fertility >= Math.Max(RichFertility, (float.IsNaN(fieldsFertility) ? 1f : fieldsFertility) + RicherBy);

        /// <summary>The question comes: out of winter, a colony that farms, a piece of rich ground big enough for a field.</summary>
        public static bool RichGround(bool winter, int fields, int richPiece) => !winter && fields >= 1 && richPiece >= RichFrom;

        // ---------------- C2: wood or stone ----------------

        /// <summary>Wooden wall cells round the cooking fire before anyone speaks of it, the blocks it takes, and the most an answer redoes.</summary>
        public const int KitchenWoodFrom = 4, StoneBlocksFrom = 40, WallsMax = 12, FloorMax = 24;

        public static bool WoodenKitchen(int woodWallCells, int blocks) => woodWallCells >= KitchenWoodFrom && blocks >= StoneBlocksFrom;

        // ---------------- C3: the growers' winter ----------------

        /// <summary>Crops still growing in the colony's fields at most, for the fields to count as bare for the winter.</summary>
        public const int BareFieldsAtMost = 4;

        /// <summary>A grower this good has a winter's idleness to speak of.</summary>
        public const int GrowerFrom = 4;

        public static bool GrowersIdle(bool winter, int fields, int growing, int growerLevel) =>
            winter && fields >= 1 && growing <= BareFieldsAtMost && growerLevel >= GrowerFrom;

        // ---------------- C4: a gift for cool neighbours ----------------

        /// <summary>A people this cool to the colony (its goodwill), not at war, is worth a gift.</summary>
        public const int CoolFrom = -40, CoolTo = 20;

        public static bool Cool(int goodwill, bool hostile) => !hostile && goodwill >= CoolFrom && goodwill <= CoolTo;

        /// <summary>Raw food in a cart of the harvest, and the most the colony must keep after it.</summary>
        public const int CartFood = 80, CartFoodFrom = 160;

        /// <summary>The goodwill a cart of the harvest brings.</summary>
        public const int CartGoodwill = 8;

        /// <summary>A fine piece worth giving: this much silver's worth at least.</summary>
        public const float PieceWorthFrom = 120f;

        /// <summary>The goodwill a fine piece brings: by its worth, between these.</summary>
        public static int PieceGoodwill(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : (int)Math.Round(Math.Max(8f, Math.Min(18f, worth / 25f)));

        // ---------------- C5: the paths ----------------

        /// <summary>Bare cells on the way from the colony's door to its fields before a path is worth laying, and the most laid.</summary>
        public const int PathFrom = 8, PathMax = 30;

        /// <summary>A path needs this much of its stuff for each cell (the game's flagstone four blocks, its plank floor three logs, at most).</summary>
        public const int BlocksPerCell = 4, WoodPerCell = 3;

        /// <summary>The way is muddy enough to speak of: rain on three of the last seven days, or mud, marsh or soft sand on it.</summary>
        public static bool Muddy(int wetDays, int softCells) => wetDays >= 3 || softCells >= 2;

        public static bool PathWanted(int bareCells, int wetDays, int softCells, int blocks, int wood) =>
            bareCells >= PathFrom && Muddy(wetDays, softCells) && (blocks >= bareCells * BlocksPerCell / 2 || wood >= bareCells * WoodPerCell / 2);

        // ---------------- C6: the rough stone ----------------

        /// <summary>Rough natural stone floor cells in the rooms the colony lives in before anyone speaks of it, and the most marked.</summary>
        public const int RoughFrom = 12, SmoothFloorsMax = 40, SmoothWallsMax = 24;

        public static bool RoughRooms(int roughFloorCells) => roughFloorCells >= RoughFrom;

        // ---------------- C7: the butcher's block ----------------

        /// <summary>The butchering is done in the room the cooking is: the game's own food poisoning grows with the room's dirt.</summary>
        public static bool ButcherInKitchen(bool sameRoom, bool indoors) => sameRoom && indoors;

        // ---------------- C8: the spare arms ----------------

        /// <summary>Weapons lying in the stores nobody carries before anyone speaks of them, and the most given away.</summary>
        public const int SpareFrom = 4, SpareGiftMax = 6;

        public static bool SpareArms(int spare) => spare >= SpareFrom;

        /// <summary>The goodwill the arms bring: by their worth, between these.</summary>
        public static int ArmsGoodwill(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : (int)Math.Round(Math.Max(5f, Math.Min(15f, worth / 40f)));

        // ---------------- C9: the herd in the crops ----------------

        /// <summary>Crops growing in the field the herd is in, for it to matter, and the most fence an answer marks.</summary>
        public const int CropsFrom = 10, FenceMax = 48;

        public static bool HerdInCrops(int grazersInField, int cropsGrowing) => grazersInField >= 1 && cropsGrowing >= CropsFrom;

        // ---------------- C10: sent for it ----------------

        public const string NeedMedicine = "medicine", NeedSteel = "steel", NeedComponents = "components", NeedFood = "food";

        public static readonly string[] SendNeeds = { NeedMedicine, NeedSteel, NeedComponents, NeedFood };

        /// <summary>What a runner brings back of each need.</summary>
        public static int SendCount(string need)
        {
            switch (need)
            {
                case NeedMedicine: return 6;
                case NeedSteel: return 60;
                case NeedComponents: return 3;
                case NeedFood: return 60;
            }
            return 0;
        }

        /// <summary>Short of it: medicine with someone hurt or ill, steel or parts with building waiting for them, food for two days at most.</summary>
        public static bool Short(string need, int have, bool wanted, float foodDays)
        {
            switch (need)
            {
                case NeedMedicine: return have <= 2 && wanted;
                case NeedSteel: return have <= 20 && wanted;
                case NeedComponents: return have <= 1 && wanted;
                case NeedFood: return !float.IsNaN(foodDays) && foodDays <= 2f;
            }
            return false;
        }

        /// <summary>Their runner's price over the goods' worth, and the goodwill a favour costs (asked only of a people this warm).</summary>
        public const float RunnerMarkup = 1.3f;

        public const int FavourCost = 8, FavourFrom = 20;

        public static int RunnerPrice(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : (int)Math.Ceiling(worth * RunnerMarkup);

        // ================= Events on the map (R11C-E1 to R11C-E8): what each needs (R11CSetting.need) =================

        public const string Carcass = "carcass", Bargain = "bargain", Healroot = "healroot", Rot = "rot", MildDay = "mildday", Hens = "hens", Full = "full",
            Worn = "worn";

        public static readonly string[] Needs = { Carcass, Bargain, Healroot, Rot, MildDay, Hens, Full, Worn };

        public static bool IsNeed(string s) => !string.IsNullOrEmpty(s) && Array.IndexOf(Needs, s) >= 0;

        // ---------------- E1: the carcass ----------------

        /// <summary>How near the colony's middle a dead wild animal is the colony's to deal with, and the smallest worth butchering.</summary>
        public const float CarcassReach = 45f, CarcassSizeFrom = 0.4f;

        /// <summary>How far out past its spot it is dragged: away from the colony's middle, toward the edge.</summary>
        public const float DragOut = 30f;

        /// <summary>A dead wild animal the colony could butcher or drag off: big enough, fresh or only starting to rot, near.</summary>
        public static bool CarcassNear(bool wild, float bodySize, bool fresh, bool dried, float distance) =>
            wild && bodySize >= CarcassSizeFrom && !dried && distance <= CarcassReach && (fresh || bodySize >= 1f);

        // ---------------- E2: the prisoner's bargain ----------------

        /// <summary>What their band hid, in silver's worth of their people's goods, and the share found on a hunch, and how often.</summary>
        public const float CacheMin = 160f, CacheMax = 280f, HunchShare = 0.55f, HunchChance = 0.45f, LieChance = 0.25f;

        /// <summary>How far from the colony's middle the place they name lies (cells).</summary>
        public const float CacheNear = 26f, CacheFar = 50f;

        /// <summary>A prisoner of a people at war with the colony, awake and not about to join, has something to trade.</summary>
        public static bool BargainNow(bool hostilePeople, bool awake, bool willJoinSoon) => hostilePeople && awake && !willJoinSoon;

        // ---------------- E3: wild healroot ----------------

        /// <summary>Ripe wild healing plants near the colony before anyone speaks of them, the most picked, and the bed sown at home.</summary>
        public const int HerbFrom = 2, HerbMax = 12, BedCells = 4;

        public const float HerbReach = 90f;

        public static bool WildHerbs(int ripe) => ripe >= HerbFrom;

        // ---------------- E4: rot in the timbers ----------------

        /// <summary>Warm and wet: rain on five of the last eight days, and this warm.</summary>
        public const int RotWetDays = 5, RotOfDays = 8;

        public const float RotWarmFrom = 16f;

        /// <summary>Wooden walls and doors the wet has got into, at most, and how much of each one's strength it takes (never below half).</summary>
        public const int RotMax = 6, RotFrom = 3;

        public const float RotLossMin = 0.12f, RotLossMax = 0.24f, RotFloor = 0.5f;

        public static bool TimberRot(int wetDays, float temp, int woodBuildings) => wetDays >= RotWetDays && !float.IsNaN(temp) && temp >= RotWarmFrom && woodBuildings >= RotFrom;

        /// <summary>What a rotten patch takes from a wall: never more than leaves it at half its strength, never less than nothing.</summary>
        public static int RotLoss(int hp, int maxHp, float share)
        {
            if (maxHp <= 0 || hp <= 0) return 0;
            int floor = (int)Math.Ceiling(maxHp * RotFloor);
            int take = (int)Math.Round(maxHp * Math.Max(0f, share));
            return Math.Max(0, Math.Min(take, hp - floor));
        }

        // ---------------- E5: a mild day in winter ----------------

        /// <summary>A winter day this mild (the snow melting) after frosty nights (a night this cold), from late morning to mid afternoon.</summary>
        public const float MildFrom = 2f, FrostBelow = -2f;

        public const int MildHourFrom = 9, MildHourTo = 14;

        public static bool MildWinterDay(bool winter, float tempNow, int frostDays, int hour) =>
            winter && !float.IsNaN(tempNow) && tempNow >= MildFrom && frostDays >= 2 && HourIn(hour, MildHourFrom, MildHourTo);

        // ---------------- E6: the hens are sitting ----------------

        /// <summary>Fertile eggs lying where they could hatch before anyone speaks of them, and the most kept or sold.</summary>
        public const int EggsFrom = 3, EggsMax = 10;

        /// <summary>The price a town pays for fertile eggs, over their worth.</summary>
        public const float EggPremium = 1.15f;

        public static bool HensSitting(int fertileEggsWarm) => fertileEggsWarm >= EggsFrom;

        // ---------------- E7: the stores are full ----------------

        /// <summary>Storage this full (its cells with something in them), and so many stacks lying about outside it, before anyone speaks of it.</summary>
        public const float FullFrom = 0.85f;

        public const int LyingFrom = 10, NewStoreMax = 24, TatteredBelow = 50;

        public static bool StoresFull(float filled, int lyingAbout) => !float.IsNaN(filled) && filled >= FullFrom && lyingAbout >= LyingFrom;

        // ---------------- E8: the blade worn thin ----------------

        /// <summary>A weapon carried at this share of its strength or less is worn; one in the stores this good or better is a fair spare.</summary>
        public const float WornAtMost = 0.5f, SpareSoundFrom = 0.7f;

        public static bool WornWeapon(float share) => !float.IsNaN(share) && share > 0f && share <= WornAtMost;
    }
}
