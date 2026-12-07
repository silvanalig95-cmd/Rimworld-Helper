using System;

namespace ColonyCouncil
{
    /// <summary>
    /// What the colony asks for when it hires people from outside for a piece of work (Services/; docs/bounties.md). The
    /// bounty on enemies on the land is the first; later kinds (guards on contract, escorts, work crews, healers, teachers,
    /// scouts, a guide, a messenger, goods on order, a commissioned piece) go at the end, and last the colony's own people hired
    /// out to others. Saved by number: new ones go at the end.
    /// </summary>
    public enum HiredWork : byte
    {
        /// <summary>A band of hunters comes for enemies on the land and is paid when they are dead or gone.</summary>
        Bounty,
        /// <summary>Guards stay on the colony's map while the contract runs, for a season or open-ended, paid by the day or the season (Services/Guards.cs).</summary>
        Guards,
        /// <summary>Fighters go with the colony's next caravan and come back with it, paid when back (Services/Escorts.cs).</summary>
        Escort,
        /// <summary>A building crew builds the colony's blueprints from its stores, paid by the work done (Services/Hands*.cs).</summary>
        Builders,
        /// <summary>Hands bring the colony's ripe crops in and carry them to its stores, by the day or for a share (Services/Hands*.cs).</summary>
        Harvest,
        /// <summary>Carriers take a load of the colony's goods to a town to sell or give, or bring one back (Services/Haulers.cs).</summary>
        Haulers,
        /// <summary>A travelling doctor tends the colony's sick and wounded for some days and does its operations (Services/Hands*.cs).</summary>
        Doctor,
        /// <summary>A master stays some days and teaches one skill to the colonists who sit with them (Services/Hands*.cs).</summary>
        Teacher,
        /// <summary>A tamer tames the wild animals the colony names and trains its own, paid an animal (Services/Hands*.cs).</summary>
        Tamer,
        /// <summary>Scouts go out some days and come back with a place of the kind asked for, found or not (Services/Scouts.cs).</summary>
        Scouts,
        /// <summary>A guide goes with the colony's next caravan, out of sight: faster, safer, finding food on the way (Services/Guides.cs).</summary>
        Guide,
        /// <summary>A messenger carries the colony's letters, a request's word or a warning further than its post (Services/Messengers.cs).</summary>
        Messenger,
        /// <summary>A people brings goods the colony orders from its towns' stock, by their courier (Services/Orders.cs).</summary>
        Order,
        /// <summary>A craftsman of a people makes one piece for the colony and their courier brings it (Services/Commissions.cs).</summary>
        Commission,
        /// <summary>
        /// The other way round: the colony's own people do a piece of work for another people, asked by them or offered on the
        /// board, away at their town or on the colony's map (Services/Lend*.cs).
        /// </summary>
        Lend
    }

    /// <summary>What scouts look for. Saved by number.</summary>
    public enum ScoutSeek : byte
    {
        /// <summary>Ruins worth searching: an old place with something left in it.</summary>
        Ruins,
        /// <summary>A camp or town of a people at war with the colony.</summary>
        EnemyCamp,
        /// <summary>Where a herd of wild animals grazes.</summary>
        Herd,
        /// <summary>A town that trades in a kind of goods.</summary>
        Market,
        /// <summary>A site of the game's own quests that is near.</summary>
        QuestSite
    }

    /// <summary>What a hired messenger carries. Saved by number.</summary>
    public enum MessageErrand : byte
    {
        /// <summary>The colony's letters waiting in its mailbag (a dealing's among them), straight to their towns.</summary>
        Letters,
        /// <summary>The word of one of the colony's open requests, to the peoples its own word did not reach.</summary>
        Word,
        /// <summary>A warning to a friendly people of an enemy of theirs near the colony.</summary>
        Warning
    }

    /// <summary>What kind of piece a craftsman makes for the colony. Saved by number.</summary>
    public enum PieceKind : byte
    {
        Weapon,
        Apparel,
        Art,
        Furniture
    }

    /// <summary>Which of the colony's blueprints a building crew builds. Saved by number.</summary>
    public enum BuildScope : byte
    {
        /// <summary>Every blueprint and unfinished frame of the colony's on the map, those laid later too.</summary>
        All,
        /// <summary>Those inside one of the colony's areas (the game's own areas, drawn with its area tool).</summary>
        Area,
        /// <summary>Those the colony marked for them (the blueprint's button).</summary>
        Marked
    }

    /// <summary>What carriers do with a load. Saved by number.</summary>
    public enum HaulErrand : byte
    {
        /// <summary>Sell the colony's goods in a town, at its price less their cut.</summary>
        Sell,
        /// <summary>Give the colony's goods to a town's people, a gift their people hear of.</summary>
        Deliver,
        /// <summary>Buy goods in a town with the colony's silver and bring them back.</summary>
        Buy
    }

