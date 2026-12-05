using System;

namespace ColonyCouncil
{
    /// <summary>
    /// What one of a camp's people is about for a while (Camps/CampRhythm.cs): a need or their turn at the watch first,
    /// then what they choose for themselves, held for a sensible while.
    /// </summary>
    public enum CampDoing
    {
        None,
        /// <summary>A meal, by their own mealtimes and hunger.</summary>
        Eat,
        /// <summary>Their own night in their own bed.</summary>
        Sleep,
        /// <summary>Their turn at the night's watch over the camp.</summary>
        Watch,
        /// <summary>Lying down a while: tired, after the road, in the heat of the day.</summary>
        Rest,
        /// <summary>Putting the camp up, and what they add to it.</summary>
        Build,
        /// <summary>Fetching their kills and wood, their goods put away, the ground cleaned, a porter's load, the fire seen to.</summary>
        Chores,
        /// <summary>The day's work: their kind's own, the hunt, the felling, a catch, rock, wild plants, something made, the trader's stall.</summary>
        Labour,
        /// <summary>Supper cooked, a kill dressed.</summary>
        Cook,
        /// <summary>Seeing to their animals.</summary>
        Animals,
        /// <summary>Over to the colony's market stalls.</summary>
        Market,
        /// <summary>Sitting by their fire.</summary>
        Fire,
        /// <summary>A talk with one of their own.</summary>
        Talk,
        /// <summary>A game of cards or dice with one of their own.</summary>
        Game,
        /// <summary>Telling the children a story by the fire.</summary>
        Stories,
        /// <summary>A child listening to the story.</summary>
        Listen,
        /// <summary>Praying.</summary>
        Pray,
        /// <summary>Practising with their weapon, or seeing to it.</summary>
        Practise,
        /// <summary>Mending their clothes or their gear.</summary>
        Mend,
        /// <summary>A pipe, a song, a bit of whittling.</summary>
        Pastime,
        /// <summary>A walk round the camp's ground.</summary>
        Walk,
        /// <summary>A child at play near the camp.</summary>
        Play
    }

    /// <summary>A person's own day: when they get up and turn in, when they eat, how hungry before a meal, how long they sit over it.</summary>
    public struct NpcRhythm
    {
        /// <summary>The hour they get up (5 to 7.5, a night owl near noon).</summary>
        public float wake;
        /// <summary>The hour they turn in (21 to 23.5; past midnight counted on, 26 for two in the morning).</summary>
        public float bed;
        /// <summary>Their mealtimes, earlier or later than the camp's by this many hours.</summary>
        public float meal;
        /// <summary>Their evening by the fire, begun this many hours later than the camp's.</summary>
        public float evening;
        /// <summary>At a mealtime they eat below this much of their food need.</summary>
        public float hunger;
        /// <summary>How long a meal or a seat by the fire takes them, against the usual (0.8 to 1.5).</summary>
        public float pace;
        /// <summary>Their clock against the usual, in hours: an early riser's day runs ahead, a late one's behind.</summary>
        public float lean;
    }

    /// <summary>What sets a person's rhythm apart, read from their traits by the game side (no game types here).</summary>
    public struct RhythmTraits
    {
        public bool nightOwl, quickSleeper, gourmand, ascetic;
        /// <summary>Industriousness: -2 slothful, -1 lazy, 1 hard-working, 2 industrious.</summary>
        public int industry;
        /// <summary>-1 for a loner (a recluse, the abrasive, a psychopath), 1 for the kind, 0 else.</summary>
        public int social;
        /// <summary>The game's Kind, Abrasive and Greedy traits (NPC mind 2: the kind help and keep company, the abrasive argue, the greedy count and haggle).</summary>
        public bool kind, abrasive, greedy;
    }

    /// <summary>What there is to know about one of a camp's people at the moment they choose (NpcRhythmMath.Weight).</summary>
    public sealed class CamperFacts
    {
        /// <summary>A copy to change one thing in (the tests' cases).</summary>
        public CamperFacts Copy() => (CamperFacts)MemberwiseClone();

