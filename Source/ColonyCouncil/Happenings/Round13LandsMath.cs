using System;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// The rules of content round 13, the lands (docs/content-round-13-lands.md; R13L): when the land and the colony are in the
    /// state each event, wish, life goal, ambition and council question speaks of, and the sizes of what its answers do. Pure: no
    /// game types, read by the tests.
    /// </summary>
    public static class R13LMath
    {
        // ================= The events' needs =================

        public const string Spoiling = "spoiling", Clearing = "clearing", Bites = "bites", Ford = "ford", HotShop = "hotshop", Firewood = "firewood",
            DeepCold = "deepcold", Fruit = "fruit";

        public static readonly string[] Needs = { Spoiling, Clearing, Bites, Ford, HotShop, Firewood, DeepCold, Fruit };

        public static bool IsNeed(string s) => !string.IsNullOrEmpty(s) && Needs.Contains(s);

        /// <summary>An event's hours: from and to (a window past midnight when from is later); -1 for any hour.</summary>
        public static bool HourIn(int hour, int from, int to) => R12GMath.HourIn(hour, from, to);

        // ---- E1: it won't keep in this heat ----

        /// <summary>Outdoors at least this warm: meat in an unrefrigerated store turns within days.</summary>
        public const float HotFrom = 25f;
        /// <summary>At least this much fresh meat in the stores that turns within <see cref="TurnsWithinDays"/>.</summary>
        public const int MeatFrom = 30;
        public const float TurnsWithinDays = 3f;

        /// <summary>A stack of meat that is still fresh and will turn within the days, at the heat it lies in.</summary>
        public static bool Turning(bool fresh, float daysToRot) => fresh && !float.IsNaN(daysToRot) && daysToRot >= 0f && daysToRot <= TurnsWithinDays;

        public static bool Spoils(float outdoor, int meatTurning) => !float.IsNaN(outdoor) && outdoor >= HotFrom && meatTurning >= MeatFrom;

        // ---- E2: the cleared ground grows back ----

        /// <summary>A felled wood coming back this near the colony's middle.</summary>
        public const float ClearingReach = 45f;
        /// <summary>At least this much open soil in it, and a field of at most this much.</summary>
        public const int ClearingFrom = 12, ClearingMax = 30;
        /// <summary>Soil good enough for a field.</summary>
        public const float SoilFrom = 0.7f;

        /// <summary>The land's own stages (Nature/LandMath.cs: bare 0, grass 1, brush 2, young trees 3, woods 4): brush or young trees.</summary>
        public static bool GrowingBack(int stage) => stage == 2 || stage == 3;

        public static bool Regrowing(bool felled, int stage, float distance, int open) =>
            felled && GrowingBack(stage) && !float.IsNaN(distance) && distance <= ClearingReach && open >= ClearingFrom;

        // ---- E3: bitten in the wet season ----

        /// <summary>
        /// Bites a day old, untended, in a land with malaria, may carry it (Harm/Untended.cs, HarmFiveMath.BitesGrow): the event
        /// comes while there is still time to see to them.
        /// </summary>
        public const float BiteDays = 1f;
        public const int SleevesMax = 4;

        public static bool BitesAtRisk(bool malariaLand, bool tended, float ageDays) => malariaLand && !tended && !float.IsNaN(ageDays) && ageDays >= 0f && ageDays < BiteDays;

        /// <summary>How many shirts with sleeves to make: one for each of those without, a few at most.</summary>
        public static int SleevesWanted(int without) => Math.Max(0, Math.Min(SleevesMax, without));

        // ---- E4: the ford in the rains ----

        /// <summary>The straight way to the field wades this many cells of shallow water at least, and at most this many (else it is no ford).</summary>
        public const int FordFrom = 2, FordMax = 20;
        /// <summary>A field this side of the water: within this reach of the colony's middle, this big at most and at least.</summary>
        public const float NearReach = 30f;
        public const int NearFieldMax = 20, NearFieldFrom = 8;

        /// <summary>A ford: shallow water to wade, no deep water the way can't cross at all.</summary>
        public static bool IsFord(int wade, int deep) => deep == 0 && wade >= FordFrom && wade <= FordMax;

        // ---- E5: the workshop in the heat ----

        /// <summary>A workshop this hot inside, with nothing cooling it.</summary>
        public const float HotRoom = 32f;
        /// <summary>Someone who stands the heat (or the cold) better by this much takes the work over.</summary>
        public const float StandsBetterBy = 5f;
        /// <summary>How long a hand-over of work lasts, in days.</summary>
        public const float HandOverDays = 3f;

        public static bool HotWorkshop(float roomTemp, bool cooled) => !cooled && !float.IsNaN(roomTemp) && roomTemp >= HotRoom;

        /// <summary>B's highest comfortable temperature is enough above A's.</summary>
        public static bool StandsHeat(float aMax, float bMax) => !float.IsNaN(aMax) && !float.IsNaN(bMax) && bMax >= aMax + StandsBetterBy;

        /// <summary>B's lowest comfortable temperature is enough below A's.</summary>
        public static bool StandsCold(float aMin, float bMin) => !float.IsNaN(aMin) && !float.IsNaN(bMin) && bMin <= aMin - StandsBetterBy;

        // ---- E6: little wood on the cold land ----

        /// <summary>Freezing outdoors, the woodpile short of this, and fewer grown trees than this within reach.</summary>
        public const float FireCold = 0f;
        public const int WoodLow = 150, TreesNear = 8;
        public const float TreeReach = 40f;
        /// <summary>A load of wood from the neighbours, and what they ask over its worth.</summary>
        public const int WoodLoad = 150;
        public const float WoodPremium = 1.15f;

        public static bool ShortOfWood(float outdoor, bool burnsWood, int wood, int treesNear) =>
            !float.IsNaN(outdoor) && outdoor <= FireCold && burnsWood && wood < WoodLow && treesNear < TreesNear;

        public static int WoodPrice(float worth) => worth <= 0f || float.IsNaN(worth) ? 0 : (int)Math.Round(worth * WoodPremium);

        // ---- E7: out in the deep cold ----

        /// <summary>Outdoors this cold, and someone out in it whose comfort ends this many degrees above it.</summary>
        public const float DeepColdFrom = -15f;
        public const float UnderDressedBy = 10f;
        /// <summary>Warm clothes for this many at most.</summary>
        public const int WarmMax = 3;

        public static bool UnderDressed(float outdoor, float comfyMin) =>
            !float.IsNaN(outdoor) && !float.IsNaN(comfyMin) && outdoor <= DeepColdFrom && comfyMin >= outdoor + UnderDressedBy;

        // ---- E8: fruit on the wild trees ----

        /// <summary>At least this many wild trees of one kind ripe near the colony (a couple), within this reach.</summary>
        public const int FruitFrom = 2;
        public const float FruitReach = 60f;
        /// <summary>A grove of the colony's own: this big at most and at least.</summary>
        public const int GroveMax = 9, GroveFrom = 4;

        public static bool FruitRipe(int ripe) => ripe >= FruitFrom;

        // ================= The lives =================

        // ---- W1: a bed under a roof (the land and the bites read in Arcs/Round13Lives.cs; a bed indoors halves the chance, HarmFiveMath.BitesGrow) ----

        // ---- W2: a cold store out in the frost ----

        /// <summary>Outdoors at least this cold on a cold land, and no food store of the colony's that freezes.</summary>
        public const float FrostBelow = -4f;
        public const int FrostCells = 6;

        public static bool WantsFrostStore(bool coldLand, float outdoor, bool frozenStore, int rawFood) =>
            coldLand && !frozenStore && rawFood > 0 && !float.IsNaN(outdoor) && outdoor <= FrostBelow;

        // ---- A1: a garden for the elders ----

        public const int GardenFlowers = 12;

        public static bool GardenPossible(int elders, bool canSow, int flowers) => elders > 0 && canSow && flowers < GardenFlowers;

        // ---- A2: the elders' craft taught on ----

        /// <summary>An elder's best craft at this or more, and someone younger at home at this or more of it.</summary>
        public const int CraftFrom = 10, TaughtFrom = 6;

        public static bool CraftOfNote(int level) => level >= CraftFrom;

        public static bool CraftTaught(int elderLevel, int bestYounger) => !CraftOfNote(elderLevel) || bestYounger >= TaughtFrom;

        // ================= The council =================

        // ---- C1: one way out ----

        /// <summary>A second door at least this far from the first, a colony of this many rooms and grown people at least.</summary>
        public const float SecondDoorFrom = 12f;
        public const int RoomsFrom = 3, GrownFrom = 3;

        public static bool OneWayOut(int outerDoors, int rooms, int grown) => outerDoors == 1 && rooms >= RoomsFrom && grown >= GrownFrom;
    }
}