    /// <summary>How the colony pays for a piece of work. Saved by number: new ones go at the end.</summary>
    public enum ServicePay : byte
    {
        Silver,
        /// <summary>Goods from the colony's stores they value (a defName, or PlayCarry's word), so many.</summary>
        Goods,
        /// <summary>What the work leaves (a machine's parts, a beast's hide and meat, what the enemies carried), carried off by them.</summary>
        Spoils,
        /// <summary>A share of what they bring in (harvest hands: one in ten of what they reap), kept in their packs as they go.</summary>
        Share
    }

    /// <summary>When the colony pays. A bounty is paid when it is done; guards would be paid by the day. Saved by number.</summary>
    public enum ServicePayWhen : byte
    {
        OnDone,
        UpFront,
        PerDay,
        /// <summary>A season's wages paid at its start, for less than by the day (guards).</summary>
        PerSeason,
        /// <summary>By the work done (a building crew: so much for each 1000 of the blueprints' work to build), settled every few days.</summary>
        ByWork,
        /// <summary>By the piece (a tamer: so much an animal tamed, so much an animal trained), settled every few days.</summary>
        PerPiece
    }

    /// <summary>How hired guards live while they stay. Saved by number.</summary>
    public enum GuardLiving : byte
    {
        /// <summary>Their own camp at a spot the colony picks (or one they choose), feeding themselves off the land: dearer.</summary>
        Camp,
        /// <summary>The colony's beds (those it marks for them first) and its meals: cheaper, and the colony's stores feed them.</summary>
        Beds
    }

    /// <summary>How a contract of guards or escorts ended. Saved by number.</summary>
    public enum HireEnd : byte
    {
        None,
        /// <summary>The term was kept to its end (guards), or they came back with the caravan (escorts).</summary>
        Kept,
        /// <summary>The colony ended it and paid what was owed.</summary>
        Dismissed,
        /// <summary>The pay stopped: they left unpaid.</summary>
        Unpaid,
        /// <summary>They would not stay (their spirits too low).</summary>
        Quit,
        /// <summary>They lost too many of their own.</summary>
        Losses,
        /// <summary>None of them is left (fallen, or gone).</summary>
        Gone,
        /// <summary>The colony turned on them, or their people went to war with it.</summary>
        Betrayed,
        /// <summary>No caravan set out for them to go with.</summary>
        NoCaravan,
        /// <summary>The caravan they went with is lost.</summary>
        CaravanLost,
        /// <summary>The work is done: the blueprints built, the animals tamed, the load sold, given or brought back (work and skills).</summary>
        Done,
        /// <summary>Nothing left they could do for a while (no materials, nothing to build): they went home.</summary>
        Idle,
        /// <summary>Carriers lost the load on the road.</summary>
        Robbed,
        /// <summary>The last of them left the band to join the colony (Guards.TakeIn): nobody is left to serve.</summary>
        Joined
    }

    /// <summary>Where a request stands. Saved by number: new ones go at the end.</summary>
    public enum RequestStage : byte
    {
        /// <summary>The word is being sent (the caller at the console, the fire being laid).</summary>
        Sending,
        /// <summary>The word is out: offers come in, and the colony may take one.</summary>
        Open,
        /// <summary>An offer was taken: a contract was made from it.</summary>
        Taken,
        /// <summary>Nobody took it, or nobody was chosen, by the time it closed.</summary>
        Lapsed,
        /// <summary>The colony took it back.</summary>
        Withdrawn
    }

    /// <summary>Why a people would take a piece of work, the strongest reason first. Saved by number.</summary>
    public enum TakerWhy : byte
    {
        None,
        /// <summary>The colony's ally.</summary>
        Ally,
        /// <summary>Their living is fighting for pay (the Ashen Banner, a mod's mercenaries).</summary>
        Mercenaries,
        /// <summary>Their calling fits the work: salvagers for machines, hunters for beasts.</summary>
        Calling,
        /// <summary>At war with the enemy's people.</summary>
        OldFoe,
        /// <summary>Only at peace with the colony, for the pay.</summary>
        Peace
    }

    /// <summary>How the colony sends the word out, by its means. Saved by number.</summary>
    public enum WordWay : byte
    {
        None,
        /// <summary>A call over the comms console, where both sides have one.</summary>
        Comms,
        /// <summary>A signal fire laid and lit by the gate, which the neighbours' watchers see.</summary>
        Fire
    }

    /// <summary>
    /// The rules of the frame every hired piece of work shares (docs/bounties.md, "The frame"): a request posted, offers
    /// answering it over some hours, one taken as a contract, the work done on the map, payment settled; and the balance's
    /// knobs, in one place. The bounty's own rules are in <see cref="BountyMath"/>. Pure: Tools/Tests/BountyTests.cs checks them.
    /// </summary>
    public static class ServiceMath
    {
        public const int HourTicks = 2500, DayTicks = 60000;

        // ================= Balance: the knobs =================
        // Every piece of hired work reads its price and whether anyone answers from here, so the balance is tuned in one
        // place (the player, 3 December 2026: "the prices should be according, and maybe it's not that easy to find a
        // specific person for the job ... if it's too OP or so, we can adjust"; docs/bounties.md, "Balance").

        /// <summary>The price: silver a point of the work's danger (the enemies' strength, as the Banner's contract prices a camp).</summary>
        public const float DangerPerPoint = 0.6f;