        /// <summary>The person (their thing id), for their own tastes.</summary>
        public int seed;
        /// <summary>The part of their own day it is.</summary>
        public CampHour part;
        public bool child;
        /// <summary>The camp is being put up; it stands and they live in it.</summary>
        public bool settingUp, living;
        /// <summary>In their first hours at the spot, after the road.</summary>
        public bool afterRoad;
        /// <summary>Setting up, their bed (a bedroll, a tent, a bed in their hut) still stands as a plan or a frame they can work on.</summary>
        public bool bedUnbuilt;
        public float food, rest;
        public float temperature;
        public bool rain;
        public int industry, social;
        public bool devout, scoffer;
        /// <summary>A war party: they keep their weapons in practice.</summary>
        public bool fights;
        /// <summary>Their aptitude for each (NpcRhythmMath.Apt; 0 when they can't do it at all).</summary>
        public float aptBuild, aptCook, aptCraft, aptAnimals, aptFight, aptTalk, aptLabour;
        public bool canHaul;
        /// <summary>The best cook among them.</summary>
        public bool bestCook;
        /// <summary>The camp's: building to do, chores waiting, supper not yet cooked, a kill to dress, the day's work still open, the market open to them.</summary>
        public bool buildWork, choresWaiting, cookDue, toDress, labourOpen, marketOpen;
        /// <summary>The camp's: its fire burning, their animals about, children about (other than themselves).</summary>
        public bool fire, herd, children;
        /// <summary>One of their own at leisure near them, to talk to or play a game with.</summary>
        public bool companions;
        /// <summary>A game of their own stands in the camp (horseshoes, a board: CampWorkday.cs), to play alone or with others.</summary>
        public bool games;
        /// <summary>Their clothes worn, a weapon of their own.</summary>
        public bool worn, weapon;
        /// <summary>Their trader, who keeps the stall; a kind with work of its own (the fishers' catch, the hull, the watch).</summary>
        public bool trader, ownWork;
        /// <summary>How many others of the camp are at each doing now (indexed by <see cref="CampDoing"/>), not counting them.</summary>
        public int[] others;
        /// <summary>Who they are and how they feel (NpcMindMath.CampFactor); the defaults leave the rules as they are.</summary>
        public bool kind, abrasive, greedy;
        /// <summary>How they feel about their stay (0 to 1; -1 not known).</summary>
        public float mood = -1f;
        /// <summary>The camp doing that meets the thing they came for, while it's open.</summary>
        public CampDoing want;
    }

    /// <summary>
    /// How the people of a camp (and other people staying on the map) decide for themselves what to do (the player's request,
    /// 2 December 2026: "every pawn should ultimately decide individually what to do when it's the right time to do it ... it
    /// shouldn't always be a group decision by default. And pawns should also be ... doing something for as long as they're
    /// staying"): each has a rhythm of their own, from who they are and their traits; their needs decide when they eat or
    /// rest; what they do between is a weighted choice of what is open to them, by their skills and passions, their traits,
    /// their own tastes and what the others are already at; once chosen it holds a while unless something far more pressing
    /// comes up. Group moments are joined at each one's own pace. Pure (no game types), so Tools/Tests can check it.
    /// </summary>
    public static class NpcRhythmMath
    {
        public const int TicksPerHour = 2500;

        /// <summary>Below this much of their food need they eat at any hour.</summary>
        public const float Starving = CampDayMath.Starving;

        /// <summary>Hours after reaching their spot that count as just off the road.</summary>
        public const float AfterRoadHours = 2.5f;

        /// <summary>A watch needs this much rest left; more tired than that, the next one takes it.</summary>
        public const float WatchRestFloor = 0.25f;

        /// <summary>A camp keeps a night watch from this many grown-ups.</summary>
        public const int MinWatchAdults = 3;

        /// <summary>Asleep when their turn at the watch comes, they are woken for it with at least this much rest.</summary>
        public const float WakeForWatch = 0.5f;

        /// <summary>The spread over which they take in their spot when they arrive, before setting to (ticks).</summary>
        public const int ArriveSpread = 900;

