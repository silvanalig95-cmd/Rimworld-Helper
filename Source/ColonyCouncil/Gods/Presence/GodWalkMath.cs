using System;

namespace ColonyCouncil
{
    /// <summary>The kind of place a walking god goes to by its domain (Gods/Presence/GodWalk.cs).</summary>
    public enum WalkPlace
    {
        /// <summary>Open ground under the sky (the storm's, and anyone's when its own place isn't there).</summary>
        Open,
        /// <summary>The colony's fields (the harvest).</summary>
        Fields,
        /// <summary>A sick or hurt colonist's bed (healing).</summary>
        SickBed,
        /// <summary>The colony's walls and defences (war).</summary>
        Walls,
        /// <summary>A workbench (craft; the machine's before the colony has power).</summary>
        Workshop,
        /// <summary>The gate and the road out (the way).</summary>
        Road,
        /// <summary>The graves (the dead).</summary>
        Graves,
        /// <summary>A dark corner by night (the night).</summary>
        Dark,
        /// <summary>The kitchen fire or a hearth (the hearth).</summary>
        Hearth,
        /// <summary>Among trees (the wild).</summary>
        Trees,
        /// <summary>At the water's edge (the waters).</summary>
        Water,
        /// <summary>By the colony's machines (the machine).</summary>
        Machines,
        /// <summary>Bare ground with nothing on it (the void).</summary>
        Empty,
        /// <summary>Where the wild animals are (the hunt).</summary>
        Herd,
        /// <summary>Standing where it wants something done (GodWalk's wants).</summary>
        Want
    }

    /// <summary>What a colonist asks of a walking god by right-click.</summary>
    public enum WalkAsk
    {
        Kneel,
        Offer,
        Heal,
        Question
    }

    /// <summary>How a walking god answers someone who came to it, as the map shows it.</summary>
    public enum WalkAnswer
    {
        /// <summary>Its own short blessing on them.</summary>
        Blessing,
        /// <summary>Something of its own left beside them.</summary>
        Gift,
        /// <summary>An inspiration of its kind.</summary>
        Inspiration,
        /// <summary>The one they asked for is eased.</summary>
        Healed,
        /// <summary>It answers a question (in its words, or as the asker understood it).</summary>
        Words,
        /// <summary>It does not look at them.</summary>
        Ignored,
        /// <summary>It turns its back and walks a few steps off.</summary>
        TurnedAway,
        /// <summary>A scorned god rears up at them: they run.</summary>
        Frightens
    }

    /// <summary>What a walking god seems to want while it stays (shown by where it stands).</summary>
    public enum WalkWant
    {
        None,
        /// <summary>It stands at its own place, which nobody has honoured: someone kneels before it or brings it something.</summary>
        Honour,
        /// <summary>It waits by a cold hearth: someone lights it.</summary>
        Hearth,
        /// <summary>It looks at the unburied dead: someone buries them.</summary>
        Dead,
        /// <summary>It stands over someone hurt or sick and untended: someone tends them.</summary>
        Sick,
        /// <summary>It stands by a broken machine: someone mends it.</summary>
        Broken,
        /// <summary>It walks a field ready for harvest: someone brings it in.</summary>
        Harvest,
        /// <summary>It stands by a damaged wall: someone repairs it.</summary>
        Wall
    }

    /// <summary>What an angry walking god does when its want was ignored.</summary>
    public enum WalkAnger
    {
        None,
        /// <summary>A machine or a building near it breaks.</summary>
        Break,
        /// <summary>A strip of field near it wilts.</summary>
        Wither,
        /// <summary>Someone near it is frightened and runs.</summary>
        Frighten
    }

    /// <summary>How being near a walking god feels to someone of the colony.</summary>
    public enum WalkNear
    {
        None,
        /// <summary>Its devout: awe.</summary>
        Awe,
        /// <summary>Someone of no strong belief, near a god in good temper.</summary>
        Wonder,
        /// <summary>Someone of no strong belief near a god in bad temper.</summary>
        Unease,
        /// <summary>Someone in dread of it.</summary>
        Fear
    }