        /// <summary>The price: what each of their people asks for the risk, and a day's wage each for the road there and back.</summary>
        public const float FeeEach = 40f, DayWage = 10f;

        /// <summary>No piece of work is cheaper than this or dearer than that.</summary>
        public const int MinPrice = 150, MaxPrice = 2500;

        /// <summary>
        /// The chance a people answers at all, by why they would (an ally, mercenaries, a calling that fits, an old foe, merely
        /// at peace: that one by their goodwill, from <see cref="PeaceLeast"/> to <see cref="PeaceMost"/>). Raised on 5 December
        /// 2026 (0.419.4) after the player had no hired help come at all: "don't make it so challenging that there's almost no
        /// offers available ... Or if I have to be basically allied to other nations for them to come".
        /// </summary>
        public const float AllyChance = 0.9f, MercenaryChance = 0.8f, CallingChance = 0.75f, OldFoeChance = 0.65f, PeaceLeast = 0.3f, PeaceMost = 0.6f;

        /// <summary>A price half again as high draws this much more.</summary>
        public const float GenerousMore = 0.15f;

        /// <summary>Nearer than this many tiles is close enough; past <see cref="FarTiles"/> few will come, never less than <see cref="FarLeast"/> of the chance.</summary>
        public const float NearTiles = 10f, FarTiles = 50f, FarLeast = 0.45f;

        /// <summary>In winter the roads are hard and fewer set out.</summary>
        public const float WinterFactor = 0.8f;

        /// <summary>Their nearest town's fortune (struggling, poor, steady, thriving, flourishing): a struggling town spares few fighters.</summary>
        public static readonly float[] FortuneFactors = { 0.55f, 0.8f, 1f, 1.1f, 1.15f };

        /// <summary>Their strength: a people of one town spares fewer than one of many.</summary>
        public const float OneTownFactor = 0.8f, ManyTownsFactor = 1.1f;

        /// <summary>Their asking against what the colony offered: an ally less, a calling or an old foe a little less, a mere neighbour more.</summary>
        public const float AllyAsks = 0.85f, CallingAsks = 0.95f, OldFoeAsks = 0.95f, PeaceAsks = 1.15f;

        /// <summary>Now and then an answer is a dear one: they ask half again as much.</summary>
        public const float DearChance = 0.25f, DearFactor = 1.5f;

        /// <summary>Requests of one kind open at once at a home (one bounty at a time).</summary>
        public const int MaxOpen = 1;

        /// <summary>A signal fire is seen by peoples whose nearest town is this near (tiles); a call over the comms console reaches any people with a radio.</summary>
        public const float FireTiles = 35f;

        /// <summary>
        /// When the word reached peoples who would take the work and none of them answered by their own chance, the likeliest of
        /// them answers all the same this often (the player, 5 December 2026: "I haven't had any of them come"). Not for a
        /// hired messenger's further word, which only adds to what came.
        /// </summary>
        public const float SomeoneAnswers = 0.85f;

        /// <summary>
        /// A signal fire is laid within this many cells of the mailbag (or the gate), and no nearer than <see cref="FireFromBag"/>
        /// to the bag, clear of the three rings round it where couriers stand and set goods down (CarrierMath.RingOffset), or
        /// <see cref="FireFromGate"/> to the gate.
        /// </summary>
        public const float FireReach = 9f;

        public const int FireFromBag = 4, FireFromGate = 2;

        /// <summary>Whether a cell this far from the mailbag (or the gate) may hold the signal fire.</summary>
        public static bool FireNear(int dx, int dz, bool mailbag) =>
            Math.Max(Math.Abs(dx), Math.Abs(dz)) >= (mailbag ? FireFromBag : FireFromGate) && dx * dx + dz * dz <= FireReach * FireReach;

        /// <summary>Whether the likeliest people reached answers all the same: nobody answered, someone was reached, not a messenger's further word, and the roll.</summary>
        public static bool LikeliestAnyway(bool anyAnswered, int reached, bool further, float roll) => !anyAnswered && reached > 0 && !further && roll < SomeoneAnswers;

        // ---------------- Guards on contract and escorts (Services/Guards.cs, Services/Escorts.cs, HiredMath) ----------------
        // The player, 3 December 2026: prices that cost something real, the right people not always to be found, hired people
        // always outsiders the colony never commands, joining the colony only by special circumstance and never bought.

        /// <summary>
        /// A guard's wage a day, by the worth of their people's age (tribal, medieval, industrial, spacer): their kit and
        /// training cost what their age's do. Three medieval guards in the colony's beds: 45 silver a day, 680 a season.
        /// </summary>
        public static readonly float[] GuardDayWageByAge = { 11f, 15f, 22f, 32f };

        /// <summary>
        /// Their own camp, feeding themselves off the land, costs this much more than the colony's beds and meals (whose food
        /// the colony pays for out of its stores instead).
        /// </summary>
        public const float CampExtra = 1.25f;

        /// <summary>A season's wages paid at its start cost this share of fifteen days by the day (the board's discount for paying ahead).</summary>
        public const float SeasonDiscount = 0.9f;