        /// <summary>The spread over which they join a moment of the group's (a rite, kneeling, a dance), in ticks.</summary>
        public const int MomentSpread = 1000;

        /// <summary>Spreads for the group's change of plan: called to a fight, to stand guard, at ease again.</summary>
        public const int FightSpread = 400, GuardSpread = 750, EaseSpread = 1500;

        /// <summary>What they just gave up for want of anything left in it weighs this much less for the next choice.</summary>
        public const float AgainShare = 0.5f;

        /// <summary>
        /// How much what they were just at weighs for the next choice: less (<see cref="AgainShare"/>), so they turn to
        /// something else now and then; but in their working hours, while the camp has work, a grown-up goes on at it
        /// (the player's report, 3 December 2026: camps "chilling out and doing nothing most of the time").
        /// </summary>
        public static float Again(CampDoing d, CamperFacts f) =>
            d == CampDoing.Labour && f.part == CampHour.Work && !f.child && (f.labourOpen || f.ownWork) ? 1f : AgainShare;

        // ---------------- Who they are ----------------

        /// <summary>A stable number from 0 to 1 for a person and a purpose, the same every time (no saved state needed).</summary>
        public static double Hash01(int seed, int salt)
        {
            unchecked
            {
                uint x = (uint)seed * 0x9E3779B1u ^ ((uint)salt + 0x7F4A7C15u) * 0x85EBCA77u;
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                x ^= x >> 16;
                return (x & 0xFFFFFF) / (double)0x1000000;
            }
        }

        private static float H(int seed, int salt) => (float)Hash01(seed, salt);

        /// <summary>
        /// A person's own rhythm: an early riser or a late one, an early or a late night, their mealtimes a little earlier or
        /// later, a big or a small appetite, a quick or a slow eater; a night owl up into the small hours and asleep through
        /// the morning; a quick sleeper up later and earlier; the industrious up early, the lazy late; a gourmand eats sooner
        /// and lingers, an ascetic later.
        /// </summary>
        public static NpcRhythm Of(int seed, RhythmTraits t)
        {
            var r = new NpcRhythm
            {
                wake = 5.25f + 2f * H(seed, 1),
                bed = 21f + 2.5f * H(seed, 2),
                meal = -0.75f + 1.5f * H(seed, 3),
                evening = -0.5f + 1.25f * H(seed, 4),
                hunger = 0.5f + 0.1f * H(seed, 5),
                pace = 0.8f + 0.6f * H(seed, 6)
            };
            if (t.industry > 0) r.wake -= 0.35f * t.industry;
            else if (t.industry < 0) r.wake += 0.5f * -t.industry;
            if (t.quickSleeper)
            {
                r.wake -= 0.5f;
                r.bed += 0.5f;
            }
            if (t.gourmand)
            {
                r.hunger += 0.1f;
                r.pace += 0.15f;
            }
            if (t.ascetic)
            {
                r.hunger -= 0.1f;
                r.pace -= 0.1f;
            }
            if (t.nightOwl)
            {
                r.wake = 10.5f + 1.5f * H(seed, 7);
                r.bed = 25.5f + 1.5f * H(seed, 8);
                r.evening += 1f;
            }
            r.wake = Clamp(r.wake, 4f, 12.5f);
            r.pace = Clamp(r.pace, 0.7f, 1.6f);
            r.hunger = Clamp(r.hunger, 0.4f, 0.7f);
            r.lean = Clamp(r.wake - 6.25f, -1.5f, 5f);
            return r;
        }

        private static float Clamp(float x, float lo, float hi) => x < lo ? lo : x > hi ? hi : x;

        /// <summary>An hour put on the 24-hour clock.</summary>
        public static float Wrap(float hour)
        {
            hour %= 24f;
            return hour < 0f ? hour + 24f : hour;
        }

        /// <summary>The hour lies from <paramref name="from"/> up to <paramref name="to"/> on the clock, across midnight too.</summary>
        public static bool Within(float hour, float from, float to)
        {
            float h = Wrap(hour), a = Wrap(from), b = Wrap(to);
            if (Math.Abs(to - from) >= 24f) return true;
            if (a == b) return false;
            return a < b ? h >= a && h < b : h >= a || h < b;
        }

