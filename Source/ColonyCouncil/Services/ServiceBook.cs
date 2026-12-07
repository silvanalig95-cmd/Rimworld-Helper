using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A people's answer to one of the colony's requests (Services/): who, why they would do it, and what they ask, silver
    /// always, and goods from the colony's stores or the spoils instead where they would take those. Rolled when the word
    /// went out; it comes to the colony at <see cref="at"/> (until then the colony knows nothing of it).
    /// </summary>
    public class ServiceOffer : IExposable
    {
        public Faction people;
        public TakerWhy why;
        public int at;
        public bool heard;
        public int silver;
        /// <summary>Goods they would take instead (a defName, or PlayCarry's word), and how many; null for none.</summary>
        public string goods;
        public int count;
        public bool spoils;
        /// <summary>The tiles to their nearest town, for how soon their band comes.</summary>
        public float tiles;
        /// <summary>Guards or escorts: how many fighters they would send (fewer than asked when they can't spare more), 0 for a bounty.</summary>
        public int fighters;

        /// <summary>
        /// Work and skills (Services/Hands*.cs): the skill of who they send; their rate (builders: silver for each 1000 work;
        /// carriers: their cut of a sale; a tamer: what they ask against the usual fee), a fee on top (an operation, an animal
        /// trained), and whether harvest hands would take a share of the harvest instead.
        /// </summary>
        public int skill, fee;
        public float rate;
        public bool share;

        /// <summary>
        /// The world and goods (Services/WorldHire.cs): how many of the goods ordered they can bring, the town that sends them
        /// (its world object's id), and the days until the work is done (scouts back, the goods or the piece at the gate).
        /// </summary>
        public int supply, town = -1;
        public float days;

        public void ExposeData()
        {
            Scribe_Values.Look(ref supply, "supply");
            Scribe_Values.Look(ref town, "town", -1);
            Scribe_Values.Look(ref days, "days");
            Scribe_Values.Look(ref skill, "skill");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref rate, "rate");
            Scribe_Values.Look(ref share, "share");
            Scribe_References.Look(ref people, "people");
            Scribe_Values.Look(ref why, "why");
            Scribe_Values.Look(ref at, "at");
            Scribe_Values.Look(ref heard, "heard");
            Scribe_Values.Look(ref silver, "silver");
            Scribe_Values.Look(ref goods, "goods");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref spoils, "spoils");
            Scribe_Values.Look(ref tiles, "tiles");
            Scribe_Values.Look(ref fighters, "fighters");
        }
    }

    /// <summary>
    /// What the colony asks for (Services/): the kind of work, what it is on (a bounty's enemies), who it was posted to (one
    /// people, or anyone who will take it), what the colony offers, how the word went out, and the offers that came.
    /// </summary>
    public class ServiceRequest : IExposable
    {
        public int id;
        public HiredWork kind;
        public RequestStage stage;
        public Map home;
        /// <summary>Posted to this people only, or null for anyone who will take it.</summary>
        public Faction to;
        /// <summary>A bounty's enemies: pawns or a mech cluster's buildings; in words for when they are gone.</summary>
        public List<Thing> targets = new List<Thing>();
        public string about;
        public EnemyKind enemy;
        public Faction enemyPeople;
        /// <summary>The silver offered, held as promised while it is open; whether they may ask goods or the spoils instead.</summary>
        public int silver;
        public bool goodsOk;
        public bool generous;
        public WordWay way;
        public Pawn sender;
        /// <summary>
        /// The signal fire that sent its word, while it burns (Diplomacy/PactCalls.cs): shown on the fire with a button to the
        /// request, and put out when the request closes (Services.PutOut). Null for a call over comms.
        /// </summary>
        public Thing fire;
        public int posted = -1, wordOut = -1, closed = -1;
        public List<ServiceOffer> offers = new List<ServiceOffer>();
        /// <summary>The contract made from it, or -1.</summary>
        public int contract = -1;
        /// <summary>Brought by someone at the gate unasked (no word went out), with their one offer.</summary>
        public bool unasked;
        /// <summary>
        /// Guards or escorts (Services/Guards.cs, Escorts.cs): how many fighters, how long (days; 0 for open-ended, renewed while
        /// paid), how guards live and where their camp goes (Invalid: where they see fit), and when they are paid. For these
        /// <see cref="silver"/> is a payment: a day's wages by the day, a season's by the season.
        /// </summary>
        public int fighters, days;
        public GuardLiving living;
        public IntVec3 spot = IntVec3.Invalid;
        public ServicePayWhen payWhen;

        /// <summary>Work and skills: what is asked (the blueprints, the load and the town, the skill and the students, the animals); null for the defence kinds.</summary>
        public WorkOrder work;

        /// <summary>The colony's own people for hire (Services/Lend.cs): the work, the days, who is put forward; null for every other kind.</summary>
        public LendTerms lend;

        /// <summary>
        /// A hired messenger is carrying the word further this moment (Messengers.Further): only the peoples its own word did
        /// not reach may answer (Bounties.Reached). Never saved: it is set and cleared in one call.
        /// </summary>
        public bool furtherNow;

        public bool Live => stage == RequestStage.Sending || stage == RequestStage.Open;

        public IEnumerable<ServiceOffer> Heard => offers.Where(o => o != null && o.heard);

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (home != null && !Find.Maps.Contains(home)) home = null;
                if (fire != null && (fire.Destroyed || !fire.Spawned)) fire = null;
                // A building destroyed is gone from the map: no reference to it is kept (a dead pawn stays, for its body).
                targets?.RemoveAll(t => t == null || t.Discarded || t.Destroyed);
            }
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref stage, "stage");
            Scribe_References.Look(ref home, "home");
            Scribe_References.Look(ref to, "to");
            Scribe_Collections.Look(ref targets, "targets", LookMode.Reference);
            Scribe_Values.Look(ref about, "about");
            Scribe_Values.Look(ref enemy, "enemy");
            Scribe_References.Look(ref enemyPeople, "enemyPeople");
            Scribe_Values.Look(ref silver, "silver");
            Scribe_Values.Look(ref goodsOk, "goodsOk");
            Scribe_Values.Look(ref generous, "generous");
            Scribe_Values.Look(ref way, "way");
            Scribe_References.Look(ref sender, "sender");
            Scribe_References.Look(ref fire, "fire");
            Scribe_Values.Look(ref posted, "posted", -1);
            Scribe_Values.Look(ref wordOut, "wordOut", -1);
            Scribe_Values.Look(ref closed, "closed", -1);
            Scribe_Collections.Look(ref offers, "offers", LookMode.Deep);
            Scribe_Values.Look(ref contract, "contract", -1);
            Scribe_Values.Look(ref unasked, "unasked");
            Scribe_Values.Look(ref fighters, "fighters");
            Scribe_Values.Look(ref days, "days");
            Scribe_Values.Look(ref living, "living");
            Scribe_Values.Look(ref spot, "spot", IntVec3.Invalid);
            Scribe_Values.Look(ref payWhen, "payWhen");
            Scribe_Deep.Look(ref work, "work");
            Scribe_Deep.Look(ref lend, "lend");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                targets ??= new List<Thing>();
                targets.RemoveAll(t => t == null);
                offers ??= new List<ServiceOffer>();
                offers.RemoveAll(o => o == null || o.people == null);
            }
        }
    }

    /// <summary>
    /// An offer taken (Services/): its terms (the coin and how much, when it is paid), the work's own state (a bounty's
    /// enemies, their band's coming and its hunt), and how it ended. Where it stands is a dealing's stage (Dealings/):
    /// Agreed while their band is on the road, Running while it is at the work, then Kept, Broken or Ended.
    /// </summary>
    public class ServiceContract : IExposable
    {
        public int id, request = -1;
        public HiredWork kind;
        public DealStage stage = DealStage.Agreed;
        public Map home;
        public Faction people;
        public TakerWhy why;
        public ServicePay pay;
        public ServicePayWhen when;
        /// <summary>The price in its coin: silver, or so many of these goods; for the spoils, the silver it stood for (for the record).</summary>
        public int silver;
        public string goods;
        public int count;
        public int made = -1, due = -1, came = -1, closed = -1;
        public List<Thing> targets = new List<Thing>();
        public string about;
        public EnemyKind enemy;
        public Faction enemyPeople;
        public float tiles;
        /// <summary>How many came, how many fell, how it ended, and how much of the price was paid in its coin.</summary>
        public int fighters, fell, paid;
        public BountyEnd end;
        /// <summary>Since when they have found no way to the enemies (-1 while they have one), and whether the colony was told.</summary>
        public int noWaySince = -1;
        public bool toldNoWay;

        // ---------------- Guards and escorts (Services/Guards.cs, Escorts.cs) ----------------

        /// <summary>The band: on the map, or (escorts on the road) held in the world with the caravan.</summary>
        public List<Pawn> pawns = new List<Pawn>();
        /// <summary>Guards in the colony's beds: the beds the colony marked for them.</summary>
        public List<Thing> beds = new List<Thing>();
        /// <summary>Escorts: the colony's people of the caravan they go with.</summary>
        public List<Pawn> party = new List<Pawn>();
        public GuardLiving living;
        public IntVec3 spot = IntVec3.Invalid;
        /// <summary>The term in days (0: open-ended, renewed while paid), when it ends (-1: open), when the next payment falls due, and when wages by the day were last settled.</summary>
        public int days, termEnd = -1, nextPay = -1, settled = -1;
        /// <summary>When a payment the stores couldn't make was missed (-1: none), and when the last season's turn was weighed.</summary>
        public int missedAt = -1, seasonMark = -1;
        /// <summary>Their spirits, 0 to 100 (HiredMath).</summary>
        public float morale = ServiceMath.MoraleStart;
        /// <summary>Guards in their own camp: its id (CampTracker), else -1.</summary>
        public int campId = -1;
        public HireEnd hireEnd;
        /// <summary>Escorts: when they set out with the caravan (-1: still waiting at the gate), and how long they wait for one.</summary>
        public int away = -1, waitUntil = -1;
        public int renewals;
        /// <summary>The day being counted for their spirits, and what it held so far.</summary>
        public int dayKey = -1;
        public bool fedToday, hungryToday, roughToday;
        /// <summary>A fight on the land seen with them here; holding their post against a hopeless one; how many of the fallen were counted.</summary>
        public bool fightSeen, holding;
        public int fellSeen;
        /// <summary>How many of the band left it to join the colony (Guards.TakeIn): they came, and neither serve on nor fell.</summary>
        public int joined;
        /// <summary>One of them asked to stay (once a contract); one of them owes the colony's doctor their life.</summary>
        public bool stayAsked, debtOfLife;
        /// <summary>When the colony was last asked for its doctor (-1: never).</summary>
        public int doctorAsked = -1;

        /// <summary>Work and skills: what they were hired for, the terms taken and how far the work has gone; null for the defence kinds.</summary>
        public WorkOrder work;

        /// <summary>The colony's own people for hire (Services/Lend.cs): who went, how each stands and how their work turned out; null for every other kind.</summary>
        public LendTerms lend;

        public bool Live => stage == DealStage.Agreed || stage == DealStage.Running;

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (home != null && !Find.Maps.Contains(home)) home = null;
                // A building destroyed is gone from the map: no reference to it is kept (a dead pawn stays, for its body).
                targets?.RemoveAll(t => t == null || t.Discarded || t.Destroyed);
            }
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref request, "request", -1);
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref stage, "stage", DealStage.Agreed);
            Scribe_References.Look(ref home, "home");
            Scribe_References.Look(ref people, "people");
            Scribe_Values.Look(ref why, "why");
            Scribe_Values.Look(ref pay, "pay");
            Scribe_Values.Look(ref when, "when");
            Scribe_Values.Look(ref silver, "silver");
            Scribe_Values.Look(ref goods, "goods");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref made, "made", -1);
            Scribe_Values.Look(ref due, "due", -1);
            Scribe_Values.Look(ref came, "came", -1);
            Scribe_Values.Look(ref closed, "closed", -1);
            Scribe_Collections.Look(ref targets, "targets", LookMode.Reference);
            Scribe_Values.Look(ref about, "about");
            Scribe_Values.Look(ref enemy, "enemy");
            Scribe_References.Look(ref enemyPeople, "enemyPeople");
            Scribe_Values.Look(ref tiles, "tiles");
            Scribe_Values.Look(ref fighters, "fighters");
            Scribe_Values.Look(ref fell, "fell");
            Scribe_Values.Look(ref paid, "paid");
            Scribe_Values.Look(ref end, "end");
            Scribe_Values.Look(ref noWaySince, "noWaySince", -1);
            Scribe_Values.Look(ref toldNoWay, "toldNoWay");
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                pawns?.RemoveAll(p => p == null || p.Discarded);
                beds?.RemoveAll(t => t == null || t.Discarded || t.Destroyed);
                party?.RemoveAll(p => p == null || p.Discarded);
            }
            Scribe_Collections.Look(ref pawns, "pawns", LookMode.Reference);
            Scribe_Collections.Look(ref beds, "beds", LookMode.Reference);
            Scribe_Collections.Look(ref party, "party", LookMode.Reference);
            Scribe_Values.Look(ref living, "living");
            Scribe_Values.Look(ref spot, "spot", IntVec3.Invalid);
            Scribe_Values.Look(ref days, "days");
            Scribe_Values.Look(ref termEnd, "termEnd", -1);
            Scribe_Values.Look(ref nextPay, "nextPay", -1);
            Scribe_Values.Look(ref settled, "settled", -1);
            Scribe_Values.Look(ref missedAt, "missedAt", -1);
            Scribe_Values.Look(ref seasonMark, "seasonMark", -1);
            Scribe_Values.Look(ref morale, "morale", ServiceMath.MoraleStart);
            Scribe_Values.Look(ref campId, "campId", -1);
            Scribe_Values.Look(ref hireEnd, "hireEnd");
            Scribe_Values.Look(ref away, "away", -1);
            Scribe_Values.Look(ref waitUntil, "waitUntil", -1);
            Scribe_Values.Look(ref renewals, "renewals");
            Scribe_Values.Look(ref dayKey, "dayKey", -1);
            Scribe_Values.Look(ref fedToday, "fedToday");
            Scribe_Values.Look(ref hungryToday, "hungryToday");
            Scribe_Values.Look(ref roughToday, "roughToday");
            Scribe_Values.Look(ref fightSeen, "fightSeen");
            Scribe_Values.Look(ref holding, "holding");
            Scribe_Values.Look(ref fellSeen, "fellSeen");
            Scribe_Values.Look(ref joined, "joined");
            Scribe_Values.Look(ref stayAsked, "stayAsked");
            Scribe_Values.Look(ref debtOfLife, "debtOfLife");
            Scribe_Values.Look(ref doctorAsked, "doctorAsked", -1);
            Scribe_Deep.Look(ref work, "work");
            Scribe_Deep.Look(ref lend, "lend");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                targets ??= new List<Thing>();
                targets.RemoveAll(t => t == null);
                pawns ??= new List<Pawn>();
                pawns.RemoveAll(p => p == null);
                beds ??= new List<Thing>();
                beds.RemoveAll(t => t == null);
                party ??= new List<Pawn>();
                party.RemoveAll(p => p == null);
            }
        }
    }

    /// <summary>
    /// What hired work and skills are for (Services/Hands*.cs, Services/Haulers.cs; docs/hired-work.md), kept with the request
    /// and copied into the contract taken from it: which blueprints a crew builds, the load and the town for carriers, the
    /// skill and the students of a master, the doctor's medicine; then the terms taken (their people's age, their rate and
    /// fee, the skill of who came) and how far the work has gone (the work built, the crops reaped, those tended and the
    /// operations done, what each student learnt, the animals tamed and trained, the trip). A tamer's animals are the
    /// request's and contract's targets.
    /// </summary>
    public class WorkOrder : IExposable
    {
        // ---- A building crew
        public BuildScope scope;
        public Area area;
        public string areaName;

        // ---- Carriers
        public HaulErrand errand;
        /// <summary>The town (its world object's id) and its name and people, for when it is gone.</summary>
        public int town = -1;
        public string townName;
        public Faction townPeople;
        /// <summary>The goods (a defName) and how many; their worth at the town's price when asked (a sale, or a purchase's cost).</summary>
        public string load;
        public int loadCount, loadWorth;

        // ---- A master
        public SkillDef skill;
        /// <summary>The master's level: asked for, then the one who came.</summary>
        public int level;
        public List<Pawn> students = new List<Pawn>();
        /// <summary>What each student has learnt at the master's side (with <see cref="students"/>, one each).</summary>
        public List<float> learnt = new List<float>();

        // ---- A doctor, a tamer
        public bool ownMedicine = true;
        /// <summary>A tamer also trains the colony's animals named (the targets of the colony's own).</summary>
        public bool train;
        /// <summary>A tamer's tries at each wild animal (with the contract's targets, one each).</summary>
        public List<int> tries = new List<int>();

        // ---- The terms taken
        /// <summary>The answering people's age (0 tribal to 3 spacer), -1 until taken.</summary>
        public int age = -1;
        /// <summary>Builders: silver for each 1000 work; carriers: their cut of a sale; a tamer: their asking against the usual fee.</summary>
        public float rate;
        /// <summary>A doctor's fee an operation; a tamer's an animal trained; carriers' fee for a trip.</summary>
        public int fee;
        /// <summary>The skill of who came (construction, plants, medicine, the skill taught, animals).</summary>
        public int skillOf;

        // ---- How far it has gone
        /// <summary>Builders: the work they put in, and the set's work when asked (for the bar).</summary>
        public float workDone, workTotal;
        /// <summary>Pieces: built, crops reaped and their yield, their share kept, those tended, doses of theirs used, operations and those failed, lessons given, animals tamed and trained, tries failed.</summary>
        public int built, reaped, units, shareUnits, tended, doses, ops, opsFailed, lessons, tamed, trained, failed;
        public float shareCarry;
        /// <summary>Silver earned beside the day's wage (the work by its rate, operations, doses, animals), and how much of it was paid.</summary>
        public int earned, earnedPaid;
        /// <summary>When they last found something to do (builders go home when idle too long), -1 never.</summary>
        public int lastWorked = -1;
        /// <summary>The day a lesson was last given.</summary>
        public int lessonDay = -1;
        /// <summary>Carriers: the load handed over, when they set out with it and when they are due back, what the town paid, what the road took.</summary>
        public bool collected;
        public int away = -1, back = -1, sale, lost;

        // ---- The world and goods (Services/Scouts.cs, Guides.cs, Messengers.cs, Orders.cs, Commissions.cs)
        /// <summary>Scouts: what they look for, and for a market the kind of goods (a ThingCategoryDef's defName).</summary>
        public ScoutSeek seek;
        public string seekGoods;
        /// <summary>What scouts found: the world object's id and tile (-1 nothing), its name and a line about it, and whether it was put on the map for the finding.</summary>
        public int foundId = -1, foundTile = -1;
        public string foundName, foundNote;
        public bool foundMade;
        /// <summary>A guide: ambushes and demands led around, and those seen coming.</summary>
        public int avoided, warned;
        /// <summary>
        /// A messenger: what they carry; the letters (the outbox's ids), the request whose word they carry further (its id),
        /// the enemy they warn of (the people warned in <see cref="townPeople"/>); held up on the road, or lost on it.
        /// </summary>
        public MessageErrand message;
        public List<int> letters = new List<int>();
        public int requestOf = -1;
        public Faction enemy;
        public bool delayed, lostOnRoad;
        /// <summary>An order or a commission: half paid up front (an order a twentieth cheaper for it); the goods rare in the region.</summary>
        public bool halfAhead, rare;
        /// <summary>A commission: the kind of piece, the piece and its material (defNames), the quality hoped for and the quality it came out (QualityCategory as a number, -1 not yet).</summary>
        public PieceKind piece;
        public string thing, stuff;
        public int quality = 2, qualityGot = -1;

        public WorkOrder Copy()
        {
            var w = (WorkOrder)MemberwiseClone();
            w.students = students?.ToList() ?? new List<Pawn>();
            w.learnt = students?.Select(_ => 0f).ToList() ?? new List<float>();
            w.tries = new List<int>();
            w.letters = letters?.ToList() ?? new List<int>();
            return w;
        }

        /// <summary>Students no longer in the world let go, what the others learnt kept in step with them.</summary>
        private void DropGone()
        {
            students ??= new List<Pawn>();
            learnt ??= new List<float>();
            while (learnt.Count < students.Count) learnt.Add(0f);
            for (int i = students.Count - 1; i >= 0; i--)
                if (students[i] == null || students[i].Discarded)
                {
                    students.RemoveAt(i);
                    if (i < learnt.Count) learnt.RemoveAt(i);
                }
            if (learnt.Count > students.Count) learnt.RemoveRange(students.Count, learnt.Count - students.Count);
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) DropGone();
            Scribe_Values.Look(ref scope, "scope");
            Scribe_References.Look(ref area, "area");
            Scribe_Values.Look(ref areaName, "areaName");
            Scribe_Values.Look(ref errand, "errand");
            Scribe_Values.Look(ref town, "town", -1);
            Scribe_Values.Look(ref townName, "townName");
            Scribe_References.Look(ref townPeople, "townPeople");
            Scribe_Values.Look(ref load, "load");
            Scribe_Values.Look(ref loadCount, "loadCount");
            Scribe_Values.Look(ref loadWorth, "loadWorth");
            Scribe_Defs.Look(ref skill, "skill");
            Scribe_Values.Look(ref level, "level");
            Scribe_Collections.Look(ref students, "students", LookMode.Reference);
            Scribe_Collections.Look(ref learnt, "learnt", LookMode.Value);
            Scribe_Values.Look(ref ownMedicine, "ownMedicine", true);
            Scribe_Values.Look(ref train, "train");
            Scribe_Collections.Look(ref tries, "tries", LookMode.Value);
            Scribe_Values.Look(ref age, "age", -1);
            Scribe_Values.Look(ref rate, "rate");
            Scribe_Values.Look(ref fee, "fee");
            Scribe_Values.Look(ref skillOf, "skillOf");
            Scribe_Values.Look(ref workDone, "workDone");
            Scribe_Values.Look(ref workTotal, "workTotal");
            Scribe_Values.Look(ref built, "built");
            Scribe_Values.Look(ref reaped, "reaped");
            Scribe_Values.Look(ref units, "units");
            Scribe_Values.Look(ref shareUnits, "shareUnits");
            Scribe_Values.Look(ref tended, "tended");
            Scribe_Values.Look(ref doses, "doses");
            Scribe_Values.Look(ref ops, "ops");
            Scribe_Values.Look(ref opsFailed, "opsFailed");
            Scribe_Values.Look(ref lessons, "lessons");
            Scribe_Values.Look(ref tamed, "tamed");
            Scribe_Values.Look(ref trained, "trained");
            Scribe_Values.Look(ref failed, "failed");
            Scribe_Values.Look(ref shareCarry, "shareCarry");
            Scribe_Values.Look(ref earned, "earned");
            Scribe_Values.Look(ref earnedPaid, "earnedPaid");
            Scribe_Values.Look(ref lastWorked, "lastWorked", -1);
            Scribe_Values.Look(ref lessonDay, "lessonDay", -1);
            Scribe_Values.Look(ref collected, "collected");
            Scribe_Values.Look(ref away, "away", -1);
            Scribe_Values.Look(ref back, "back", -1);
            Scribe_Values.Look(ref sale, "sale");
            Scribe_Values.Look(ref lost, "lost");
            Scribe_Values.Look(ref seek, "seek");
            Scribe_Values.Look(ref seekGoods, "seekGoods");
            Scribe_Values.Look(ref foundId, "foundId", -1);
            Scribe_Values.Look(ref foundTile, "foundTile", -1);
            Scribe_Values.Look(ref foundName, "foundName");
            Scribe_Values.Look(ref foundNote, "foundNote");
            Scribe_Values.Look(ref foundMade, "foundMade");
            Scribe_Values.Look(ref avoided, "avoided");
            Scribe_Values.Look(ref warned, "warned");
            Scribe_Values.Look(ref message, "message");
            Scribe_Collections.Look(ref letters, "letters", LookMode.Value);
            Scribe_Values.Look(ref requestOf, "requestOf", -1);
            Scribe_References.Look(ref enemy, "enemy");
            Scribe_Values.Look(ref delayed, "delayed");
            Scribe_Values.Look(ref lostOnRoad, "lostOnRoad");
            Scribe_Values.Look(ref halfAhead, "halfAhead");
            Scribe_Values.Look(ref rare, "rare");
            Scribe_Values.Look(ref piece, "piece");
            Scribe_Values.Look(ref thing, "thing");
            Scribe_Values.Look(ref stuff, "stuff");
            Scribe_Values.Look(ref quality, "quality", 2);
            Scribe_Values.Look(ref qualityGot, "qualityGot", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                tries ??= new List<int>();
                letters ??= new List<int>();
                DropGone();
            }
        }
    }

    /// <summary>A blueprint the colony marked for its hired builders (the blueprint's button): where it stands, kept as its frame rises.</summary>
    public class BuildMark : IExposable
    {
        public Map map;
        public IntVec3 cell = IntVec3.Invalid;

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && map != null && !Find.Maps.Contains(map)) map = null;
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref cell, "cell", IntVec3.Invalid);
        }
    }

    /// <summary>
    /// A group of enemies on a home's land (Services/Bounties.cs): their people or kind, how long they have stayed (counted
    /// only while they stay), and the day's roll for someone to come with an offer for them.
    /// </summary>
    public class EnemyStay : IExposable
    {
        public Map map;
        public string key;
        public int stayed, lastSeen = -1, lastRoll = -1, lastOffer = -1;

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && map != null && !Find.Maps.Contains(map)) map = null;
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref key, "key");
            Scribe_Values.Look(ref stayed, "stayed");
            Scribe_Values.Look(ref lastSeen, "lastSeen", -1);
            Scribe_Values.Look(ref lastRoll, "lastRoll", -1);
            Scribe_Values.Look(ref lastOffer, "lastOffer", -1);
        }
    }

    /// <summary>
    /// The book of the colony's hired work (Services/; docs/bounties.md): its requests and their offers, the contracts made
    /// from them, and the enemies staying on its land. A game component of its own, so an older save starts it empty. Looked
    /// at every 250 ticks at <see cref="Sched.RareServices"/> (cheap with nothing open), the enemies' stay once an hour.
    /// </summary>
    public class ServiceBook : GameComponent
    {
        public List<ServiceRequest> requests = new List<ServiceRequest>();
        public List<ServiceContract> contracts = new List<ServiceContract>();
        public List<EnemyStay> stays = new List<EnemyStay>();
        public int nextId = 1;
        /// <summary>When someone last came with an offer unasked, at any home (-1: never).</summary>
        public int lastOffer = -1;
        /// <summary>When one of the colony's hired people last asked to stay with it (-1: never; HiredMath.MayAskToStay).</summary>
        public int lastStayAsk = -1;
        /// <summary>The colony's beds marked for hired guards (the bed's gizmo, Services/GuardBillets.cs): theirs first while a contract runs.</summary>
        public List<Building_Bed> guardBeds = new List<Building_Bed>();
        /// <summary>The blueprints the colony marked for its hired builders (the blueprint's button, Services/HandsWork.cs), by where they stand.</summary>
        public List<BuildMark> buildMarks = new List<BuildMark>();
        /// <summary>What each people says of each kind of the colony's own people's work (Services/LendNames.cs), faded daily.</summary>
        public List<WorkName> names = new List<WorkName>();
        /// <summary>When a people last asked the colony for some of its people's work (-1: never; Services/Lend.cs).</summary>
        public int lastLendAsk = -1;

        private static ServiceBook cached;
        private static Game cachedGame;

        public ServiceBook(Game game)
        {
        }

        public static ServiceBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<ServiceBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
        }

        public ServiceRequest Request(int id) => id < 0 ? null : requests.FirstOrDefault(r => r != null && r.id == id);

        public ServiceContract Contract(int id) => id < 0 ? null : contracts.FirstOrDefault(c => c != null && c.id == id);

        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (!Sched.Every(now, Sched.RareTicks, Sched.RareServices)) return;
            using (PassClock.Time(Pass.RareServices))
            {
                Services.Rare(this, now);
                // The colony's own people hired out: their contracts' hour, the asks of the day (Services/Lend.cs).
                Lend.Rare(this, now);
            }
            if (!Sched.Every(now, Sched.HourTicks, Sched.RareServices)) return;
            using (PassClock.Time(Pass.EnemyStays)) Bounties.Stays(this, now);
        }

        /// <summary>Closed requests and contracts let go after a while, the newest few kept for the page.</summary>
        public void Tidy(int now)
        {
            int keep = (int)(ServiceMath.KeepClosedDays * ServiceMath.DayTicks);
            requests.RemoveAll(r => r == null || !r.Live && r.closed >= 0 && now - r.closed > keep);
            contracts.RemoveAll(c => c == null || !c.Live && c.closed >= 0 && now - c.closed > keep);
            while (requests.Count(r => !r.Live) > ServiceMath.MaxClosed) requests.Remove(requests.Where(r => !r.Live).OrderBy(r => r.closed).First());
            while (contracts.Count(c => !c.Live) > ServiceMath.MaxClosed) contracts.Remove(contracts.Where(c => !c.Live).OrderBy(c => c.closed).First());
            stays.RemoveAll(s => s == null || s.map == null || !Find.Maps.Contains(s.map));
            // A builder's mark goes once its blueprint is built or taken away (nothing of the colony's to build there any more).
            buildMarks.RemoveAll(m => m == null || m.map == null || !Find.Maps.Contains(m.map) || HandsWork.BuildableAt(m.map, m.cell) == null);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref requests, "requests", LookMode.Deep);
            Scribe_Collections.Look(ref contracts, "contracts", LookMode.Deep);
            Scribe_Collections.Look(ref stays, "stays", LookMode.Deep);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            Scribe_Values.Look(ref lastOffer, "lastOffer", -1);
            Scribe_Values.Look(ref lastStayAsk, "lastStayAsk", -1);
            if (Scribe.mode == LoadSaveMode.Saving) guardBeds?.RemoveAll(x => x == null || x.Destroyed || x.Discarded);
            Scribe_Collections.Look(ref guardBeds, "guardBeds", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.Saving) buildMarks?.RemoveAll(m => m == null || m.map == null || !Find.Maps.Contains(m.map));
            Scribe_Collections.Look(ref buildMarks, "buildMarks", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.Saving) names?.RemoveAll(n => n == null || n.people == null);
            Scribe_Collections.Look(ref names, "names", LookMode.Deep);
            Scribe_Values.Look(ref lastLendAsk, "lastLendAsk", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                names ??= new List<WorkName>();
                names.RemoveAll(n => n == null || n.people == null);
                buildMarks ??= new List<BuildMark>();
                buildMarks.RemoveAll(m => m == null || m.map == null);
                guardBeds ??= new List<Building_Bed>();
                guardBeds.RemoveAll(x => x == null);
                requests ??= new List<ServiceRequest>();
                requests.RemoveAll(r => r == null);
                contracts ??= new List<ServiceContract>();
                contracts.RemoveAll(c => c == null);
                stays ??= new List<EnemyStay>();
                stays.RemoveAll(s => s == null || s.key == null);
            }
        }
    }
}