        /// <summary>Guards in good spirits renew for this share of the old wage.</summary>
        public const float RenewDiscount = 0.95f;

        /// <summary>Mercenaries live by it and ask this much more than others for the same work.</summary>
        public const float MercenaryWage = 1.15f;

        /// <summary>An escort's wage a day away is a guard's times this (the road's risk); they also take the fee each (<see cref="FeeEach"/>) for coming.</summary>
        public const float EscortFactor = 1.2f;

        /// <summary>
        /// How many fighters the colony may ask for: <see cref="GuardsLeast"/>, one more for each <see cref="WealthPerGuard"/>
        /// of the home's wealth, <see cref="GuardsMost"/> at most; a people of one town spares <see cref="OneTownSends"/>, of two
        /// or three <see cref="FewTownsSends"/>, of more <see cref="GuardsMost"/>.
        /// </summary>
        public const int GuardsLeast = 2, GuardsMost = 6, OneTownSends = 3, FewTownsSends = 4;

        public const float WealthPerGuard = 40000f;

        /// <summary>
        /// The right people are not always to be found: a request for guards draws this share of a bounty's answers (a long
        /// contract is a bigger ask), an open-ended one this share again, an escort this share; and an answer sends one fewer
        /// than asked this often.
        /// </summary>
        public const float GuardFind = 0.8f, OpenEndedFind = 0.85f, EscortFind = 0.9f, FewerChance = 0.3f;

        /// <summary>Wages by the day are settled this often (days), and at the end; a payment the stores can't make waits this many hours before they go.</summary>
        public const int PayEveryDays = 3, UnpaidGraceHours = 24;

        /// <summary>
        /// Their spirits (0 to 100): they start at <see cref="MoraleStart"/>, renew a season only at <see cref="RenewAt"/> or
        /// more, and give notice below <see cref="QuitBelow"/>. A day: housed in a bed or their own camp <see cref="MoraleHoused"/>,
        /// sleeping rough <see cref="MoraleRough"/>, fed <see cref="MoraleFed"/>, going hungry <see cref="MoraleHungry"/>; a
        /// payment on time <see cref="MoralePaid"/>, one missed <see cref="MoraleMissed"/>; a comrade lost <see cref="MoraleComrade"/>;
        /// a fight won with them in it <see cref="MoraleFight"/>; tended by the colony's doctor <see cref="MoraleTended"/>.
        /// </summary>
        public const float MoraleStart = 60f, RenewAt = 45f, QuitBelow = 25f;

        public const float MoraleHoused = 2f, MoraleRough = -6f, MoraleFed = 1f, MoraleHungry = -8f, MoralePaid = 3f, MoraleMissed = -15f, MoraleComrade = -18f,
            MoraleFight = 5f, MoraleTended = 3f;

        /// <summary>They end it themselves once this share of those who came has fallen.</summary>
        public const float LosesTooMany = 0.5f;

        /// <summary>
        /// Joining the colony, rarely and never for pay: only after <see cref="JoinAfterDays"/> of service, with spirits at
        /// <see cref="JoinMorale"/> or more and a circumstance worth a story (a bond with one of the colony, their own people
        /// gone or broken, a debt of life); then once a week this chance, at most one a contract and one in
        /// <see cref="JoinGapDays"/> at the colony.
        /// </summary>
        public const float JoinAfterDays = 30f, JoinMorale = 60f, JoinWeekly = 0.05f, JoinGapDays = 120f;

        /// <summary>A bond strong enough to stay for: this opinion of one of the colony.</summary>
        public const int JoinBond = 60;

        /// <summary>Escorts wait at the gate this many days for a caravan to set out, then go home with the fee each for their trouble.</summary>
        public const float EscortWaitDays = 4f;

        /// <summary>Guard contracts at once at a home (one band of guards), and escorts at once at a home.</summary>
        public const int MaxGuardContracts = 1, MaxEscortContracts = 1;

        // ---------------- Work and skills (Services/Hands*.cs, Services/Haulers.cs, HandsMath) ----------------
        // The player, 3 December 2026: "hiring people to do certain things, NPCs, could be expanded in many different ways ...
        // not only necessarily defense", with the same rules as the guards: prices that cost something real, the right person
        // not always found, hired people never the colony's to command, joining only rarely and never bought.

        /// <summary>
        /// A hand's wage a day for plain work (harvest hands, and carriers on the road), by their people's age (tribal, medieval,
        /// industrial, spacer). Four medieval harvest hands for ten days: 400 silver.
        /// </summary>
        public static readonly float[] HandDayWageByAge = { 7f, 10f, 15f, 22f };

        /// <summary>
        /// Builders are paid by the work done: silver for each 1000 of the blueprints' work to build, by their people's age, at
        /// a middling skill (10). The game itself counts 1000 work as worth about 3.6 silver (StatWorker_MarketValue). Three
        /// medieval masons building a room's walls, door and floor of about 12,000 work: about 34 silver, and a mason working
        /// all day earns some 40.
        /// </summary>
        public static readonly float[] BuildRateByAge = { 2.2f, 2.8f, 3.6f, 4.8f };