        /// <summary>
        /// The part of their own day an hour is: night from their bedtime to their getting up, a bite in the first hour up,
        /// noon and supper at their own mealtimes, their evening from their own hour to bed, and work between.
        /// </summary>
        public static CampHour PartOf(float hour, NpcRhythm r)
        {
            if (Within(hour, r.bed, r.wake)) return CampHour.Night;
            if (Within(hour, r.wake, r.wake + 1f)) return CampHour.Morning;
            if (Within(hour, 12f + r.meal, 13f + r.meal)) return CampHour.Noon;
            float supper = 17f + r.meal;
            float evening = Math.Max(supper + 1.5f, 19f + r.evening);
            if (Within(hour, supper, evening)) return CampHour.Supper;
            if (Within(hour, evening, r.bed)) return CampHour.Evening;
            return CampHour.Work;
        }

        /// <summary>The clock as they live it, for the rules that read a fixed hour (a visitor's hours at work and by the fire).</summary>
        public static float OwnHour(float hour, NpcRhythm r) => Wrap(hour - r.lean);

        /// <summary>Hungry enough for a meal now: below their own mark at their mealtimes, below <see cref="Starving"/> at any hour.</summary>
        public static float MealBelow(CampHour part, NpcRhythm r) =>
            part == CampHour.Morning || part == CampHour.Noon || part == CampHour.Supper ? r.hunger : Starving;

        /// <summary>To bed now: worn out at any hour, or their own night and not fully rested.</summary>
        public static bool Sleeps(CampHour part, float rest) => rest < 0.2f || (part == CampHour.Night && rest < 0.95f);

        /// <summary>Worn out below this rest, they lie down where they are even with their bed unbuilt.</summary>
        public const float BedFirstFloor = 0.1f;

        /// <summary>
        /// Bedtime comes while the camp is still going up and their bed is not built: a grown-up finishes it first (carries
        /// their materials to it, builds it) and sleeps in it, rather than on the ground beside it (the player, 3 December
        /// 2026: "camps do rather sleep on the floor than finish their beds first before going to sleep"); worn out, they
        /// sleep where they are. A child sleeps.
        /// </summary>
        public static bool BedFirst(bool settingUp, bool bedUnbuilt, bool child, float rest) => settingUp && bedUnbuilt && !child && rest >= BedFirstFloor;

        /// <summary>A visitor of Rimfolk's takes a stint of the work they came for when it comes up: the industrious nearly always, the lazy one time in two.</summary>
        public static float WorkStintChance(int industry) => Clamp(0.72f + 0.1f * industry, 0.45f, 0.95f);

        /// <summary>A visitor of Rimfolk's sits down by their fire of an evening when it comes up: the kind more, a loner less.</summary>
        public static float FireChance(int social) => Clamp(0.7f + 0.15f * social, 0.4f, 0.9f);

        // ---------------- What they are good at, and their tastes ----------------

        /// <summary>
        /// How much a skill draws them to the work: nothing when they can't do it (-1), from 0.7 for a beginner to 1.5 for a
        /// master, and more with a passion for it (1 a minor one, 2 a burning one).
        /// </summary>
        public static float Apt(int level, int passion) =>
            level < 0 ? 0f : 0.7f + 0.04f * Math.Min(20, level) + 0.15f * Math.Max(0, Math.Min(2, passion));

        /// <summary>A person's own liking for a doing, from 0.7 to 1.4, the same every time: some like the fire more, some a walk.</summary>
        public static float Taste(int seed, CampDoing d) => 0.7f + 0.7f * H(seed, 100 + (int)d);

        public static bool Hot(float temperature) => temperature >= 30f;

        public static bool Cold(float temperature) => temperature < 8f;

        /// <summary>At leisure: someone at this can be joined for a talk or a game (by the fire, talking, at a pastime, out walking).</summary>
        public static bool Leisure(CampDoing d) => d == CampDoing.None || d == CampDoing.Fire || d == CampDoing.Talk || d == CampDoing.Pastime || d == CampDoing.Walk;