    /// <summary>
    /// The pure rules of a god walking on the map (Gods/Presence/GodWalk.cs; the player, 5 December 2026: "while she's cool
    /// and certainly having a godly presence, there isn't really any impact"): where each domain's god goes, how often it does
    /// its domain's work where it stays, how it answers those who come to it, how being near it feels, what it wants while it
    /// stays and what follows when that is done or ignored, how it changes the air and the land about it, how raiders near it
    /// falter, and what it leaves behind. Numbers only, free of game types.
    /// </summary>
    public static class GodWalkMath
    {
        // ================= 1. Its places =================

        /// <summary>The place a god of <paramref name="domain"/> goes to (by night the night's god to the dark, by day among trees).</summary>
        public static WalkPlace PlaceOf(string domain, bool night)
        {
            switch (domain)
            {
                case "Harvest": return WalkPlace.Fields;
                case "Storm": return WalkPlace.Open;
                case "Hunt": return WalkPlace.Herd;
                case "Healing": return WalkPlace.SickBed;
                case "War": return WalkPlace.Walls;
                case "Craft": return WalkPlace.Workshop;
                case "Way": return WalkPlace.Road;
                case "Dead": return WalkPlace.Graves;
                case "Night": return night ? WalkPlace.Dark : WalkPlace.Trees;
                case "Hearth": return WalkPlace.Hearth;
                case "Wild": return WalkPlace.Trees;
                case "Waters": return WalkPlace.Water;
                case "Machine": return WalkPlace.Machines;
                case "Void": return WalkPlace.Empty;
                default: return WalkPlace.Open;
            }
        }

        /// <summary>The machine's god before the colony has power stands by a workbench (every age its own way).</summary>
        public static WalkPlace ForAge(WalkPlace p, bool powered) => p == WalkPlace.Machines && !powered ? WalkPlace.Workshop : p;

        /// <summary>A free hour: the chance it sets out for one of its places.</summary>
        public const float GoChance = 0.6f;

        /// <summary>How many hours it stays at a place once there (at least, at most).</summary>
        public const int StayHoursMin = 2, StayHoursMax = 5;

        /// <summary>A place counts as reached within this many cells.</summary>
        public const float AtPlaceCells = 4f;

        // ================= 2. Its work where it stays =================

        /// <summary>At most one piece of its domain's work every this many hours.</summary>
        public const int WorkGapHours = 4;

        /// <summary>At most this many pieces of work a day.</summary>
        public const int WorksADay = 3;

        /// <summary>Its work is due: the gap since the last, and the day's count not yet reached.</summary>
        public static bool WorkDue(int hoursSinceWork, int worksToday) => hoursSinceWork >= WorkGapHours && worksToday < WorksADay;

        /// <summary>How far round it its work reaches (a field round it, the beds of a room, the graves of a yard).</summary>
        public const float WorkCells = 6f;

        /// <summary>How much a crop grows on with the harvest's god beside it (of its whole growth), and other plants with the wild's.</summary>
        public const float CropsOn = 0.08f, WildOn = 0.1f, RainOn = 0.05f;

        /// <summary>At most this many plants a piece of work grows on.</summary>
        public const int PlantsAWork = 14;

        /// <summary>How much an illness eases with the healer's god near (a share of its severity), and how much a wound closes.</summary>
        public const float IllnessEased = 0.25f, WoundClosed = 6f;

        /// <summary>How much of a building's health a piece of mending gives back, and how many buildings at most.</summary>
        public const float Mended = 0.3f;

        public const int MendedAtMost = 3;

        /// <summary>How rested a sleeper becomes with the night's god near, and a traveller with the way's.</summary>
        public const float SleepDeeper = 0.25f, Rested = 0.2f;

        /// <summary>How much dirt the void's god clears round it at once.</summary>
        public const int FilthCleared = 12;

        /// <summary>A craft or machine god beside someone making a thing: the piece one step finer, once in so many hours at most.</summary>
        public const int FinerGapHours = 8;

        /// <summary>One step finer, never past masterwork (a legendary piece stays the maker's own and their inspiration's).</summary>
        public static int Finer(int quality) => quality < 0 ? quality : quality >= 5 ? quality : quality + 1;

