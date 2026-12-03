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

        public void ExposeData()
        {
            Scribe_References.Look(ref people, "people");
            Scribe_Values.Look(ref why, "why");
            Scribe_Values.Look(ref at, "at");
            Scribe_Values.Look(ref heard, "heard");
            Scribe_Values.Look(ref silver, "silver");
            Scribe_Values.Look(ref goods, "goods");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref spoils, "spoils");
            Scribe_Values.Look(ref tiles, "tiles");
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
        public int posted = -1, wordOut = -1, closed = -1;
        public List<ServiceOffer> offers = new List<ServiceOffer>();
        /// <summary>The contract made from it, or -1.</summary>
        public int contract = -1;
        /// <summary>Brought by someone at the gate unasked (no word went out), with their one offer.</summary>
        public bool unasked;

        public bool Live => stage == RequestStage.Sending || stage == RequestStage.Open;

        public IEnumerable<ServiceOffer> Heard => offers.Where(o => o != null && o.heard);

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (home != null && !Find.Maps.Contains(home)) home = null;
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
            Scribe_Values.Look(ref posted, "posted", -1);
            Scribe_Values.Look(ref wordOut, "wordOut", -1);
            Scribe_Values.Look(ref closed, "closed", -1);
            Scribe_Collections.Look(ref offers, "offers", LookMode.Deep);
            Scribe_Values.Look(ref contract, "contract", -1);
            Scribe_Values.Look(ref unasked, "unasked");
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
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                targets ??= new List<Thing>();
                targets.RemoveAll(t => t == null);
            }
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
            using (PassClock.Time(Pass.RareServices)) Services.Rare(this, now);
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
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref requests, "requests", LookMode.Deep);
            Scribe_Collections.Look(ref contracts, "contracts", LookMode.Deep);
            Scribe_Collections.Look(ref stays, "stays", LookMode.Deep);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            Scribe_Values.Look(ref lastOffer, "lastOffer", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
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