        /// <summary>Work, for the hours it fits.</summary>
        public static bool Work(CampDoing d) => d == CampDoing.Build || d == CampDoing.Chores || d == CampDoing.Labour || d == CampDoing.Market;

        /// <summary>Every doing that is chosen (the needs and the watch come before any choice).</summary>
        public static readonly CampDoing[] Chosen =
        {
            CampDoing.Rest, CampDoing.Build, CampDoing.Chores, CampDoing.Labour, CampDoing.Cook, CampDoing.Animals, CampDoing.Market,
            CampDoing.Fire, CampDoing.Talk, CampDoing.Game, CampDoing.Stories, CampDoing.Listen, CampDoing.Pray, CampDoing.Practise,
            CampDoing.Mend, CampDoing.Pastime, CampDoing.Walk, CampDoing.Play
        };

        public static readonly int Count = Enum.GetValues(typeof(CampDoing)).Length;

        // ---------------- The choice ----------------

        /// <summary>
        /// How much a doing draws them now (0: not open to them now): by the part of their own day, their needs, their
        /// skills and passions, their traits and tastes, and what the others are at (chores spread out, one cook and one
        /// teller at a time; the fire, a talk and a story draw people).
        /// </summary>
        public static float Weight(CampDoing d, CamperFacts f)
        {
            var p = f.part;
            bool night = p == CampHour.Night;
            bool grown = !f.child;
            float x;
            switch (d)
            {
                case CampDoing.Rest:
                    if (night) return 0f;
                    x = 0.12f;
                    if (f.rest < 0.5f) x += 1.6f * (0.5f - f.rest) / 0.5f;
                    if (f.afterRoad && f.rest < 0.75f) x += 1f + 3f * (0.75f - f.rest);
                    if (Hot(f.temperature) && (p == CampHour.Work || p == CampHour.Noon)) x += 0.7f;
                    x *= 1f + 0.35f * Math.Max(0, -f.industry) - 0.15f * Math.Max(0, f.industry);
                    if (f.child) x *= 0.5f;
                    break;
                case CampDoing.Build:
                    if (!grown || !f.buildWork || (f.aptBuild <= 0f && !f.canHaul)) return 0f;
                    if (f.settingUp) x = 5f;
                    else if (p == CampHour.Work || p == CampHour.Noon) x = 1.4f / (1f + 0.5f * Others(f, CampDoing.Build));
                    else return 0f;
                    x *= (1f + 0.2f * f.industry) * Math.Max(0.8f, f.aptBuild);
                    break;
                case CampDoing.Chores:
                    if (!grown || !f.canHaul || night) return 0f;
                    x = p == CampHour.Evening ? 0.15f : 0.45f;
                    if (f.choresWaiting) x += 0.9f;
                    if (f.settingUp) x *= 0.5f;
                    x *= 1f + 0.2f * f.industry;
                    x /= 1f + 0.7f * Others(f, CampDoing.Chores);
                    break;
                case CampDoing.Labour:
                    if (!grown || !f.living || !(f.labourOpen || f.ownWork || f.trader)) return 0f;
                    // Their working hours are for work: most of them at it while the camp has work to do.
                    x = p == CampHour.Work ? 3f : p == CampHour.Morning ? 0.5f : p == CampHour.Noon ? 0.4f : 0f;
                    if (x <= 0f) return 0f;
                    if (f.trader) x *= 1.3f;
                    x *= (1f + 0.3f * f.industry) * Math.Max(0.7f, f.aptLabour);
                    x /= 1f + 0.12f * Others(f, CampDoing.Labour);
                    break;
                case CampDoing.Cook:
                    if (!grown || f.aptCook <= 0f || night) return 0f;
                    x = 0f;
                    // Supper: the best cook by their supper hour, another only when it's late and nobody is at it.
                    if (f.cookDue && Others(f, CampDoing.Cook) == 0 && (p == CampHour.Supper || p == CampHour.Evening || p == CampHour.Work))
                        x += f.bestCook ? (p == CampHour.Work ? 0.8f : 4f) : (p == CampHour.Evening ? 0.8f : 0f);
                    if (f.toDress) x += 0.8f * f.aptCook / (1f + Others(f, CampDoing.Cook));
                    break;
                case CampDoing.Animals:
                    if (!f.herd || night || f.aptAnimals <= 0f) return 0f;
                    x = p == CampHour.Morning ? 0.6f : p == CampHour.Evening ? 0.2f : 0.35f;
                    // Someone unloads and settles the beasts when they come in off the road.
                    if (f.afterRoad && grown) x += 1.4f / (1f + Others(f, CampDoing.Animals));
                    if (f.child) x = 0.4f;
                    x *= f.aptAnimals;
                    x /= 1f + Others(f, CampDoing.Animals);
                    break;
                case CampDoing.Market:
                    if (!grown || !f.marketOpen || !f.living || p != CampHour.Work || Others(f, CampDoing.Market) > 0) return 0f;
                    x = 0.35f;
                    break;
                case CampDoing.Fire:
                    // Up in the night, rested: sitting up by the fire until they're tired again.
                    if (night) return 0.4f * Taste(f.seed, d) * NpcMindMath.CampFactor(d, f);
                    x = p == CampHour.Evening ? 1.6f : p == CampHour.Supper ? 0.9f : p == CampHour.Morning || p == CampHour.Noon ? 0.5f : 0.12f;
                    if (Cold(f.temperature)) x += 0.9f;
                    if (!f.fire) x *= 0.4f;
                    x *= 1f + 0.25f * f.social;
                    x *= 1f + 0.12f * Math.Min(5, Others(f, CampDoing.Fire) + Others(f, CampDoing.Talk) + Others(f, CampDoing.Stories));
                    if (f.child) x *= 0.8f;
                    if (f.settingUp) x *= 0.3f;
                    break;
                case CampDoing.Talk:
                    if (!grown || !f.companions || f.aptTalk <= 0f || night) return 0f;
                    x = p == CampHour.Evening ? 0.9f : p == CampHour.Supper || p == CampHour.Noon ? 0.6f : p == CampHour.Morning ? 0.3f : 0.15f;
                    x *= Math.Max(0.3f, 1f + 0.4f * f.social) * f.aptTalk;
                    x /= 1f + 0.4f * Others(f, CampDoing.Talk);
                    if (f.settingUp) x *= 0.3f;
                    break;
                case CampDoing.Game:
                    if (!grown || !(f.companions || f.games) || night) return 0f;
                    x = p == CampHour.Evening ? 0.55f : p == CampHour.Noon || p == CampHour.Supper ? 0.2f : 0.06f;
                    // Their own game standing in the camp draws them of an evening.
                    if (f.games && p != CampHour.Work) x *= 1.4f;
                    if (f.social < 0) x *= 0.6f;
                    x /= 1f + Others(f, CampDoing.Game);
                    if (f.settingUp) x *= 0.2f;
                    break;
                case CampDoing.Stories:
                    if (!grown || !f.children || f.aptTalk <= 0f || night || Others(f, CampDoing.Stories) > 0) return 0f;
                    x = p == CampHour.Evening ? 1.1f : p == CampHour.Supper ? 0.4f : p == CampHour.Noon ? 0.25f : 0.05f;
                    x *= f.aptTalk + 0.3f * Math.Max(0, f.social);
                    break;
                case CampDoing.Listen:
                    if (!f.child || night || Others(f, CampDoing.Stories) == 0) return 0f;
                    return 3f;
                case CampDoing.Pray:
                    if (!grown || f.scoffer || night) return 0f;
                    if (f.devout) x = p == CampHour.Morning ? 1.2f : p == CampHour.Evening ? 0.7f : p == CampHour.Noon ? 0.3f : 0.15f;
                    else x = p == CampHour.Morning ? 0.15f : 0.04f;
                    x *= 1f + 0.2f * Math.Min(3, Others(f, CampDoing.Pray));
                    break;
                case CampDoing.Practise:
                    if (!grown || night) return 0f;
                    x = p == CampHour.Morning ? 0.35f : p == CampHour.Work ? 0.15f : p == CampHour.Evening ? 0.12f : 0.06f;
                    if (!f.weapon) x *= 0.4f;
                    if (f.fights) x *= 2.5f;
                    x *= Math.Max(0.7f, f.aptFight);
                    x /= 1f + 0.5f * Others(f, CampDoing.Practise);
                    if (f.settingUp) x *= 0.2f;
                    break;
                case CampDoing.Mend:
                    if (!grown || night) return 0f;
                    x = f.worn ? (p == CampHour.Evening ? 0.8f : p == CampHour.Noon ? 0.4f : p == CampHour.Work ? 0.35f : 0.2f)
                        : (p == CampHour.Evening ? 0.2f : 0.1f);
                    x *= Math.Max(0.7f, f.aptCraft);
                    if (f.settingUp) x *= 0.3f;
                    break;
                case CampDoing.Pastime:
                    if (!grown) return 0f;
                    x = p == CampHour.Evening ? 0.5f : p == CampHour.Noon || p == CampHour.Supper ? 0.25f : night ? 0.1f : 0.05f;
                    x *= 1f - 0.1f * Math.Max(0, f.industry) + 0.15f * Math.Max(0, -f.industry);
                    if (f.settingUp) x *= 0.3f;
                    break;
                case CampDoing.Walk:
                    if (!grown || night) return 0f;
                    x = p == CampHour.Evening ? 0.3f : p == CampHour.Morning ? 0.25f : p == CampHour.Noon ? 0.15f : 0.12f;
                    if (f.social < 0) x *= 1.6f;
                    x /= 1f + 0.6f * Others(f, CampDoing.Walk);
                    if (f.settingUp) x *= 0.3f;
                    break;
                case CampDoing.Play:
                    if (!f.child || night) return 0f;
                    x = f.settingUp ? 2f : p == CampHour.Work ? 2f : p == CampHour.Morning ? 1.4f : p == CampHour.Noon ? 1f : p == CampHour.Supper ? 0.8f : 0.7f;
                    break;
                default:
                    return 0f;
            }
            if (x <= 0f) return 0f;
            return x * Taste(f.seed, d) * NpcMindMath.CampFactor(d, f);
        }