        /// <summary>Each work a walking god does where it stands, by its words key (CC_GodW_Work_*, CC_GodW_Saw_Work_*).</summary>
        public static readonly string[] WorkKeys =
        {
            "Harvest", "Wild", "Storm", "Healing", "HealingWound", "Hunt", "War", "Craft", "Way", "Night", "Dead", "DeadAny", "Hearth", "HearthLit", "Waters",
            "WatersGreen", "Machine", "MachineMend", "Void"
        };

        /// <summary>A work's place in a stay's record of works seen, or -1.</summary>
        public static int WorkBit(string key) => Array.IndexOf(WorkKeys, key);

        /// <summary>The first time each work is seen in a stay, it goes into the colony's book; after that only on the map.</summary>
        public static bool Booked(int seen, int work) => work >= 0 && work < 31 && (seen & (1 << work)) != 0;

        public static int Book(int seen, int work) => work >= 0 && work < 31 ? seen | (1 << work) : seen;

        // ================= 3. Those who come to it =================

        /// <summary>It answers at most this many people a day; past that it looks at no one.</summary>
        public const int AnswersADay = 3;

        /// <summary>Its temper with the colony this stay: from -3 (angry) to 3 (pleased).</summary>
        public const int TemperMin = -3, TemperMax = 3;

        public static int Temper(int t) => Math.Max(TemperMin, Math.Min(TemperMax, t));

        /// <summary>
        /// Its temper as it answers: this stay's (wants done or ignored, offerings, scorn) and the colony's standing with it
        /// (-100 to 100: below -30 one worse, above 30 one better).
        /// </summary>
        public static int TemperNow(int stay, float favour) => Temper(stay + (favour <= -30f ? -1 : favour >= 30f ? 1 : 0));

        /// <summary>
        /// How it answers someone who came to it: <paramref name="stance"/> theirs toward it, <paramref name="temper"/> its
        /// temper now, <paramref name="ownWork"/> the ask is its own work (a healer asked to heal), <paramref name="fit"/> how
        /// well an offering suits it (0 to about 1.5), <paramref name="answered"/> how many it answered today,
        /// <paramref name="canInspire"/> it has an inspiration of its kind to give, <paramref name="roll"/> 0 to 1.
        /// A scorned god in a black temper frightens a scoffer or one in dread of it; past the day's answers, or angry, it
        /// turns away; a scoffer is often ignored. Kneeling may bring its blessing (the devout most); an offering that suits it
        /// a blessing or a gift; asking it to heal, a healing (its own work most); a question, its words, sometimes an
        /// inspiration.
        /// </summary>
        public static WalkAnswer Answer(WalkAsk ask, TouchStance stance, int temper, bool ownWork, float fit, int answered, bool canInspire, float roll)
        {
            if (float.IsNaN(roll)) roll = 0.5f;
            bool scorns = stance == TouchStance.Scoffer || stance == TouchStance.Dreads;
            if (temper <= -2 && scorns && roll < 0.5f) return WalkAnswer.Frightens;
            if (answered >= AnswersADay || temper <= -2) return WalkAnswer.TurnedAway;
            if (stance == TouchStance.Scoffer && roll < 0.5f) return WalkAnswer.Ignored;
            float lean = 0.1f * temper + (stance == TouchStance.Devoted ? 0.15f : 0f);
            switch (ask)
            {
                case WalkAsk.Kneel:
                    return roll < 0.3f + lean ? WalkAnswer.Blessing : canInspire && roll < 0.42f + lean ? WalkAnswer.Inspiration : WalkAnswer.Ignored;
                case WalkAsk.Offer:
                {
                    float f = Math.Max(0f, Math.Min(1.5f, fit));
                    float take = 0.25f + 0.4f * f + lean;
                    if (roll >= take) return WalkAnswer.Ignored;
                    return roll < take * 0.4f ? WalkAnswer.Gift : WalkAnswer.Blessing;
                }
                case WalkAsk.Heal:
                    return roll < (ownWork ? 0.7f : 0.3f) + lean ? WalkAnswer.Healed : WalkAnswer.Ignored;
                default:
                    return canInspire && roll < 0.15f + lean ? WalkAnswer.Inspiration : WalkAnswer.Words;
            }
        }

