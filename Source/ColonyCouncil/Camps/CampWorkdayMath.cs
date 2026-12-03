using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>What a camp has to work at on a day, for the hours of work it gives (<see cref="CampWorkdayMath.DayHours"/>).</summary>
    public struct WorkdayFacts
    {
        /// <summary>Their grown hands, up and able.</summary>
        public int hands;
        /// <summary>The day's work on the land, within the land's share (<see cref="CampWorkdayMath.DayCount"/>).</summary>
        public int chops, hunts, fish, mines, gathers;
        /// <summary>Things they can make today: from their materials, at their benches, within the stock they keep.</summary>
        public int makes;
        /// <summary>The game's own work for each thing made, on average, in ticks (a parka 10000, a bow 5000, tribal wear 1800).</summary>
        public float makeWork;
        /// <summary>Beasts of theirs full of milk or wool, beasts with something left to learn.</summary>
        public int fullBeasts, toTrain;
        /// <summary>Garden cells to sow and to harvest today, and a garden growing (tended once a day).</summary>
        public int sow, reap;
        public bool garden;
        /// <summary>Fires and torches refuelled today, pieces worn below the mending mark, filth on their ground.</summary>
        public int refuels, worn, filth;
        /// <summary>Hours of their kind's own task a day (a herd seen to, a find dug for), beyond the work above.</summary>
        public float ownTask;
    }

    /// <summary>
    /// A camp's working day (Camps/CampWorkday.cs, CampMake.cs): the work open to its grown-ups through their working hours
    /// (seven to five), by the hours it takes rather than a few pieces for the whole camp. The land gives its share
    /// (wood, game, rock, wild plants), spread over the stay so it is never stripped; once that is used up the day goes
    /// on at their benches (the game's own recipes, from their own materials), with their animals (milked, shorn,
    /// trained), in a small garden on a long stay, and keeping the camp (the fire and torches refuelled with their wood,
    /// the ground swept, worn pieces mended), with the hauling all of it brings. Pure (no game types), so Tools/Tests can
    /// check it and simulate a day.
    /// </summary>
    public static class CampWorkdayMath
    {
        // ---------------- The hours ----------------

        /// <summary>A grown-up's working hours in a day: seven to noon and one to five (CampDayMath.HourOf).</summary>
        public const float WorkHours = 9f;

        /// <summary>A grown-up of a calling gives it about this many of their working hours, the land allowing.</summary>
        public const float CallingHours = 5f;

        public const int TicksPerHour = 2500;

        /// <summary>
        /// About how long one piece of a work takes from start to finish, walking and carrying included: a tree felled and
        /// its logs brought in, a hunt with its stalking, a catch, a cell of rock, a wild plant gathered, a stint at the
        /// bench, a load carried, a piece mended, a beast seen to, a garden cell sown or harvested, a fire refuelled.
        /// </summary>
        public static float HoursPer(CampLabour w)
        {
            switch (w)
            {
                case CampLabour.Chop: return 1f;
                case CampLabour.Hunt: return 2f;
                case CampLabour.Fish: return 1f;
                case CampLabour.Mine: return 1f;
                case CampLabour.Gather: return 0.35f;
                case CampLabour.Craft: return MakeStint;
                case CampLabour.Haul: return 0.25f;
                case CampLabour.Mend: return 0.4f;
                case CampLabour.Herd: return 0.4f;
                case CampLabour.Garden: return 0.12f;
                case CampLabour.Keep: return 0.25f;
                default: return 0.5f;
            }
        }

        /// <summary>The work that takes from the land itself, held to the land's share of a stay.</summary>
        public static bool FromLand(CampLabour w) => w == CampLabour.Chop || w == CampLabour.Hunt || w == CampLabour.Mine || w == CampLabour.Gather;

        // ---------------- The land's share ----------------

        /// <summary>
        /// How much of a land work today may take: what is left of the stay's share (CampDayMath.StayCap over what stood when
        /// they came: what stands now and what they have taken) spread over the days they have left, so the last day takes no
        /// more than the first. A work that doesn't take from the land has no share (-1).
        /// </summary>
        public static int LandShare(CampLabour w, int availableNow, int takenSoFar, float daysStayed, float daysLeft)
        {
            if (!FromLand(w)) return -1;
            int cap = CampDayMath.StayCap(w, Math.Max(0, availableNow) + Math.Max(0, takenSoFar), Math.Max(0f, daysStayed) + Math.Max(0f, daysLeft));
            int left = cap - Math.Max(0, takenSoFar);
            if (left <= 0 || availableNow <= 0) return 0;
            return Math.Min(availableNow, (int)Math.Ceiling(left / Math.Max(1f, daysLeft)));
        }

        /// <summary>
        /// The day's count of a work: a calling's by the hours its hands give it (<see cref="CallingHours"/> each), never
        /// less than its own rate; the common work by the camp's needs (CampDayMath.PerDay); held to the land's share
        /// (<paramref name="share"/>, -1 for none). <paramref name="roll"/> turns a fraction into a chance.
        /// </summary>
        public static int DayCount(CampLabour w, bool calling, float kindRate, int hands, int share, double roll)
        {
            if (hands <= 0) return 0;
            float rate = CampDayMath.PerDay(w, calling, kindRate, hands);
            if (calling) rate = Math.Max(rate, hands * CallingHours / HoursPer(w));
            int n = CampDayMath.Roll(rate, roll);
            return share < 0 ? n : Math.Min(n, share);
        }

        /// <summary>The wood a camp keeps by it: a day's burning for each fire and torch, a woodpile's fill, and some for their bench.</summary>
        public static int WoodWanted(int fuelBuildings, bool woodpile, bool bench) => 12 * Math.Max(0, fuelBuildings) + (woodpile ? 40 : 0) + (bench ? 50 : 0);

        /// <summary>Trees more to fell today for the wood they keep by them (on top of the common rate), within the land's share.</summary>
        public static int WoodTrees(int woodHave, int woodWanted, int woodPerTree)
        {
            int short_ = woodWanted - Math.Max(0, woodHave);
            if (short_ <= 0) return 0;
            return Math.Min(3, (int)Math.Ceiling(short_ / (float)Math.Max(5, woodPerTree)));
        }

        // ---------------- Making ----------------

        /// <summary>A stint at the bench lasts at most this many hours; a longer piece is left unfinished at the bench and taken up again.</summary>
        public const float MakeStint = 1.5f;

        /// <summary>A piece made in one go (no unfinished thing at the bench): its work fits in a stint at the maker's speed.</summary>
        public static bool OneStint(float work, float speed) => work > 0f && work <= MakeStint * TicksPerHour * Math.Max(0.3f, speed) * 0.9f;

        /// <summary>Things made and lying unsold they keep at most: a few, and three more for each grown-up.</summary>
        public static int MadeCap(int hands) => 3 + 3 * Math.Max(1, hands);

        /// <summary>The making goes on while a bench stands, they have something to make it of and their stock of things made is not full.</summary>
        public static bool MakeOpen(bool bench, bool materials, int madeLying, int hands) => bench && materials && madeLying < MadeCap(hands);

        /// <summary>The most a piece made may be worth (each, by the game's market value): more at a workshop of their trade, what they make to sell.</summary>
        public static float ValueCap(bool workshop) => workshop ? 500f : 250f;

        /// <summary>A thing of their people's age or before (the game's tech levels by number: neolithic 2, medieval 3, industrial 4, spacer 5).</summary>
        public static bool OfTheirAge(int thingTech, int theirTech) => thingTech <= Math.Max(2, theirTech);

        /// <summary>
        /// The materials they bring for their making (cloth, leather, steel by their age and trade), laid in their store when
        /// the camp stands: by their hands and the days they mean to stay, a few stacks at most (the wood for their bench
        /// they fell themselves).
        /// </summary>
        public static int WorkStock(int hands, float days) => Clamp((int)Math.Round(15f * Math.Max(1, hands) * Math.Max(1f, days)), 40, 500);

        /// <summary>The wood they bring along for their making and their fire: a bundle, more for a bigger camp and a longer stay.</summary>
        public static int WoodStock(int hands, float days) => Clamp((int)Math.Round(5f * Math.Max(1, hands) * Math.Max(1f, days)), 25, 150);

        /// <summary>Things made in a day from a stock of materials over the stay: units a day, per unit of a piece.</summary>
        public static int MakesFrom(int units, float days, int unitsPerPiece) => Math.Max(0, (int)Math.Round(units / Math.Max(1f, days) / Math.Max(1, unitsPerPiece)));

        // ---------------- Supper ----------------

        /// <summary>Meals each keeps for the next day (supper's and the morning's).</summary>
        public const int MealsEach = 2;

        /// <summary>Meals still to cook: two each, less what they carry and what lies cooked at the camp.</summary>
        public static int MealsWanted(int people, int carried, int lying) => Math.Max(0, MealsEach * Math.Max(0, people) - Math.Max(0, carried) - Math.Max(0, lying));

        // ---------------- Their animals ----------------

        /// <summary>
        /// The chance a session of training takes (the game's own measure): the trainer's train-animal chance, less for a
        /// wilder beast (half again at none, half at the wildest), much more for one bonded to them.
        /// </summary>
        public static float TrainChance(float trainStat, float wildness, bool bonded)
        {
            float w = Math.Max(0f, Math.Min(1f, wildness));
            float c = trainStat * (1.5f - w);
            if (bonded) c *= 5f;
            return Math.Max(0.05f, Math.Min(0.95f, c));
        }

        /// <summary>A beast is trained once a day at most, as a colony's handler does it.</summary>
        public static bool TrainDue(int lastDay, int today) => lastDay != today;

        /// <summary>Work with their animals: a beast full of milk or wool, or one with something to learn today.</summary>
        public static bool HerdOpen(int full, int toTrain) => full > 0 || toTrain > 0;

        // ---------------- The garden ----------------

        /// <summary>Plants grow by day only (six in the morning to seven at night in the game): about this share of a day.</summary>
        public const float GrowShare = 0.54f;

        /// <summary>A stay planned this long at least before they sow a garden.</summary>
        public const float GardenFrom = 5f;

        /// <summary>The days a crop really takes to ripen: the game's grow days over the share of the day it grows, on this soil.</summary>
        public static float RipeIn(float growDays, float fertility) => growDays / (GrowShare * Math.Max(0.5f, fertility));

        /// <summary>A garden fits the stay: the crop ripe with a day to spare for sowing and the harvest.</summary>
        public static bool GardenFits(float growDays, float fertility, float daysLeft) => growDays > 0f && RipeIn(growDays, fertility) + 1f <= daysLeft;

        /// <summary>How many cells their garden has: a few, two more for each grown-up, a dozen at most.</summary>
        public static int GardenCells(int hands) => Clamp(2 + 2 * Math.Max(0, hands), 4, 12);

        // ---------------- Keeping the camp ----------------

        /// <summary>A fire or torch of theirs below this share of its fuel is refuelled with their wood.</summary>
        public const float RefuelBelow = 0.5f;

        /// <summary>Only below this, with nobody to see to it, does the fire keep itself (the hourly upkeep), so it never goes out on them.</summary>
        public const float BackstopBelow = 0.15f;

        /// <summary>A fire or torch to refuel now: below the mark and wood of theirs to put on it.</summary>
        public static bool RefuelDue(float fuelShare, bool wood) => wood && fuelShare < RefuelBelow;

        // ---------------- Their games ----------------

        /// <summary>A stay planned this long at least before they set up a game of their own in the camp (horseshoes, a board).</summary>
        public const float GamesFrom = 3f;

        // ---------------- The day ----------------

        /// <summary>The order a grown-up takes up the rest of the day's work once the land's share is done: what they're best at among the bench, the beasts and the garden, then keeping the camp, then hauling.</summary>
        public static List<CampLabour> After(Func<CampLabour, int> skills)
        {
            var list = new List<CampLabour>();
            var skilled = new List<CampLabour> { CampLabour.Craft, CampLabour.Herd, CampLabour.Garden };
            skilled.Sort((a, b) => skills(b).CompareTo(skills(a)));
            foreach (var w in skilled)
                if (skills(w) >= 0) list.Add(w);
            foreach (var w in new[] { CampLabour.Keep, CampLabour.Mend, CampLabour.Haul })
                if (skills(w) >= 0) list.Add(w);
            return list;
        }

        /// <summary>
        /// The hours of work a camp has on a day: every piece of land work by its hours, the making by the game's work for
        /// each piece (at an ordinary speed), the beasts, the garden, the camp's keeping, the hauling all of it brings (a load
        /// for each tree, catch, rock and plant, each thing made carried to their store), and their kind's own task.
        /// </summary>
        public static float DayHours(WorkdayFacts f)
        {
            float h = 0f;
            h += f.chops * HoursPer(CampLabour.Chop) + f.hunts * HoursPer(CampLabour.Hunt) + f.fish * HoursPer(CampLabour.Fish)
                 + f.mines * HoursPer(CampLabour.Mine) + f.gathers * HoursPer(CampLabour.Gather);
            h += f.makes * Math.Max(0.25f, (f.makeWork > 0f ? f.makeWork : 3000f) / TicksPerHour);
            h += (f.fullBeasts + f.toTrain) * HoursPer(CampLabour.Herd);
            h += (f.sow + f.reap) * HoursPer(CampLabour.Garden) + (f.garden ? 0.5f : 0f);
            h += f.refuels * HoursPer(CampLabour.Keep) + f.worn * HoursPer(CampLabour.Mend) + f.filth * 0.05f;
            h += (f.chops * 2 + f.fish + f.mines + f.gathers + f.makes + f.reap / 4) * HoursPer(CampLabour.Haul);
            h += Math.Max(0f, f.ownTask);
            return h;
        }

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