        /// <summary>A builder's (or a doctor's, a master's, a tamer's) skill moves their price: this much a level from 10, within these bounds.</summary>
        public const float SkillRateStep = 0.05f, SkillRateLow = 0.8f, SkillRateHigh = 1.3f;

        /// <summary>Harvest hands paid by a share keep this share of what they reap, in their packs as they go (the camps' sheaf in ten).</summary>
        public const float HarvestShare = 0.1f;

        /// <summary>
        /// A travelling doctor's wage a day, and their fee for each operation on top, by their people's age. A medieval
        /// barber-surgeon for five days: 90 silver, and 25 an operation.
        /// </summary>
        public static readonly float[] DoctorDayWageByAge = { 12f, 18f, 28f, 42f };

        public static readonly float[] SurgeryFeeByAge = { 15f, 25f, 40f, 60f };

        /// <summary>Medicine the doctor brings is charged at its worth and this much more a dose; the colony's own costs only the dose.</summary>
        public const float OwnMedicineMarkup = 1.3f;

        /// <summary>
        /// A master's wage a day at skill 12, by their people's age; a higher master asks more (<see cref="SkillRateStep"/> a
        /// level). A medieval master of 16 for seven days: about 130 silver.
        /// </summary>
        public static readonly float[] MasterDayWageByAge = { 10f, 15f, 24f, 36f };

        /// <summary>
        /// A tamer's fee for each wild animal tamed (times half again its wildness and a half: a wilder beast is dearer) and for
        /// each of the colony's animals trained, by their people's age. A medieval tamer for a muffalo: about 40 silver.
        /// </summary>
        public static readonly float[] TameFeeByAge = { 25f, 35f, 50f, 70f };

        public static readonly float[] TrainFeeByAge = { 8f, 12f, 18f, 26f };

        /// <summary>
        /// Carriers: their cut of a sale; what a town pays for goods against their worth, and asks for what it sells (the
        /// game's own traders are about there); the weight one carrier takes (twice with their people's pack animals); the
        /// road's chance of losing part of the load each trip, and the part. 300 silver of goods sold in a town of steady
        /// fortune: 195 paid there, 29 their cut, 166 back.
        /// </summary>
        public const float HaulCut = 0.15f, TownBuys = 0.65f, TownSells = 1.4f, CarryEachKg = 60f, RoadLossChance = 0.06f, RoadLossPart = 0.35f;

        /// <summary>Carriers on the road cover this many tiles a day, and spend a day in the town.</summary>
        public const float HaulTilesPerDay = 12f;

        /// <summary>How many hands may be asked for: builders, harvest hands; carriers at most.</summary>
        public const int BuildersMost = 4, HarvestMost = 5, CarriersMost = 5;

        /// <summary>
        /// The skill of who comes (the right person is not always to be found): builders, harvest hands and tamers between
        /// <see cref="HandSkillLeast"/> and <see cref="HandSkillMost"/>, a doctor from <see cref="DoctorSkillLeast"/>, a master
        /// from <see cref="MasterSkillLeast"/>; a people whose ways fit sends one <see cref="CallingSkill"/> levels better.
        /// </summary>
        public const int HandSkillLeast = 6, HandSkillMost = 14, DoctorSkillLeast = 8, MasterSkillLeast = 12, CallingSkill = 2;

        /// <summary>
        /// A lesson at the master's side: so much experience an hour at full use, falling to nothing as the student comes
        /// within <see cref="LessonGapLeast"/> levels of the master (full at <see cref="LessonGapFull"/> levels below), so
        /// many hours a day; the game's own passion and daily limit apply on top. A student of 4 with a master of 16: about
        /// 350 a day, a level in two weeks; not a shortcut to mastery.
        /// </summary>
        public const float LessonXpPerHour = 140f, LessonHours = 2.5f;

        public const int LessonGapLeast = 2, LessonGapFull = 8, StudentsMost = 4;

        /// <summary>The tries a tamer gives one wild animal before giving up on it, and the most days a tamer stays.</summary>
        public const int TameTries = 5, TamerMostDays = 6;

        /// <summary>
        /// The right people are not always to be found: a request for work draws this share of a bounty's answers, by kind
        /// (a master who teaches is the hardest to find).
        /// </summary>
        public const float BuildFind = 0.85f, HarvestFind = 0.9f, HaulFind = 0.9f, DoctorFind = 0.7f, TeacherFind = 0.6f, TamerFind = 0.7f;

        /// <summary>The terms on offer in days: harvest hands; a doctor and a master.</summary>
        public static readonly int[] HarvestDays = { 5, 10, 15 }, VisitDays = { 3, 5, 7 };

        /// <summary>Builders with nothing they can do (nothing left, no materials) for this long go home, paid for the work done.</summary>
        public const float IdleDays = 2f;

        /// <summary>One of them may ask to stay after this many days of work (shorter than the guards' 30: most work takes less).</summary>
        public const float HandsJoinAfterDays = 10f;

        /// <summary>Contracts of each kind of work at once at a home.</summary>
        public const int MaxHandsContracts = 1;