        private static int Others(CamperFacts f, CampDoing d) => f.others != null && (int)d < f.others.Length ? Math.Max(0, f.others[(int)d]) : 0;

        /// <summary>The weights of every doing now, indexed by <see cref="CampDoing"/>.</summary>
        public static float[] Weights(CamperFacts f)
        {
            var w = new float[Count];
            foreach (var d in Chosen) w[(int)d] = Weight(d, f);
            return w;
        }

        /// <summary>A doing drawn by its weight (<paramref name="roll"/> from 0 to 1); None when nothing draws them.</summary>
        public static CampDoing Pick(float[] w, double roll)
        {
            if (w == null) return CampDoing.None;
            float total = 0f;
            for (int i = 0; i < w.Length; i++)
                if (w[i] > 0f) total += w[i];
            if (total <= 0f) return CampDoing.None;
            double left = roll * total;
            int last = -1;
            for (int i = 0; i < w.Length; i++)
            {
                if (w[i] <= 0f) continue;
                last = i;
                left -= w[i];
                if (left < 0) return (CampDoing)i;
            }
            return last < 0 ? CampDoing.None : (CampDoing)last;
        }

        /// <summary>How long a doing holds once chosen, in hours: a stretch of work or building the longest, a talk or a walk the shortest.</summary>
        public static (float lo, float hi) HoldHours(CampDoing d)
        {
            switch (d)
            {
                case CampDoing.Build: return (2f, 3f);
                case CampDoing.Labour: return (1.25f, 2.25f);
                case CampDoing.Market: return (1.5f, 2.5f);
                case CampDoing.Watch: return (2.5f, 3f);
                case CampDoing.Chores: return (0.75f, 1.5f);
                case CampDoing.Cook: return (0.75f, 1.25f);
                case CampDoing.Fire: return (1f, 2f);
                case CampDoing.Play: return (1f, 2f);
                case CampDoing.Rest: return (1f, 1.75f);
                case CampDoing.Mend: return (1f, 1.5f);
                case CampDoing.Game:
                case CampDoing.Stories:
                case CampDoing.Listen:
                case CampDoing.Practise:
                case CampDoing.Pastime:
                    return (0.75f, 1.25f);
                case CampDoing.Talk:
                case CampDoing.Walk:
                case CampDoing.Pray:
                case CampDoing.Animals:
                    return (0.5f, 1f);
                case CampDoing.Eat:
                case CampDoing.Sleep:
                    return (0.25f, 0.25f);
                default:
                    return (0.5f, 0.5f);
            }
        }