        /// <summary>How its temper this stay moves with an answer: an offering it took pleases it, a scoffer's ask displeases it.</summary>
        public static int TemperAfter(int temper, WalkAsk ask, WalkAnswer a, TouchStance stance)
        {
            if (ask == WalkAsk.Offer && (a == WalkAnswer.Blessing || a == WalkAnswer.Gift)) return Temper(temper + 1);
            if (stance == TouchStance.Scoffer && a == WalkAnswer.Ignored) return Temper(temper - 1);
            return temper;
        }

        /// <summary>The asker's mood after its answer (Rimfolk_Thought_GodAnswered's stage): blessed, answered, ignored, turned away, frightened.</summary>
        public static int AnswerMood(WalkAnswer a)
        {
            switch (a)
            {
                case WalkAnswer.Blessing:
                case WalkAnswer.Gift:
                case WalkAnswer.Healed:
                    return 0;
                case WalkAnswer.Inspiration:
                case WalkAnswer.Words:
                    return 1;
                case WalkAnswer.Ignored: return 2;
                case WalkAnswer.TurnedAway: return 3;
                default: return 4;
            }
        }

        /// <summary>The favour an answer moves (hidden): an offering taken, a want honoured by kneeling, a scorn.</summary>
        public static float FavourOf(WalkAsk ask, WalkAnswer a) =>
            ask == WalkAsk.Offer && (a == WalkAnswer.Blessing || a == WalkAnswer.Gift) ? 3f : ask == WalkAsk.Kneel && a != WalkAnswer.TurnedAway ? 0.5f : 0f;

        // ================= 4. Those near it =================

        /// <summary>How far round it someone feels it (with the sight of it).</summary>
        public const float FeltCells = 12f;

        /// <summary>
        /// How being near it feels: awe for its devout, fear for one in dread of it, nothing for a scoffer; someone of no
        /// strong belief wonders at it, and is uneasy near it when its temper is bad.
        /// </summary>
        public static WalkNear Near(TouchStance s, int temper)
        {
            switch (s)
            {
                case TouchStance.Devoted: return WalkNear.Awe;
                case TouchStance.Dreads: return WalkNear.Fear;
                case TouchStance.Scoffer: return WalkNear.None;
                default: return temper < 0 ? WalkNear.Unease : WalkNear.Wonder;
            }
        }

        /// <summary>The thought's stage for a feeling (Rimfolk_Thought_NearGod), or -1 for none.</summary>
        public static int NearStage(WalkNear n) => n == WalkNear.None ? -1 : (int)n - 1;

        /// <summary>
        /// An hour near it moves a firm believer of a faith that doesn't hold to it (<paramref name="otherFaith"/>): their
        /// certainty wavers a little (a share of one), never below <see cref="WaverFloor"/>; its devout grow steadier. Nothing
        /// for a scoffer, someone unsure, or one whose own faith holds to it.
        /// </summary>
        public static float Waver(TouchStance s, float certainty, bool otherFaith)
        {
            if (s == TouchStance.Devoted) return certainty < 1f ? 0.01f : 0f;
            if (s != TouchStance.Ordinary || !otherFaith || certainty < 0.5f) return 0f;
            return -Math.Min(0.006f, Math.Max(0f, certainty - WaverFloor));
        }

        public const float WaverFloor = 0.4f;

        // ================= 5. The animals =================

        /// <summary>Predators within this many cells of it leave off hunting.</summary>
        public const float PredatorCells = 16f;

        /// <summary>An animal near it takes to following it this hour (the hunt's and the wild's most, the others less).</summary>
        public static float TrainChance(string domain) => domain == "Hunt" || domain == "Wild" ? 0.5f : domain == "Harvest" || domain == "Waters" ? 0.25f : 0.12f;