        // ---------------- The world and goods (Services/Scouts.cs, Guides.cs, Messengers.cs, Orders.cs, Commissions.cs, HiredWorldMath) ----------------
        // The player, 3 December 2026: hired help for the world (scouts who find places, a guide for a journey, a messenger)
        // and for goods (an order a people brings, a piece their craftsman makes), on the same frame and rules: prices that
        // cost something real, the right person not always found, never the colony's to command.

        /// <summary>
        /// A scout's wage for each day out, and their fee when they come back with a place found, by their people's age (tribal,
        /// medieval, industrial, spacer). Two medieval scouts out seven days: 126 silver, and 40 for a find.
        /// </summary>
        public static readonly float[] ScoutDayWageByAge = { 6f, 9f, 14f, 20f };

        public static readonly float[] ScoutFindFeeByAge = { 25f, 40f, 60f, 90f };

        /// <summary>How many scouts may be asked for, and the days out on offer.</summary>
        public const int ScoutsMost = 3;

        public static readonly int[] ScoutDays = { 4, 7, 12 };

        /// <summary>The tiles a scout covers in a day out; they look within half of it (there and back): seven days, about ten tiles from the colony.</summary>
        public const float ScoutTilesPerDay = 3f;

        /// <summary>
        /// The chance scouts come back with a place, by what they look for (ruins, an enemy camp, a herd, a market, a quest's
        /// site), when there is one within their range: each scout beyond the first adds <see cref="ScoutMoreEach"/>, each day
        /// out beyond four <see cref="ScoutLongerEach"/>, a people whose ways fit <see cref="ScoutCallingMore"/>; never above
        /// <see cref="ScoutFindMost"/>.
        /// </summary>
        public static readonly float[] ScoutFindBySeek = { 0.55f, 0.65f, 0.75f, 0.8f, 0.85f };

        public const float ScoutMoreEach = 0.08f, ScoutLongerEach = 0.015f, ScoutCallingMore = 0.1f, ScoutFindMost = 0.95f;

        /// <summary>A place the scouts' finding put on the world map (ruins, a herd's grounds, an enemy camp) stays this many days unless visited (the game's own timeout).</summary>
        public const int ScoutSiteDays = 30;

        /// <summary>
        /// What is left in ruins the scouts find, by its worth in silver (the game's own stockpile of things, between these). About
        /// what the scouts cost on average, so that hiring them for ruins pays only with luck and the journey there (the player's
        /// rule for hired help: prices that cost something real); 250 to 900 had made ruins a steady profit.
        /// </summary>
        public const float ScoutRuinsLootLeast = 150f, ScoutRuinsLootMost = 500f;

        /// <summary>
        /// A guide's wage for each day away with the caravan, by their people's age. A medieval guide on a ten-day journey: 120
        /// silver. The caravan with them takes <see cref="GuideSpeed"/> of the time over each tile; an ambush or a demand on the
        /// road is led around <see cref="GuideAvoid"/> of the time, and one that comes all the same is seen coming, with
        /// <see cref="GuideWarnedPoints"/> of the attackers' strength; the caravan forages <see cref="GuideForage"/> times as much.
        /// </summary>
        public static readonly float[] GuideDayWageByAge = { 8f, 12f, 17f, 24f };

        public const float GuideSpeed = 0.85f, GuideAvoid = 0.5f, GuideWarnedPoints = 0.8f, GuideForage = 1.3f;

        /// <summary>
        /// A messenger's fee for a trip, their wage for each day on the road there, and so much for each letter beyond the
        /// first, by their people's age, rounded to tens. A medieval messenger to a town four days off with two letters: 60 silver.
        /// </summary>
        public static readonly float[] MessengerFeeByAge = { 12f, 20f, 32f, 48f };

        public static readonly float[] MessengerDayWageByAge = { 5f, 8f, 12f, 18f };

        public const float MessengerPerLetter = 5f;

        /// <summary>A hired messenger goes straight there and hard: this share of the days the same means take (no relays, and the colony's own range does not bind them).</summary>
        public const float MessengerHaste = 0.8f;

        /// <summary>The road's risks for a messenger: held up <see cref="MessengerDelayDays"/> now and then, and rarely lost with what they carry (more on a long road and in winter).</summary>
        public const float MessengerDelayChance = 0.1f, MessengerDelayDays = 2f, MessengerLossChance = 0.03f;

        /// <summary>Letters one messenger takes at once; how far they carry a request's word beyond the colony's own, and the days it takes.</summary>
        public const int MessengerLettersMost = 4;

        public const float MessengerWordTiles = 60f, MessengerWordDays = 3f;

        /// <summary>A warning brought: the people's goodwill (an ally's more), not again to the same people within <see cref="WarnGapDays"/>.</summary>
        public const int WarnGoodwill = 6, WarnAllyGoodwill = 9;

        public const float WarnGapDays = 30f;

        /// <summary>An enemy a warning may be about: a people at war with the warned with a town or a camp within so many tiles of the colony.</summary>
        public const float WarnNearTiles = 40f;