        public static int HoldTicks(CampDoing d, double roll)
        {
            var (lo, hi) = HoldHours(d);
            return (int)((lo + (hi - lo) * roll) * TicksPerHour);
        }

        /// <summary>
        /// What they are about still holds: its while isn't up, it is still open to them, and nothing else draws them far
        /// more (supper due for the best cook, the camp still to put up, a story begun for a child).
        /// </summary>
        public static bool Keeps(CampDoing d, int until, int now, CamperFacts f)
        {
            if (d == CampDoing.None || now >= until) return false;
            float own = Weight(d, f);
            if (own <= 0f) return false;
            foreach (var o in Chosen)
            {
                if (o == d) continue;
                float w = Weight(o, f);
                if (w >= 3f && w >= 2.5f * own) return false;
            }
            return true;
        }

        /// <summary>What their needs and turns call for before any choice: a meal, their turn at the watch, their bed (built first while setting up); None when nothing does.</summary>
        public static CampDoing Need(CamperFacts f, NpcRhythm r, bool hasMeal, bool watchTurn)
        {
            if (hasMeal && f.food < MealBelow(f.part, r)) return CampDoing.Eat;
            if (watchTurn && !f.child && f.rest > WatchRestFloor) return CampDoing.Watch;
            if (Sleeps(f.part, f.rest)) return BedFirst(f.settingUp, f.bedUnbuilt, f.child, f.rest) ? CampDoing.Build : CampDoing.Sleep;
            return CampDoing.None;
        }