        /// <summary>A wild animal that walked with it for a day or more may stay with the colony when it goes.</summary>
        public static bool WildStays(float hoursWith, string domain, float roll) => hoursWith >= 24f && roll < (domain == "Hunt" || domain == "Wild" ? 0.35f : 0.15f);

        /// <summary>A hurt animal near it is healed at most once this many hours.</summary>
        public const int AnimalHealHours = 12;

        // ================= 6. The land and the air =================

        /// <summary>
        /// The heat it gives off where it stands, each time the near effects run (about every eight seconds): the warm domains
        /// warm a room as a small fire would, the cold ones chill it; under the sky it is lost in the air.
        /// </summary>
        public static float Heat(string domain)
        {
            switch (domain)
            {
                case "Hearth":
                case "Harvest":
                case "Craft":
                case "War":
                    return 110f;
                case "Night":
                case "Dead":
                case "Void":
                    return -90f;
                case "Waters":
                    return -40f;
                default:
                    return 0f;
            }
        }

        /// <summary>The domains whose god keeps fires near it steady (small, not spreading); near the others a fire goes out.</summary>
        public static bool KeepsFire(string domain) => domain == "Hearth" || domain == "Craft" || domain == "War";

        /// <summary>A fire near a fire-keeping god burns no larger than this.</summary>
        public const float SteadyFire = 0.35f;

        /// <summary>Fires within this many cells answer it.</summary>
        public const float FireCells = 7f;

        /// <summary>
        /// The weather its coming brings, once a day at most (the game's weathers by name; null for none): the storm's a
        /// thunderstorm (a hard snow when freezing), the waters' rain (soft snow when freezing, fog when it already rains), the
        /// harvest's rain when the land is dry and warm, fog for the night's after dark and the dead's.
        /// </summary>
        public static string WeatherOf(string domain, bool freezing, bool raining, bool night, bool dry)
        {
            switch (domain)
            {
                case "Storm": return freezing ? "SnowHard" : raining ? null : "RainyThunderstorm";
                case "Waters": return freezing ? "SnowGentle" : raining ? "FoggyRain" : "Rain";
                case "Harvest": return !freezing && dry && !raining ? "Rain" : null;
                case "Night": return night && !raining ? "Fog" : null;
                case "Dead": return !raining ? "Fog" : null;
                default: return null;
            }
        }

        /// <summary>The chance on a day that its weather comes (one day in four).</summary>
        public const float WeatherChance = 0.25f;

        /// <summary>The chance each hour, until it has once that day, so that a whole day brings it <see cref="WeatherChance"/>.</summary>
        public static readonly float WeatherHourChance = (float)(1.0 - Math.Pow(1.0 - WeatherChance, 1.0 / 24.0));

        /// <summary>Plants within this many cells grow on a little each hour it stands there (the green domains).</summary>
        public const float GrowCells = 3f;

        public static float HourlyGrowth(string domain) => domain == "Wild" || domain == "Harvest" ? 0.012f : 0f;

        // ================= 7. Others on the map =================

        /// <summary>Raiders within this many cells of it may falter.</summary>
        public const float RaiderCells = 8f;

        /// <summary>
        /// A raider near it falters for a moment (each time the near effects run), and a person among them may break and run
        /// (at most <see cref="FleeAStay"/> a stay). The war's god doesn't shake raiders: it steadies the colony's fighters.
        /// </summary>
        public static float FalterChance(string domain) => domain == "War" ? 0f : 0.12f;

        public static float FleeChance(string domain) => domain == "War" ? 0f : 0.03f;

        public const int FleeAStay = 3;

        /// <summary>The war's god steadies the colony's fighters within this many cells of it.</summary>
        public static bool Steadies(string domain) => domain == "War";

        public const float SteadyCells = 10f;

        /// <summary>A visitor brings it a small gift at most this many times a stay, at this chance an hour while visitors are near.</summary>
        public const int GiftsAStay = 2;

        public const float GiftChance = 0.2f;

        // ================= 8. What it wants =================

        /// <summary>It wants something only once it has been here this many hours, at most this many times a stay.</summary>
        public const int WantAfterHours = 6, WantsAStay = 2;