        /// <summary>
        /// An order for goods: the town's own price for what it sells (<see cref="TownSells"/> by its fortune), dearer by
        /// <see cref="OrderRare"/> for what is rare in the region (all its towns together hold less than <see cref="OrderRareStock"/>
        /// times what is asked, or one town alone has it), a twentieth less when half is paid up front (<see cref="OrderAhead"/>),
        /// and their carriers' fee for the road; a day to gather it. 200 steel from a steady town ten tiles off: 532 silver and
        /// 50 for the road (two medieval carriers).
        /// </summary>
        public const float OrderRare = 1.4f, OrderRareStock = 2f, OrderAhead = 0.95f, OrderGatherDays = 1f;

        /// <summary>The most one order may come to, in silver.</summary>
        public const int OrderMost = 4000;

        /// <summary>
        /// A commissioned piece: its worth in the material chosen at the quality hoped for (<see cref="QualityValue"/>, the
        /// game's own factors on worth), made to order at <see cref="CommissionMarkup"/> (what the colony itself asks when a
        /// neighbour commissions a piece from it, CallerMath.CommissionFactor), moved by the craftsman's skill. Half up front,
        /// half on delivery, and that half falls with the worth when the piece comes out worse than hoped. A steel longsword
        /// (about 255 silver at normal) hoped good, by a craftsman of skill 10: 450 silver.
        /// </summary>
        public const float CommissionMarkup = CallerMath.CommissionFactor;

        public static readonly float[] QualityValue = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2.5f, 5f };

        /// <summary>The craftsman who answers is between these skills, one whose people's ways fit <see cref="CallingSkill"/> better.</summary>
        public const int CraftSkillLeast = 6, CraftSkillMost = 16;

        /// <summary>The work a craftsman puts in a day, the days a piece takes at least and at most, and a day more for each step of care above normal hoped for.</summary>
        public const float CraftWorkPerDay = 20000f, CommissionDaysLeast = 2f, CommissionDaysMost = 15f, QualityCareDays = 1f;

        /// <summary>No piece worth more than this (in its material, at normal quality) is made to order.</summary>
        public const float PieceWorthMost = 6000f;

        /// <summary>
        /// The right people are not always to be found: a request for the world and goods draws this share of a bounty's
        /// answers, by kind (a craftsman for a piece the hardest to find, a messenger the easiest).
        /// </summary>
        public const float ScoutFind = 0.85f, GuideFind = 0.8f, MessengerFind = 0.95f, OrderFind = 0.85f, CommissionFind = 0.65f;

        /// <summary>Contracts of each kind of the world and goods at once at a home.</summary>
        public const int MaxWorldContracts = 1;

        // ================= The price =================

        /// <summary>Their people's pay for a piece of work: a fee each for the risk and a day's wage each for the road there and back.</summary>
        public static float Wages(int people, float tiles) => Math.Max(0, people) * (FeeEach + DayWage * 2f * ArriveHours(tiles) / 24f);

        /// <summary>A fair price: the work's danger and their wages, within reason, rounded to tens.</summary>
        public static int Price(float dangerPoints, int people, float tiles)
        {
            float danger = Clamp(float.IsNaN(dangerPoints) ? 0f : dangerPoints, 0f, 10000f) * DangerPerPoint;
            return Clamp(Round10(danger + Wages(people, tiles)), MinPrice, MaxPrice);
        }

        /// <summary>Half again as much: more answer, and sooner.</summary>
        public static int Generous(int price) => Round10(price * 1.5f);

        // ================= Who answers =================

        /// <summary>The chance a people answers, by why they would and their goodwill, before the road, the season and their fortunes.</summary>
        public static float BaseChance(TakerWhy why, int goodwill)
        {
            switch (why)
            {
                case TakerWhy.Ally: return AllyChance;
                case TakerWhy.Mercenaries: return MercenaryChance;
                case TakerWhy.Calling: return CallingChance;
                case TakerWhy.OldFoe: return OldFoeChance;
                case TakerWhy.Peace: return PeaceLeast + (PeaceMost - PeaceLeast) * Clamp(goodwill, 0, 100) / 100f;
                default: return 0f;
            }
        }

        /// <summary>How the distance to their nearest town weighs: full when near, falling off to <see cref="FarLeast"/> far away.</summary>
        public static float DistanceFactor(float tiles)
        {
            if (float.IsNaN(tiles) || tiles <= NearTiles) return 1f;
            if (tiles >= FarTiles) return FarLeast;
            return 1f - (1f - FarLeast) * (tiles - NearTiles) / (FarTiles - NearTiles);
        }

        /// <summary>Their nearest town's fortune (0 struggling to 4 flourishing; -1 unknown, as steady).</summary>
        public static float FortuneFactor(int fortune) => fortune < 0 || fortune >= FortuneFactors.Length ? 1f : FortuneFactors[fortune];

        /// <summary>Their strength by their towns in the world.</summary>
        public static float StrengthFactor(int towns) => towns <= 1 ? OneTownFactor : towns >= 4 ? ManyTownsFactor : 1f;

        /// <summary>No people is ever sure to answer.</summary>
        public const float MostChance = 0.95f;