        // ---------------- Turns and the group's moments ----------------

        /// <summary>
        /// Whose turn it is at the night's watch: in a camp of three grown-ups or more, one of them (two from six) for each
        /// three hours from nine at night to six in the morning, the turns going round from night to night.
        /// <paramref name="index"/> is their place among the grown-ups in a fixed order.
        /// </summary>
        public static bool OnWatch(int index, int adults, int hour, int day)
        {
            if (adults < MinWatchAdults || index < 0 || index >= adults) return false;
            hour = ((hour % 24) + 24) % 24;
            if (hour >= 6 && hour < 21) return false;
            int slot = ((hour - 21) + 24) % 24 / 3;
            int watchers = adults >= 6 ? 2 : 1;
            // The night belongs to the day it began on, so the turns don't jump at midnight.
            int night = hour < 6 ? day - 1 : day;
            for (int k = 0; k < watchers; k++)
                if ((((slot + night) * watchers + k) % adults + adults) % adults == index) return true;
            return false;
        }

        /// <summary>
        /// How long after the group's moment begins this one of them joins it, in ticks: within the spread, by the person
        /// and the moment, so the same people are not always first; the one it turns on (the leader, the caller) at once.
        /// </summary>
        public static int JoinDelay(int seed, int salt, int spreadTicks, bool leads = false) =>
            leads || spreadTicks <= 0 ? 0 : (int)(Hash01(seed, 31 + salt) * spreadTicks);

        /// <summary>The spread over which they join the packing up: a quarter of the hours they have for it, an hour at most.</summary>
        public static int PackSpread(int ticksLeft) => Math.Max(0, Math.Min(TicksPerHour, ticksLeft / 4));

        /// <summary>One grown-up keeps the children while the rest pack, when there are children about and three grown-ups or more; they join last.</summary>
        public static bool MindsChildren(bool children, int adults) => children && adults >= 3;
    }
}