        /// <summary>A want left this many hours is ignored.</summary>
        public const int WantWaitHours = 30;

        /// <summary>
        /// What it wants, by its domain first and then anything any god would want, from what is on the map: the domain's own
        /// wants (the hearth's cold fire, the dead's unburied, the healer's untended, the machine's and the craft's broken, the
        /// harvest's ripe field, the war's damaged wall), else to be honoured at its place, else nothing.
        /// </summary>
        public static WalkWant WantFor(string domain, bool hasPlace, bool coldHearth, bool unburied, bool untended, bool broken, bool ripe, bool damagedWall)
        {
            switch (domain)
            {
                case "Hearth" when coldHearth: return WalkWant.Hearth;
                case "Dead" when unburied: return WalkWant.Dead;
                case "Healing" when untended: return WalkWant.Sick;
                case "Machine" when broken:
                case "Craft" when broken:
                    return WalkWant.Broken;
                case "Harvest" when ripe:
                case "Wild" when ripe:
                    return WalkWant.Harvest;
                case "War" when damagedWall: return WalkWant.Wall;
            }
            if (unburied) return WalkWant.Dead;
            return hasPlace ? WalkWant.Honour : WalkWant.None;
        }

        /// <summary>Where a want stands: done, still waiting, or ignored (left too long).</summary>
        public enum WantState
        {
            Waiting,
            Done,
            Ignored
        }

        public static WantState Want(bool done, int hoursWaiting) => done ? WantState.Done : hoursWaiting >= WantWaitHours ? WantState.Ignored : WantState.Waiting;

        /// <summary>
        /// An ignored want's anger, at most once a stay, after the shared harm budget's roll (the dangers on the map): which
        /// thing it does, by what is near it (a machine to break, a field to wilt, someone to frighten), by <paramref name="roll"/>.
        /// </summary>
        public static WalkAnger Anger(bool machine, bool field, bool someone, float roll)
        {
            int n = (machine ? 1 : 0) + (field ? 1 : 0) + (someone ? 1 : 0);
            if (n == 0 || float.IsNaN(roll)) return WalkAnger.None;
            int pick = Math.Min(n - 1, (int)(roll * n));
            if (machine && pick-- == 0) return WalkAnger.Break;
            if (field && pick-- == 0) return WalkAnger.Wither;
            return someone ? WalkAnger.Frighten : WalkAnger.None;
        }

        /// <summary>The base chance an ignored want turns to anger (before the harm budget's scale).</summary>
        public const float AngerChance = 0.6f;

        /// <summary>How many crops of a strip wilt at most, and how far back they are set (a share of their growth kept).</summary>
        public const int WitherAtMost = 6;

        public const float WitherKeeps = 0.35f;

        /// <summary>The favour a want moves (hidden): done, ignored.</summary>
        public const float WantDone = 4f, WantIgnored = -5f;

        // ================= 9 and 10. Its stay, and what is remembered =================

        /// <summary>A place it stood this many hours or more becomes a place the colony remembers (a mark people visit).</summary>
        public const int MarkHours = 8;

        public static bool StoodLong(int hours) => hours >= MarkHours;

        /// <summary>The place it stood longest, kept as it moves: the one now replaces the best when it has lasted longer.</summary>
        public static bool Better(int nowHours, int bestHours) => nowHours > bestHours;

        /// <summary>The colony's people who were near it this many hours of a stay share the memory of it.</summary>
        public const int SharedHours = 3;

        // ================= 11. Its light on the portrait =================

        /// <summary>
        /// How strongly its light falls on someone's large portrait: by how near they stand within its light's reach, a little
        /// less by day (a god's light isn't outshone as a lamp's is), 0 beyond it.
        /// </summary>
        public static float PortraitLight(float distance, float radius, float sun)
        {
            if (float.IsNaN(distance) || radius <= 0f || distance > radius) return 0f;
            float near = 1f - distance / radius;
            float day = Math.Max(0f, Math.Min(1f, (sun - 0.3f) / 0.4f));
            return Math.Max(0f, Math.Min(1f, near * 1.2f)) * (1f - 0.35f * day);
        }
    }
}
