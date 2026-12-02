using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>The land a hamlet's crops grow on, by its tile's warmth and rain (the content round 10, the region).</summary>
    public enum HarvestLand
    {
        Cold,
        Temperate,
        Dry,
        Wet
    }

    /// <summary>
    /// The pure rules of the content round 10's part for the peoples and the region (docs/content-round-10-peoples.md, prefix R10P):
    /// the ten peoples' events (one each for the ten peoples with the fewest events, counted on 2 December 2026), the hamlet's
    /// harvest by its land, the region's three new fortunes and the feasts' two new contests. No game types: Tools/Tests checks it.
    /// </summary>
    public static class R10PMath
    {
        public const int HourTicks = 2500, DayTicks = 60000;

        // ================= The ten peoples' events =================

        /// <summary>The ten peoples with the fewest events of their own (7 or 8 each before this round), one event each.</summary>
        public static readonly string[] Callings =
        {
            "traders", "herders", "pilgrims", "listeners", "healers", "scholars", "seers", "artisans", "linesmen", "crew"
        };

        /// <summary>A price in tens between <paramref name="min"/> and <paramref name="max"/> by a roll (the low end for a bad roll).</summary>
        public static int Fee(int min, int max, float roll)
        {
            if (float.IsNaN(roll)) roll = 0f;
            roll = roll < 0f ? 0f : roll > 1f ? 1f : roll;
            if (max < min) max = min;
            int steps = (max - min) / 10;
            int step = (int)Math.Floor(roll * (steps + 1));
            if (step > steps) step = steps;
            return min + step * 10;
        }

        /// <summary>The people's age as 0 tribal to 3 spacer, kept in range.</summary>
        public static int Age(int age) => age < 0 ? 0 : age > 3 ? 3 : age;

        // ---- The broken axle (the road league) ----

        /// <summary>What the mending takes, by the league's age: wood for a cart's axle, steel for a truck's half-shaft or a hauler's coupling.</summary>
        public static string AxlePart(int age) => Age(age) <= 1 ? "WoodLog" : "Steel";

        /// <summary>How much of it: 25 wood or 20 steel.</summary>
        public static int AxleCount(int age) => Age(age) <= 1 ? 25 : 20;

        /// <summary>The league's fee for the mending at the gate, and the share of it they pay for the part alone.</summary>
        public const int AxleFeeMin = 60, AxleFeeMax = 110;

        public const float AxlePartShare = 0.6f;

        /// <summary>Who can mend it: a crafter of this level or more.</summary>
        public const int AxleCrafting = 3;

        // ---- The herders' beast-doctor ----

        /// <summary>What the herder leaves for the colony's beasts, by their age: herbs, then the medicine of their age.</summary>
        public static string HerbsFor(int age) => Age(age) <= 1 ? "MedicineHerbal" : "MedicineIndustrial";

        public const int HerbsLeft = 2;

        // ---- The relic at rest (the pilgrim fellowship) ----

        /// <summary>The bearers: the keeper of the relic and two pilgrims; a meal each.</summary>
        public const int RelicBearers = 2, RelicMeals = 3;

        // ---- An evening of the colony's music (the Choir of the Spire) ----

        public const int MusicFeeMin = 80, MusicFeeMax = 150, MusicArtistic = 4;

        /// <summary>A song at the gate alone is paid at half.</summary>
        public const float SongShare = 0.5f;

        // ---- The clean ward (the hospitaller order) ----

        /// <summary>A ward the order calls dirty: its room's cleanliness below this (the game's own stat; a few filth stains).</summary>
        public const float DirtyWard = -0.4f;

        public static bool Dirty(float cleanliness) => !float.IsNaN(cleanliness) && cleanliness < DirtyWard;

        /// <summary>Linen for the order's wards, and the medicine the hospitaller leaves for it.</summary>
        public const int Linen = 30, LinenMedicine = 2;

        // ---- An afternoon at the bench (the learned society) ----

        public const int CopyFeeMin = 50, CopyFeeMax = 90, BenchIntellectual = 3;

        // ---- The storm vial (the Stormglass Conclave) ----

        /// <summary>It is raining or snowing enough on the map for the Conclave to want a vial of it.</summary>
        public static bool Storm(float rainRate, float snowRate) => !float.IsNaN(rainRate) && !float.IsNaN(snowRate) && (rainRate >= 0.3f || snowRate >= 0.3f);

        public const int RecordFeeMin = 40, RecordFeeMax = 80;

        // ---- Work said plainly (the Kiln Guild) ----

        /// <summary>A building the journeyman calls badly kept: below this share of its hit points.</summary>
        public const float WornShare = 0.8f;

        public static bool Worn(int hp, int max) => max > 0 && hp < max && hp < max * WornShare;

        /// <summary>The journeyman speaks up at three such buildings or more; their lesson at the bench costs this.</summary>
        public const int WornCount = 3, BenchLessonMin = 40, BenchLessonMax = 70;

        // ---- A letter on the line (the Signal Line) ----

        /// <summary>A people at peace the colony isn't on good terms with: goodwill below this.</summary>
        public const int StrainedUnder = 25;

        public static bool Strained(int goodwill, bool hostile) => !hostile && goodwill < StrainedUnder;

        public const int LetterFeeMin = 40, LetterFeeMax = 80;

        /// <summary>The goodwill a letter carried at once gives the people written to, and one in the Line's sack with the rest.</summary>
        public const int LetterGoodwill = 6, SackGoodwill = 3;

        // ---- Ship's rations for fresh food (the Hollow Fleet) ----

        /// <summary>Sixty raw food asked for, the Fleet's rations given at a third over its worth.</summary>
        public const int RationsFood = 60;

        public const float RationsOver = 1.35f;

        /// <summary>The Fleet's rations by its age: the packaged meals of the ship's stores, canned food, pemmican (the first that is in the game).</summary>
        public static string[] RationsFor(int age)
        {
            switch (Age(age))
            {
                case 3: return new[] { "MealSurvivalPack", "VCE_CannedMeat", "Pemmican" };
                case 2: return new[] { "VCE_CannedMeat", "VCE_CannedProduce", "MealSurvivalPack", "Pemmican" };
                default: return new[] { "Pemmican" };
            }
        }

        /// <summary>How many rations for the food: its worth at a third over, in rations of <paramref name="rationValue"/> each, one at least.</summary>
        public static int Rations(float foodValue, float rationValue)
        {
            if (float.IsNaN(foodValue) || float.IsNaN(rationValue) || rationValue <= 0f) return 1;
            int n = (int)Math.Round(foodValue * RationsOver / rationValue);
            return n < 1 ? 1 : n;
        }

        // ================= The hamlet's harvest by its land =================

        /// <summary>The land of a tile by its average warmth (°C) and rain (mm a year): cold below 6 °C; hot and dry; hot and wet; else temperate.</summary>
        public static HarvestLand LandOf(float temperature, float rainfall)
        {
            if (float.IsNaN(temperature) || float.IsNaN(rainfall)) return HarvestLand.Temperate;
            if (temperature < 6f) return HarvestLand.Cold;
            if (temperature >= 14f && rainfall < 600f) return HarvestLand.Dry;
            if (temperature >= 20f && rainfall >= 1400f) return HarvestLand.Wet;
            return HarvestLand.Temperate;
        }

        /// <summary>
        /// The crops of each land, the active mods' first (Vanilla Plants Expanded and its More, Vanilla Cooking Expanded's sushi,
        /// Vanilla Exploration's dates, Medieval 2's grapes; docs/player-mods, active rows), the game's own last as the fallback.
        /// Each is taken only when a plant the colony could sow yields it (read in the game).
        /// </summary>
        public static string[] Crops(HarvestLand land)
        {
            switch (land)
            {
                case HarvestLand.Cold:
                    return new[] { "VCE_RawBeets", "VCE_RawCabbage", "VCE_RawOats", "VCE_RawBuckwheat", "VCE_RawRadish", "VCE_RawCarrot", "VCE_RawBrusselsSprouts", "RawPotatoes" };
                case HarvestLand.Dry:
                    return new[] { "VEE_RawDates", "VCE_RawChickpeas", "VCE_RawOlives", "VCE_RawPeanut", "VCE_RawOkra", "VCE_RawPepper", "VCE_RawEggplant", "RawCorn" };
                case HarvestLand.Wet:
                    return new[] { "VCE_RawCassava", "VCE_RawTaro", "VCE_RawSweetPotatoes", "VCE_RawSoybean", "VCE_RawWaterChestnut", "VCE_RawLotus", "VCE_RawWatercress", "RawRice" };
                default:
                    return new[] { "VCE_RawPeas", "VCE_RawOnion", "VCE_RawGarlic", "VCE_RawPumpkin", "VCE_RawLettuce", "VCE_RawBeans", "VCE_RawTomatoes", "VFEM2_RawGrapes", "VCE_RawSunflower", "RawCorn" };
            }
        }

        /// <summary>The game's own crop of each land, the one always there.</summary>
        public static string Fallback(HarvestLand land)
        {
            var list = Crops(land);
            return list[list.Length - 1];
        }

        /// <summary>
        /// Which of the land's crops (those in the game, <paramref name="count"/> of them) this year's carter brings: the same for a
        /// hamlet all year, turning round its crops from one year to the next. -1 with none.
        /// </summary>
        public static int CropIndex(int count, int town, int year)
        {
            if (count <= 0) return -1;
            long seed = (long)Math.Abs((long)town) * 7919L + Math.Abs((long)year);
            return (int)(seed % count);
        }

        // ================= The region's three new fortunes =================

        /// <summary>Wolves at the folds (a hard year: wool and leather dear), a good clip (cloth and leather cheap), a new seam (steel cheap).</summary>
        public const string Wolves = "Rimfolk_WS_R10P_Wolves", Clip = "Rimfolk_WS_R10P_GoodClip", Seam = "Rimfolk_WS_R10P_NewSeam";

        public static readonly string[] Fortunes = { Wolves, Clip, Seam };

        /// <summary>What the new seam yields, by its people's age: steel, plasteel for a spacer people.</summary>
        public static string SeamMetal(int age) => Age(age) >= 3 ? "Plasteel" : "Steel";

        /// <summary>The good clip's goods at the gate and the seam's are sold at this share of their worth; their worth in silver.</summary>
        public const float CheapShare = 0.6f;

        public const float GoodsWorth = 220f;

        // ================= The feasts' two new contests =================

        /// <summary>The felling: fellers of both sides, a tree each and one more; trees within this many cells of the gate.</summary>
        public const int MaxFellers = 6;

        public const float TreeRadius = 32f;

        public static int TreesFor(int fellers) => fellers <= 0 ? 0 : fellers + 1;

        /// <summary>The shearing and milking: up to four, two a side, and two of the colony's beasts ready at least.</summary>
        public const int MaxShearers = 4, MinBeasts = 2;

        /// <summary>How long each may go on.</summary>
        public const int FellTicks = 3 * HourTicks, ShearTicks = 2 * HourTicks;

        /// <summary>
        /// The winner: the most trees felled (beasts shorn or milked); of equal counts, the first to finish one. -1 with none done.
        /// </summary>
        public static int Winner(IList<int> done, IList<int> firstAt)
        {
            int best = -1;
            for (int i = 0; done != null && i < done.Count; i++)
            {
                if (done[i] <= 0) continue;
                int at = firstAt != null && i < firstAt.Count && firstAt[i] >= 0 ? firstAt[i] : int.MaxValue;
                if (best < 0) { best = i; continue; }
                int bestAt = firstAt != null && best < firstAt.Count && firstAt[best] >= 0 ? firstAt[best] : int.MaxValue;
                if (done[i] > done[best] || done[i] == done[best] && at < bestAt) best = i;
            }
            return best;
        }
    }
}