        /// <summary>The chance they answer with an offer: why, goodwill, a generous price, the road, the season, their fortunes and strength; never sure.</summary>
        public static float AnswerChance(TakerWhy why, int goodwill, bool generous, float tiles, bool winter, int fortune, int towns)
        {
            float c = BaseChance(why, goodwill);
            if (c <= 0f) return 0f;
            if (generous) c += GenerousMore;
            c *= DistanceFactor(tiles) * (winter ? WinterFactor : 1f) * FortuneFactor(fortune) * StrengthFactor(towns);
            return Clamp(c, 0f, MostChance);
        }

        /// <summary>The chance in words for the window: "likely", "may", "unlikely" (keys CC_Svc_Likely_*).</summary>
        public static string Likely(float chance) => chance >= 0.5f ? "likely" : chance >= 0.25f ? "may" : "unlikely";

        public static float AskFactor(TakerWhy why)
        {
            switch (why)
            {
                case TakerWhy.Ally: return AllyAsks;
                case TakerWhy.Calling: return CallingAsks;
                case TakerWhy.OldFoe: return OldFoeAsks;
                case TakerWhy.Peace: return PeaceAsks;
                default: return 1f;
            }
        }

        /// <summary>
        /// Their asking price in silver: what the colony offered by why they take it, give or take a tenth, more for a longer
        /// road than the colony reckoned with (<paramref name="extraWages"/>), and now and then a dear one (<paramref name="dear"/>).
        /// </summary>
        public static int Asking(int offered, TakerWhy why, float roll, float extraWages, bool dear)
        {
            float r = float.IsNaN(roll) ? 0.5f : Clamp(roll, 0f, 1f);
            float v = Math.Max(0, offered) * AskFactor(why) * (0.9f + r * 0.2f) + Math.Max(0f, float.IsNaN(extraWages) ? 0f : extraWages);
            if (dear) v *= DearFactor;
            return Round10(v);
        }

        /// <summary>The roll for a dear answer.</summary>
        public static bool Dear(float roll) => !float.IsNaN(roll) && roll < DearChance;

        // ================= Time =================

        /// <summary>
        /// The hours after the word is out until a people's answer comes, by the tiles to their nearest town: soon by comms, a
        /// rider's road for a fire seen by their watchers.
        /// </summary>
        public static float AnswerHours(float tiles, bool comms)
        {
            float t = float.IsNaN(tiles) ? 6f : Math.Max(0f, tiles);
            return comms ? Clamp(1f + t * 0.25f, 1f, 6f) : Clamp(3f + t * 0.6f, 3f, 18f);
        }

        /// <summary>The hours until their band walks in once the colony took their offer: some hours, a day or two from far off.</summary>
        public static float ArriveHours(float tiles)
        {
            float t = float.IsNaN(tiles) ? 6f : Math.Max(0f, tiles);
            return Clamp(4f + t, 4f, 36f);
        }

        /// <summary>A request stays open for offers and the colony's choice this long after the word went out.</summary>
        public const float OpenDays = 3f;

        /// <summary>The word is out and it has been open long enough: it closes, taken or not.</summary>
        public static bool Closes(int wordOut, int now) => wordOut >= 0 && now - wordOut >= (int)(OpenDays * DayTicks);

        /// <summary>A word being sent that nobody finished (the caller called away, the fire never lit) is let go after this long.</summary>
        public const int StaleSendingTicks = 6 * HourTicks;

        /// <summary>Offers on one request at most, and records closed kept for the page.</summary>
        public const int MaxOffers = 6, MaxClosed = 8;

        /// <summary>Closed requests and contracts are let go after this long (the newest <see cref="MaxClosed"/> at most).</summary>
        public const float KeepClosedDays = 30f;

        // ================= Goods =================

        /// <summary>Goods worth so much silver, counted by their worth a unit: at least one, rounded up.</summary>
        public static int GoodsCount(int silver, float unitValue)
        {
            if (silver <= 0 || float.IsNaN(unitValue) || unitValue <= 0f) return 0;
            return Math.Max(1, (int)Math.Ceiling(silver / unitValue));
        }

        /// <summary>Goods a people would take for this much silver: no more than 300 of them (else it is no fair load), and the stores hold them.</summary>
        public static bool GoodsFit(int silver, float unitValue, int inStores)
        {
            int n = GoodsCount(silver, unitValue);
            return n > 0 && n <= 300 && inStores >= n;
        }

        /// <summary>Rounded to tens, never below ten.</summary>
        public static int Round10(float v) => float.IsNaN(v) ? 10 : Math.Max(10, (int)Math.Round(v / 10f) * 10);

        /// <summary>
        /// What is owed of a share of a whole: all of it, or the part for a share (0..1); silver rounded to tens, goods rounded
        /// up (a part of a stack is still one).
        /// </summary>
        public static int Part(int whole, float share, bool silver)
        {
            if (whole <= 0 || float.IsNaN(share) || share <= 0f) return 0;
            if (share >= 1f) return whole;
            return silver ? Round10(whole * share) : Math.Max(1, (int)Math.Ceiling(whole * share));
        }

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
