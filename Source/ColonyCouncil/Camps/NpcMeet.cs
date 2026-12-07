using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>Two groups that have stayed on the land together: when they last did something together, and what passed between them this stay.</summary>
    public class NpcMeetPair : IExposable
    {
        /// <summary>The two groups (NpcMind.GroupKey), the lower first.</summary>
        public int a, b;
        public int last = -99999, seen;
        /// <summary>A standoff came between them this stay; the colony talked one down; a theft was laid between them.</summary>
        public bool stood, truce, theft;
        /// <summary>An evening at one's fire, its goodwill not yet counted (the tick it began; -1 none).</summary>
        public int evening = -1;
        /// <summary>
        /// NPC mind 6: they hunted together this stay; the evening under way is a feast (the tick it began; -1 none), they
        /// feasted this stay, and the feast's words were said at the fire.
        /// </summary>
        public bool hunted, feasted, toasted;
        public int feast = -1;

        public bool Is(int x, int y) => a == Math.Min(x, y) && b == Math.Max(x, y);

        public void ExposeData()
        {
            Scribe_Values.Look(ref a, "a");
            Scribe_Values.Look(ref b, "b");
            Scribe_Values.Look(ref last, "last", -99999);
            Scribe_Values.Look(ref seen, "seen");
            Scribe_Values.Look(ref stood, "stood");
            Scribe_Values.Look(ref truce, "truce");
            Scribe_Values.Look(ref theft, "theft");
            Scribe_Values.Look(ref evening, "evening", -1);
            Scribe_Values.Look(ref hunted, "hunted");
            Scribe_Values.Look(ref feasted, "feasted");
            Scribe_Values.Look(ref toasted, "toasted");
            Scribe_Values.Look(ref feast, "feast", -1);
        }
    }

    /// <summary>News one group heard at another's fire, kept to tell a colonist it meets.</summary>
    public class NpcMeetNews : IExposable
    {
        /// <summary>The group that holds it (NpcMind.GroupKey), and when they heard it.</summary>
        public int group, heard;
        public string text, fact;
        /// <summary>The people it came from.</summary>
        public Faction from;

        public void ExposeData()
        {
            Scribe_Values.Look(ref group, "group");
            Scribe_Values.Look(ref heard, "heard");
            Scribe_Values.Look(ref text, "text");
            Scribe_Values.Look(ref fact, "fact");
            Scribe_References.Look(ref from, "from");
        }
    }

    /// <summary>
    /// Something between two groups that runs over hours: a theft (the call, the camp missing it, the accusation, the
    /// colony's judgement, the thing handed back) or a standoff between peoples at war (the lines, a colonist's talk, the
    /// break, a clash and what follows).
    /// </summary>
    public class NpcMeeting : IExposable
    {
        public int id;
        public MeetKind kind;
        /// <summary>The two groups: for a theft A the callers and B the camp; for a standoff the two sides.</summary>
        public int a, b;
        public Faction fa, fb;
        public Map map;
        public int started, next = -1;
        /// <summary>A theft's step (0 calling, 1 taken, 2 accusing, 3 asked, 4 judged), or a standoff's stage.</summary>
        public int step;
        public StandStage stage;
        /// <summary>A theft's caller (who), the camp's accuser (other), and the camp's own who had it after all (owner); a standoff's colonist sent to talk.</summary>
        public Pawn who, other, owner, calmer;
        public Thing thing;
        public ThingDef thingDef;
        public int count, tries;
        /// <summary>The caller really took it.</summary>
        public bool truly;
        public TheftJudgement judgement;
        /// <summary>A standoff's fighters on each side, the middle between them and each side's place.</summary>
        public List<Pawn> sideA = new List<Pawn>(), sideB = new List<Pawn>();
        public IntVec3 spot = IntVec3.Invalid, placeA = IntVec3.Invalid, placeB = IntVec3.Invalid;
        public int clashAt = -1;
        /// <summary>NPC mind 6: a hunt's colonists sent along; or a fair's colonists who went.</summary>
        public List<Pawn> colony = new List<Pawn>();
        /// <summary>A fair's groups (NpcMind.GroupKey), and the wares its stalls set out with whose they are, side by side.</summary>
        public List<int> keys = new List<int>();
        public List<Thing> wares = new List<Thing>();
        public List<Pawn> wareOwners = new List<Pawn>();
        /// <summary>A fair: the colony's people may go in their free time.</summary>
        public bool colonyGoes;

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref a, "a");
            Scribe_Values.Look(ref b, "b");
            Scribe_References.Look(ref fa, "fa");
            Scribe_References.Look(ref fb, "fb");
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref started, "started");
            Scribe_Values.Look(ref next, "next", -1);
            Scribe_Values.Look(ref step, "step");
            Scribe_Values.Look(ref stage, "stage");
            Scribe_References.Look(ref who, "who");
            Scribe_References.Look(ref other, "other");
            Scribe_References.Look(ref owner, "owner");
            Scribe_References.Look(ref calmer, "calmer");
            Scribe_References.Look(ref thing, "thing");
            Scribe_Defs.Look(ref thingDef, "thingDef");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref tries, "tries");
            Scribe_Values.Look(ref truly, "truly");
            Scribe_Values.Look(ref judgement, "judgement");
            Scribe_Collections.Look(ref sideA, "sideA", LookMode.Reference);
            Scribe_Collections.Look(ref sideB, "sideB", LookMode.Reference);
            Scribe_Values.Look(ref spot, "spot", IntVec3.Invalid);
            Scribe_Values.Look(ref placeA, "placeA", IntVec3.Invalid);
            Scribe_Values.Look(ref placeB, "placeB", IntVec3.Invalid);
            Scribe_Values.Look(ref clashAt, "clashAt", -1);
            Scribe_Collections.Look(ref colony, "colony", LookMode.Reference);
            Scribe_Collections.Look(ref keys, "keys", LookMode.Value);
            Scribe_Collections.Look(ref wares, "wares", LookMode.Reference);
            Scribe_Collections.Look(ref wareOwners, "wareOwners", LookMode.Reference);
            Scribe_Values.Look(ref colonyGoes, "colonyGoes");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                sideA ??= new List<Pawn>();
                sideB ??= new List<Pawn>();
                sideA.RemoveAll(p => p == null);
                sideB.RemoveAll(p => p == null);
                colony ??= new List<Pawn>();
                colony.RemoveAll(p => p == null);
                keys ??= new List<int>();
                wares ??= new List<Thing>();
                wareOwners ??= new List<Pawn>();
                // The wares and their owners are kept side by side: a pair with either lost is let go together.
                if (wares.Count != wareOwners.Count)
                {
                    wares.Clear();
                    wareOwners.Clear();
                }
            }
        }
    }

    /// <summary>What the groups on the colony's land did together lately, the news they hold, and what is under way between them (NpcMeet).</summary>
    public class NpcMeetBook : GameComponent
    {
        public List<NpcMeetPair> pairs = new List<NpcMeetPair>();
        public List<NpcMeetNews> news = new List<NpcMeetNews>();
        public List<NpcMeeting> meetings = new List<NpcMeeting>();
        public int nextId = 1;
        /// <summary>When the last fair was held on the colony's land (NpcMeetFair).</summary>
        public int lastFair = -999999;

        private static Game cachedGame;
        private static NpcMeetBook cached;

        public NpcMeetBook(Game game)
        {
        }

        public static NpcMeetBook Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<NpcMeetBook>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public NpcMeetPair Pair(int x, int y, bool make)
        {
            foreach (var p in pairs)
                if (p != null && p.Is(x, y))
                    return p;
            if (!make) return null;
            var n = new NpcMeetPair { a = Math.Min(x, y), b = Math.Max(x, y) };
            pairs.Add(n);
            while (pairs.Count > NpcMeetMath.MaxPairs) pairs.RemoveAt(0);
            return n;
        }

        public NpcMeeting Meeting(int id) => meetings.FirstOrDefault(m => m != null && m.id == id);

        public NpcMeeting Add(NpcMeeting m)
        {
            m.id = nextId++;
            meetings.Add(m);
            while (meetings.Count > NpcMeetMath.MaxMeetings) meetings.RemoveAt(0);
            return m;
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                pairs.RemoveAll(p => p == null);
                news.RemoveAll(n => n == null);
                meetings.RemoveAll(m => m == null);
            }
            Scribe_Collections.Look(ref pairs, "pairs", LookMode.Deep);
            Scribe_Collections.Look(ref news, "news", LookMode.Deep);
            Scribe_Collections.Look(ref meetings, "meetings", LookMode.Deep);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            Scribe_Values.Look(ref lastFair, "lastFair", -999999);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                pairs ??= new List<NpcMeetPair>();
                news ??= new List<NpcMeetNews>();
                meetings ??= new List<NpcMeeting>();
                pairs.RemoveAll(p => p == null);
                news.RemoveAll(n => n == null);
                meetings.RemoveAll(m => m == null || m.map == null);
            }
        }
    }

    /// <summary>
    /// Groups meeting each other on the colony's land (NPC mind 5, the player's go, 6 December 2026): the camps, the game's
    /// visitors and caravans, Rimfolk's visits, and travellers passing through. Once an hour (NpcMindBook's hour, no slot of
    /// its own), two groups who have settled in may do something together (NpcMeetMath.Weight; the good kinds by the "good
    /// events" setting, the bad ones by "bad events"): one or two call at the other's fire and talk, news passing both
    /// ways and on to a colonist they meet later; one buys from the other's trader, the goods and the silver changing
    /// hands; most of one group spend the evening at the other's fire, eating the camp's meals when it has some to share;
    /// words fly at a fire (a fist fight only at the game's own chance for an insult); one group's animals graze by the
    /// other's fire and they come over to complain; a camp misses something after a call and asks the colony to judge
    /// (NpcMeetTheft.cs). A catching sickness may pass in a call. The two peoples' goodwill toward each other moves with
    /// each. Peoples at war face each other instead (NpcMeetWar.cs). Everything is walked, said and seen on the map.
    /// </summary>
    public static partial class NpcMeet
    {
        public static bool On => NpcMind.On;

        public const string Pool = "Rimfolk_Pool_NpcMeet";

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static readonly Dictionary<int, int> mapNext = new Dictionary<int, int>();
        private static Game mapGame;

        // ---------------- The groups ----------------

        /// <summary>A group on the land this hour: a camp, the game's visitors or caravan, a Rimfolk visit, or travellers passing through.</summary>
        internal sealed class Side
        {
            public int key;
            public Camp camp;
            public Lord lord;
            public Faction faction;
            public Map map;
            public IdleGroup kind;
            public bool passing;
            public readonly List<Pawn> people = new List<Pawn>();
            public IntVec3 place = IntVec3.Invalid;
            public Thing fire;
            public int since = int.MaxValue;

            public bool HasFire => camp != null || fire != null;

            public Pawn Trader
            {
                get
                {
                    if (camp != null) return camp.trader != null && people.Contains(camp.trader) ? camp.trader : null;
                    return people.FirstOrDefault(p => p.trader?.traderKind != null);
                }
            }

            public bool Settled(int now) => !passing && now - since >= NpcMeetMath.SettleHours * GenDate.TicksPerHour;

            public List<Pawn> Animals =>
                lord?.ownedPawns.Where(a => a != null && a.Spawned && !a.Dead && !a.Downed && a.RaceProps.Animal && a.RaceProps.Eats(FoodTypeFlags.Plant)).ToList()
                ?? new List<Pawn>();
        }

        /// <summary>The groups on a home map this hour: each person staying on it as NpcMind counts them, at their stay and not leaving, and travellers walking across.</summary>
        internal static List<Side> Gather(Map map, int now)
        {
            var sides = new Dictionary<int, Side>();
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (p?.RaceProps == null || !p.RaceProps.Humanlike || p.Dead || p.Downed) continue;
                int key;
                Camp camp = null;
                IdleGroup g = IdleGroup.None;
                bool passing = false;
                var lord = p.GetLord();
                if (NpcMind.Person(p, out camp, out g))
                {
                    if (camp != null)
                    {
                        if (camp.phase != CampPhase.Living || camp.packingFor != null || lord == null || lord != camp.lord) continue;
                    }
                    else if (g != IdleGroup.GameVisit && g != IdleGroup.Caravan && g != IdleGroup.RimfolkVisit || !IdleHours.AtStay(p, lord, g)) continue;
                    if (Outsiders.Leaving(p)) continue;
                    key = NpcMind.GroupKey(p, camp);
                }
                else if (lord?.LordJob is LordJob_TravelAndExit && p.Faction != null && !p.Faction.IsPlayer && !p.HostileTo(Faction.OfPlayer) && !p.IsPrisoner && map.IsPlayerHome)
                {
                    passing = true;
                    key = lord.loadID;
                }
                else continue;
                if (!sides.TryGetValue(key, out var s))
                {
                    s = new Side { key = key, camp = camp, lord = camp?.lord ?? lord, faction = camp?.faction ?? p.Faction, map = map, kind = g, passing = passing };
                    sides[key] = s;
                }
                s.people.Add(p);
                if (!passing)
                {
                    int arrived = camp != null && camp.arrivedTick >= 0 ? camp.arrivedTick : NpcMind.StayOf(p)?.arrived ?? now;
                    s.since = Math.Min(s.since, arrived);
                }
            }
            foreach (var s in sides.Values) s.place = PlaceOf(s);
            return sides.Values.Where(s => s.faction != null && s.people.Count > 0 && (s.passing || s.place.IsValid)).ToList();
        }

        /// <summary>Where a group keeps itself: a camp's fire, a Rimfolk visit's fire or spot, the game's visitors' and caravan's spot.</summary>
        private static IntVec3 PlaceOf(Side s)
        {
            if (s.passing) return IntVec3.Invalid;
            if (s.camp != null) return s.camp.FireCell;
            var first = s.people[0];
            if (s.kind == IdleGroup.RimfolkVisit)
            {
                s.fire = VisitorCamp.FireOf(first);
                if (s.fire != null) return s.fire.Position;
            }
            var flag = s.lord?.CurLordToil?.FlagLoc ?? IntVec3.Invalid;
            if (flag.IsValid && flag.InBounds(s.map)) return flag;
            var duty = first.mindState?.duty;
            if (duty != null && duty.focus.IsValid) return duty.focus.Cell;
            return first.Position;
        }

        /// <summary>The group a person is with now, by key, among this hour's.</summary>
        internal static Side SideOf(List<Side> sides, int key) => sides?.FirstOrDefault(s => s.key == key);

        /// <summary>Free for something with another group: up and about, awake, not in a fit, not on their way out, not already at one of these.</summary>
        internal static bool Free(Pawn p) =>
            p != null && p.Spawned && !p.Dead && !p.Downed && p.Awake() && !p.InMentalState && !p.Drafted && p.jobs != null && !Busy(p) && !Outsiders.Leaving(p)
            && (p.health?.capacities?.CapableOf(PawnCapacityDefOf.Moving) ?? false);

        /// <summary>At something already: one of these, a hunt, carrying, eating, tending.</summary>
        internal static bool Busy(Pawn p)
        {
            var d = p?.CurJobDef;
            if (d == null) return false;
            return d.driverClass == typeof(JobDriver_NpcMeet) || d.driverClass == typeof(JobDriver_NpcTogether) || d.driverClass == typeof(JobDriver_NpcHunt) || d == JobDefOf.Hunt || d == JobDefOf.TakeInventory || d == JobDefOf.Ingest || d == JobDefOf.TendPatient
                   || d == JobDefOf.HaulToCell || d == JobDefOf.AttackMelee || d == JobDefOf.AttackStatic || d == JobDefOf.SocialFight;
        }

        internal static bool Grown(Pawn p) => p != null && !p.DevelopmentalStage.Juvenile();

        // ---------------- The hour ----------------

        /// <summary>
        /// The hour (NpcMindBook): on each home map, what is under way between groups is followed up (a standoff, a clash, a
        /// theft), news one group holds is told to a colonist one of them meets, and two groups who have settled in may begin
        /// something together, one new thing on a map every few hours at most and nothing new at night.
        /// </summary>
        internal static void Hour(int now)
        {
            var book = NpcMeetBook.Instance;
            if (!On)
            {
                WindDown(book);
                return;
            }
            if (book == null) return;
            if (mapGame != Current.Game)
            {
                mapGame = Current.Game;
                mapNext.Clear();
            }
            var live = new HashSet<int>();
            foreach (var map in Find.Maps)
            {
                if (map == null || !map.IsPlayerHome) continue;
                var sides = Gather(map, now);
                foreach (var s in sides) live.Add(s.key);
                foreach (var m in book.meetings.Where(x => x != null && x.map == map).ToList())
                {
                    try
                    {
                        if (m.kind == MeetKind.Standoff) NpcMeetWar.Watch(book, m, sides, now);
                        else if (m.kind == MeetKind.Theft) NpcMeetTheft.Watch(book, m, sides, now);
                        else if (m.kind == MeetKind.Hunt) NpcMeetHunt.Watch(book, m, now);
                        else if (m.kind == MeetKind.Fair) NpcMeetFair.Watch(book, m, sides, now);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("groups meeting: something under way", e);
                        book.meetings.Remove(m);
                    }
                }
                if (sides.Count == 0) continue;
                NpcMeetWar.FightsOfTheirOwn(book, map, sides, now);
                TellNews(book, sides, now);
                foreach (var pair in book.pairs)
                    if (sides.Any(s => s.key == pair.a) && sides.Any(s => s.key == pair.b))
                        pair.seen = now;
                EveningsDone(book, sides, now);
                if (sides.Count < 2) continue;
                if (mapNext.TryGetValue(map.uniqueID, out int next) && now < next) continue;
                if (NpcMeetMath.Night(GenLocalDate.HourOfDay(map)) || MapFacts.DangerOf(map) != StoryDanger.None || MapFacts.ThreatOn(map)) continue;
                // A fair day among several groups (NPC mind 6), now and then of a morning; while one is on, it is the day's doing.
                if (book.meetings.Any(m => m != null && m.map == map && m.kind == MeetKind.Fair)) continue;
                if (NpcMeetFair.Consider(book, map, sides, now) || Begin(book, map, sides, now)) mapNext[map.uniqueID] = now + NpcMeetMath.MapGapHours * GenDate.TicksPerHour;
            }
            // Pairs and news of groups gone are let go a day after they were last seen together.
            book.pairs.RemoveAll(p => p == null || (!live.Contains(p.a) || !live.Contains(p.b)) && now - Math.Max(p.seen, p.last) > GenDate.TicksPerDay);
            book.news.RemoveAll(n => n == null || !live.Contains(n.group) || !NpcMeetMath.NewsFresh(n.heard, now));
        }

        /// <summary>
        /// The NPC mind switched off with something under way: each is let go quietly (a standoff's lines and a clash's fighters
        /// back to their own, a fair's wares packed, a hunt's hunters home), so nothing is left waiting for an hour that no
        /// longer comes.
        /// </summary>
        private static void WindDown(NpcMeetBook book)
        {
            if (book == null || book.meetings.Count == 0) return;
            foreach (var m in book.meetings.ToList())
            {
                try
                {
                    if (m == null || m.map == null || !Find.Maps.Contains(m.map)) continue;
                    if (m.kind == MeetKind.Standoff) NpcMeetWar.WindDown(m);
                    else if (m.kind == MeetKind.Fair) NpcMeetFair.WindDown(m);
                    else if (m.kind == MeetKind.Hunt) NpcMeetHunt.WindDown(m);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("groups meeting: let go when switched off", e);
                }
            }
            book.meetings.Clear();
        }

        /// <summary>Two groups who have settled in, at most one new thing between them on this map this hour.</summary>
        private static bool Begin(NpcMeetBook book, Map map, List<Side> sides, int now)
        {
            int hour = GenLocalDate.HourOfDay(map);
            var list = sides.ToList();
            list.Shuffle();
            for (int i = 0; i < list.Count; i++)
            for (int j = 0; j < list.Count; j++)
            {
                if (i == j) continue;
                var guest = list[i];
                var host = list[j];
                // Travellers passing through only ever stop at a camp; nobody goes over to them.
                if (host.passing || guest.passing && host.camp == null) continue;
                if (!guest.passing && !guest.Settled(now) || !host.Settled(now)) continue;
                if (guest.faction == host.faction && guest.camp == null && host.camp == null) continue;
                var pair = book.Pair(guest.key, host.key, false);
                if (pair != null && now - pair.last < NpcMeetMath.PairGapHours * GenDate.TicksPerHour) continue;
                if (book.meetings.Any(m => m.map == map && (m.a == guest.key || m.b == guest.key || m.a == host.key || m.b == host.key) && m.kind == MeetKind.Standoff)) continue;
                bool atWar = guest.faction != host.faction && guest.faction.HostileTo(host.faction);
                if (atWar)
                {
                    // Peoples at war: a standoff between them now and then, once a stay (NpcMeetWar.cs); the pair is looked at once, from the lower key.
                    if (guest.key < host.key && !guest.passing && NpcMeetWar.Consider(book, map, guest, host, now)) return true;
                    continue;
                }
                var facts = Facts(book, guest, host, hour);
                float good = EventSigns.Good, bad = EventSigns.Bad;
                if (!Rand.Chance(NpcMeetMath.HourChance(NpcMeetMath.TotalWeight(facts, good, bad)))) continue;
                var kind = NpcMeetMath.Pick(facts, good, bad, Rand.Value);
                if (kind == MeetKind.None) continue;
                bool started;
                try
                {
                    started = Start(book, kind, guest, host, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("groups meeting: " + kind, e);
                    started = false;
                }
                if (!started) continue;
                book.Pair(guest.key, host.key, true).last = now;
                return true;
            }
            return false;
        }

        /// <summary>What the rules weigh for the visiting group and the one visited, now.</summary>
        private static MeetFacts Facts(NpcMeetBook book, Side guest, Side host, int hour)
        {
            var f = new MeetFacts
            {
                samePeople = guest.faction == host.faction,
                goodwill = guest.faction == host.faction ? 100 : guest.faction.GoodwillWith(host.faction),
                night = NpcMeetMath.Night(hour),
                evening = NpcMeetMath.Evening(hour) && !guest.passing,
                hostFire = host.HasFire,
                hostCamp = host.camp != null,
                hostGoods = host.camp != null && host.camp.Goods().Any(NpcMeetTheft.Stealable),
                trade = !guest.passing && host.Trader != null && Free(host.Trader) && Buyer(guest) != null,
                animals = !guest.passing && guest.Animals.Count > 0,
                theftDone = book.Pair(guest.key, host.key, false)?.theft ?? false,
                mood = -1f
            };
            // A hunt together: looked into only when the two peoples are not at odds (it's the costliest fact to find).
            f.hunt = (f.samePeople || f.goodwill >= 0) && NpcMeetHunt.Could(book, guest, host, hour);
            var moods = guest.people.Select(p => NpcMind.StayOf(p)?.mood ?? -1f).Where(m => m >= 0f).ToList();
            if (moods.Count > 0) f.mood = moods.Average();
            int n = guest.people.Count;
            if (n > 0)
            {
                f.abrasive = (float)guest.people.Count(p => NpcRhythms.TraitsOf(p).abrasive) / n;
                f.greedy = (float)guest.people.Count(p => NpcRhythms.TraitsOf(p).greedy) / n;
            }
            return f;
        }

        private static bool Start(NpcMeetBook book, MeetKind kind, Side guest, Side host, int now)
        {
            switch (kind)
            {
                case MeetKind.Call: return Call(book, guest, host, null, now);
                case MeetKind.Theft: return NpcMeetTheft.Begin(book, guest, host, now);
                case MeetKind.Trade: return Trade(guest, host);
                case MeetKind.Evening: return Evening(book, guest, host, now);
                case MeetKind.Quarrel: return Quarrel(guest, host);
                case MeetKind.Grazing: return Grazing(guest, host);
                case MeetKind.Hunt: return NpcMeetHunt.Begin(book, guest, host, now);
                default: return false;
            }
        }

        /// <summary>Dev mode: this kind between these two now, past the hour's chance and the gaps (NpcMeetDebug).</summary>
        internal static bool DebugStart(NpcMeetBook book, MeetKind kind, Side guest, Side host, int now)
        {
            if (kind == MeetKind.Standoff) return NpcMeetWar.Consider(book, guest.map, guest, host, now, true);
            if (!Start(book, kind, guest, host, now)) return false;
            book.Pair(guest.key, host.key, true).last = now;
            return true;
        }

        // ---------------- A call at another's fire ----------------

        /// <summary>One of the visited group about their place, free to talk.</summary>
        internal static Pawn HostOf(Side host)
        {
            var near = host.people.Where(p => Free(p) && Grown(p) && (!host.place.IsValid || p.Position.InHorDistOf(host.place, 16f))).ToList();
            if (near.Count == 0) return null;
            if (host.camp?.leader != null && near.Contains(host.camp.leader) && Rand.Chance(0.4f)) return host.camp.leader;
            return near.RandomElement();
        }

        /// <summary>A free cell to stand on near <paramref name="at"/>, that <paramref name="p"/> can walk to; Invalid with none.</summary>
        internal static IntVec3 CellNear(Map map, IntVec3 at, int min, int max, Pawn p)
        {
            if (map == null || !at.IsValid) return IntVec3.Invalid;
            for (int tries = 0; tries < 20; tries++)
            {
                var c = at + GenRadial.RadialPattern[Rand.Range(GenRadial.NumCellsInRadius(min), GenRadial.NumCellsInRadius(max))];
                if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map) || c.GetFirstPawn(map) != null || c.GetEdifice(map) != null) continue;
                if (map.pawnDestinationReservationManager.IsReserved(c)) continue;
                if (p != null && !p.CanReach(c, PathEndMode.OnCell, Danger.Some)) continue;
                return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>
        /// One or two of a group walk over to another's fire and talk a while with one of them (travellers on their way
        /// across stop at a camp's fire the same way). The theft's call names its caller: <paramref name="only"/>.
        /// </summary>
        internal static bool Call(NpcMeetBook book, Side guest, Side host, Pawn only, int now)
        {
            var hostPawn = HostOf(host);
            if (hostPawn == null) return false;
            var trader = guest.Trader;
            List<Pawn> callers;
            if (only != null) callers = new List<Pawn> { only };
            else
            {
                int n = Rand.Chance(0.4f) ? 2 : 1;
                callers = guest.people.Where(p => Free(p) && Grown(p) && p != trader).InRandomOrder().Take(n).ToList();
            }
            int sent = 0;
            foreach (var c in callers)
            {
                var cell = CellNear(host.map, hostPawn.Position, 2, 4, c);
                if (!cell.IsValid) continue;
                var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcCall, hostPawn, cell);
                job.count = NpcMeetMath.CallTicks;
                // together: they walk over to the other group's fire and talk there with one of them (JobDriver_NpcMeet).
                c.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                sent++;
            }
            if (sent > 0 && guest.passing)
                Tell.Message(NewsKind.World, Importance.Flavor, host.map, W("CC_NpcMeet_Passing", Words(guest).Named("GUEST"), Words(host).Named("HOST")).CapitalizeFirst(),
                    new LookTargets(callers.Where(c => c.Spawned)), MessageTypeDefOf.NeutralEvent);
            return sent > 0;
        }

        /// <summary>The caller came: the one they came to see turns to them (a cell beside them), and they greet each other.</summary>
        private static void CallArrived(Pawn caller, Pawn host, Job job)
        {
            if (host == null || !Free(host)) return;
            if (!host.Position.InHorDistOf(caller.Position, 14f)) return;
            var cell = host.Position.InHorDistOf(caller.Position, 3f) ? host.Position : CellNear(caller.Map, caller.Position, 1, 2, host);
            if (!cell.IsValid) return;
            var hj = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcHost, caller, cell);
            hj.count = Math.Max(300, job.count);
            // together: the host steps up to the caller standing at their fire (JobDriver_NpcMeet).
            host.jobs.StartJob(hj, JobCondition.InterruptForced, null, false, true);
            SayTo(caller, host, "call");
        }

        /// <summary>
        /// The call is over: news passes both ways (what each people knows of its own land), a catching sickness may pass
        /// from one to the other, and the two peoples think a little better of each other.
        /// </summary>
        private static void CallDone(Pawn caller, Pawn host)
        {
            var book = NpcMeetBook.Instance;
            if (book == null || host == null || caller?.Map == null) return;
            var map = caller.Map;
            var sides = Gather(map, Now);
            var gs = sides.FirstOrDefault(s => s.people.Contains(caller)) ?? PassingSide(caller);
            var hs = sides.FirstOrDefault(s => s.people.Contains(host));
            if (hs == null) return;
            // What the caller's people know is left with the host's group; what the host's know goes home with the caller.
            Leave(book, hs.key, caller);
            if (gs != null && !gs.passing) Leave(book, gs.key, host);
            Sickness(caller, host);
            Sickness(host, caller);
            if (caller.Faction != host.Faction) Relation(caller.Faction, host.Faction, NpcMeetMath.Relation(MeetKind.Call));
            var theft = book.meetings.FirstOrDefault(m => m.kind == MeetKind.Theft && m.step == 0 && m.who == caller);
            if (theft != null) NpcMeetTheft.AfterCall(book, theft, hs);
            // together: the caller and the one they talked with stood together at the fire until now (the call's job).
            Tell.Message(NewsKind.World, Importance.Flavor, map, W("CC_NpcMeet_Called", caller.Named("PAWN"), host.Named("OTHER"), Words(gs, caller).Named("GUEST"), Words(hs).Named("HOST")),
                new LookTargets(new[] { caller, host }), MessageTypeDefOf.NeutralEvent);
        }

        private static Side PassingSide(Pawn p)
        {
            var lord = p.GetLord();
            if (!(lord?.LordJob is LordJob_TravelAndExit)) return null;
            return new Side { key = lord.loadID, lord = lord, faction = p.Faction, map = p.Map, passing = true };
        }

        // ---------------- News ----------------

        /// <summary>One piece of what the teller's people know of their land (the game's facts, as a traveller's news), left with the group <paramref name="holder"/>.</summary>
        private static void Leave(NpcMeetBook book, int holder, Pawn teller)
        {
            var f = teller?.Faction;
            var map = teller?.Map;
            if (f == null || map == null) return;
            FactSet set;
            try
            {
                set = ColonyCouncil.Facts.For(FactScene.Event(map, f, WorldSituationWorker.NearestTown(f, map), teller));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: a people's news", e);
                return;
            }
            if (set == null || set.news.Count == 0) return;
            int i = Rand.Range(0, set.news.Count);
            string text = set.news[i];
            if (text.NullOrEmpty() || book.news.Any(n => n.group == holder && n.text == text)) return;
            book.news.Add(new NpcMeetNews { group = holder, heard = Now, text = text, fact = i < set.newsFacts.Count ? set.newsFacts[i] : null, from = f });
            while (book.news.Count > NpcMeetMath.MaxNews) book.news.RemoveAt(0);
        }

        /// <summary>
        /// News a group heard at another's fire is told to a colonist one of them is together with: their line, the news
        /// into the town's "Heard lately" and the history as the colony heard it (OutsiderTalk.Heard), and a message. One a
        /// group an hour.
        /// </summary>
        private static void TellNews(NpcMeetBook book, List<Side> sides, int now)
        {
            if (book.news.Count == 0) return;
            foreach (var s in sides)
            {
                var held = book.news.FirstOrDefault(n => n.group == s.key && n.from != s.faction);
                if (held == null) continue;
                var colonists = s.map.mapPawns.FreeColonistsSpawned;
                foreach (var p in s.people)
                {
                    if (!Free(p)) continue;
                    var c = colonists.FirstOrDefault(x => !x.Downed && x.Awake() && Together.Can(p, x));
                    if (c == null) continue;
                    SayTo(p, c, "news");
                    try
                    {
                        OutsiderTalk.Heard(p, c, held.text, held.fact != null ? new List<string> { held.fact } : null);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("groups meeting: news told on", e);
                    }
                    book.news.Remove(held);
                    // together: the teller and the colonist are side by side (Together.Can just above).
                    string text = W("CC_NpcMeet_News", p.Named("PAWN"), c.Named("OTHER"), Words(s).Named("GUEST"), (held.from?.Name ?? "?").Named("FROM")) + " " + held.text;
                    Tell.Message(NewsKind.World, Importance.Notable, s.map, text, new LookTargets(new[] { p, c }), MessageTypeDefOf.NeutralEvent);
                    break;
                }
            }
        }

        // ---------------- Sickness ----------------

        /// <summary>A catching sickness the sick one shows may pass to the one they talked with (NpcMeetMath.CatchChance), told as it shows.</summary>
        private static void Sickness(Pawn sick, Pawn other)
        {
            if (!Harm.On || sick?.health?.hediffSet == null || other?.health?.hediffSet == null || other.Faction == Faction.OfPlayer) return;
            var h = Catching.CatchingOf(sick, out bool serious);
            if (h == null || other.health.hediffSet.HasHediff(h.def) || !Rand.Chance(NpcMeetMath.CatchChance(serious))) return;
            try
            {
                other.health.AddHediff(h.def);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: a sickness passed", e);
                return;
            }
            // together: the two stood and talked at the fire (the call's job), which is how it passed.
            Tell.Message(NewsKind.World, Importance.Notable, other.Map, W("CC_NpcMeet_Caught", other.Named("PAWN"), sick.Named("OTHER"), h.def.label.Named("ILLNESS"),
                (other.Faction?.Name ?? "?").Named("FACTION"), (sick.Faction?.Name ?? "?").Named("FROM")), new LookTargets(other), MessageTypeDefOf.NegativeHealthEvent);
        }

        // ---------------- Trade ----------------

        /// <summary>One of the group with silver to buy with: their own, or their trader's purse.</summary>
        private static Pawn Buyer(Side guest)
        {
            var trader = guest.Trader;
            bool purse = trader != null && RimMarketStall.SilverIn(trader) >= NpcMeetMath.LeastSilver;
            return guest.people.Where(p => p != trader && Free(p) && Grown(p) && (purse || RimMarketStall.SilverIn(p) >= NpcMeetMath.LeastSilver)).InRandomOrder().FirstOrDefault();
        }

        /// <summary>One of the group walks over to the other's trader to buy something.</summary>
        private static bool Trade(Side guest, Side host)
        {
            var seller = host.Trader;
            var buyer = Buyer(guest);
            if (seller == null || buyer == null || !Free(seller)) return false;
            var cell = CellNear(host.map, seller.Position, 1, 2, buyer);
            if (!cell.IsValid) return false;
            var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcBuy, seller, cell);
            job.count = NpcMeetMath.BuyTicks;
            // together: the buyer walks over to the trader and they haggle face to face (JobDriver_NpcMeet).
            buyer.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            return true;
        }

        /// <summary>
        /// The bargain: something from the trader's own pack, as much as the buyer's silver (their own, else their trader's,
        /// counted out to them first) pays for at its worth, into the buyer's pack, and the silver to the trader. A camp's
        /// stall has that much less of it and that much more silver. Told in a message.
        /// </summary>
        private static void TradeDone(Pawn buyer, Pawn seller)
        {
            if (buyer?.inventory == null || seller?.inventory == null || buyer.Map == null) return;
            var map = buyer.Map;
            var buyerCamp = CampTracker.CampOf(buyer);
            var sellerCamp = CampTracker.CampOf(seller);
            int silver = RimMarketStall.SilverIn(buyer);
            if (silver < NpcMeetMath.LeastSilver)
            {
                var own = Gather(map, Now).FirstOrDefault(s => s.people.Contains(buyer))?.Trader;
                if (own?.inventory != null)
                {
                    PaySilver(own, buyer, Math.Min(NpcMeetMath.MostSpent, RimMarketStall.SilverIn(own)));
                    if (buyerCamp != null && buyerCamp.trader == own) buyerCamp.traderSilver = -1;
                    silver = RimMarketStall.SilverIn(buyer);
                }
            }
            if (silver < NpcMeetMath.LeastSilver) return;
            var goods = seller.inventory.innerContainer
                .Where(t => t != null && !(t is Pawn) && t.def != ThingDefOf.Silver && t.def.tradeability.TraderCanSell() && t.MarketValue > 0.5f
                            && NpcMeetMath.CountFor(t.MarketValue, t.stackCount, silver) > 0 && !(t is Apparel a && a.WornByCorpse)).ToList();
            if (goods.Count == 0)
            {
                SayTo(buyer, seller, "noDeal");
                return;
            }
            var thing = goods.RandomElementByWeight(t => Math.Max(1f, t.MarketValue * t.stackCount));
            int n = NpcMeetMath.CountFor(thing.MarketValue, thing.stackCount, silver);
            int price = NpcMeetMath.Price(thing.MarketValue, n);
            string label = GenLabel.ThingLabel(thing.def, thing.Stuff, n);
            int moved = seller.inventory.innerContainer.TryTransferToContainer(thing, buyer.inventory.innerContainer, n);
            if (moved <= 0) return;
            if (moved < n)
            {
                price = NpcMeetMath.Price(thing.MarketValue, moved);
                label = GenLabel.ThingLabel(thing.def, thing.Stuff, moved);
            }
            PaySilver(buyer, seller, price);
            if (sellerCamp != null && sellerCamp.trader == seller) sellerCamp.traderSilver = -1;
            if (buyer.Faction != seller.Faction) Relation(buyer.Faction, seller.Faction, NpcMeetMath.Relation(MeetKind.Trade));
            SayTo(seller, buyer, "sold");
            // together: buyer and trader stood face to face for the bargain (the buyer's job).
            Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_NpcMeet_Bought", buyer.Named("PAWN"), seller.Named("OTHER"), (buyer.Faction?.Name ?? "?").Named("FACTION"),
                (seller.Faction?.Name ?? "?").Named("FROM"), label.Named("THING"), price.Named("SILVER")), new LookTargets(new[] { buyer, seller }), MessageTypeDefOf.NeutralEvent);
        }

        /// <summary>Silver from one pack into another, up to <paramref name="amount"/>.</summary>
        private static void PaySilver(Pawn from, Pawn to, int amount)
        {
            var src = from.inventory.innerContainer;
            foreach (var s in src.Where(t => t.def == ThingDefOf.Silver).ToList())
            {
                if (amount <= 0) break;
                int n = Math.Min(amount, s.stackCount);
                amount -= src.TryTransferToContainer(s, to.inventory.innerContainer, n);
            }
        }

        // ---------------- An evening at another's fire ----------------

        /// <summary>A meal the camp can share: a cooked one of its goods lying at its fire.</summary>
        private static bool Meal(Thing t) =>
            t?.def?.ingestible != null && t.def.ingestible.HumanEdible && t.def.ingestible.preferability >= FoodPreferability.MealSimple && t.Spawned && !t.IsBurning();

        /// <summary>
        /// Most of one group go over to spend the evening at another's fire: those of the hosts about stand with them, and a
        /// camp with cooked meals among its goods shares one with each guest it can (the guest takes it there and eats).
        /// Between warm peoples at a camp's fire it may be a feast, once a stay (NPC mind 6, deepening the evening rather
        /// than a kind of its own): the camp's cook sets a meal going, the guests bring food of their own to lay by the fire,
        /// the hosts say a few words by their ways once the guests are there (a song, a toast, a speech), and the colony's
        /// people at their leisure may come over and join in.
        /// </summary>
        internal static bool Evening(NpcMeetBook book, Side guest, Side host, int now)
        {
            if (!host.HasFire || !host.place.IsValid) return false;
            var trader = guest.Trader;
            var guests = guest.people.Where(p => Free(p) && p != trader).InRandomOrder().Take(NpcMeetMath.EveningGuests).ToList();
            if (guests.Count == 0) return false;
            var hosts = host.people.Where(p => Free(p) && p.Position.InHorDistOf(host.place, 20f)).Take(3).ToList();
            if (hosts.Count == 0) return false;
            var pair = book.Pair(guest.key, host.key, true);
            bool same = guest.faction == host.faction;
            bool feast = !pair.feasted && Rand.Chance(NpcTogetherMath.FeastChance(same ? 100 : guest.faction.GoodwillWith(host.faction), same, host.camp != null, EventSigns.Good));
            var meals = host.camp != null ? host.camp.Goods().Where(Meal).ToList() : new List<Thing>();
            var guestMeals = feast && guest.camp != null ? guest.camp.Goods().Where(Meal).ToList() : new List<Thing>();
            int shared = 0, sent = 0, brought = 0;
            foreach (var g in guests)
            {
                var cell = CellNear(host.map, host.place, 2, 5, g);
                if (!cell.IsValid) continue;
                var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcEvening, hosts[sent % hosts.Count], cell);
                job.count = NpcMeetMath.EveningTicks;
                var meal = meals.FirstOrDefault(m => m.stackCount > 0 && g.CanReserveAndReach(m, PathEndMode.ClosestTouch, Danger.Some, 1, 1));
                // A feast's guest brings food: from their pack, else one of their camp's meals taken up on the way.
                Job take = null;
                if (feast && brought < 3)
                {
                    if (g.inventory?.innerContainer.Any(FeastFood) ?? false) bringing.Add(g.thingIDNumber);
                    else
                    {
                        var own = guestMeals.FirstOrDefault(m => m.stackCount > 0 && g.CanReserveAndReach(m, PathEndMode.ClosestTouch, Danger.Some, 1, 1));
                        if (own != null)
                        {
                            take = JobMaker.MakeJob(JobDefOf.TakeInventory, own);
                            take.count = 1;
                            if (own.stackCount <= 1) guestMeals.Remove(own);
                            bringing.Add(g.thingIDNumber);
                        }
                    }
                    if (bringing.Contains(g.thingIDNumber)) brought++;
                }
                // together: the guests walk over to the hosts' fire and stand with them there (JobDriver_NpcMeet).
                if (meal != null)
                {
                    var eat = JobMaker.MakeJob(JobDefOf.Ingest, meal);
                    eat.count = 1;
                    g.jobs.StartJob(eat, JobCondition.InterruptForced, null, false, true);
                    g.jobs.jobQueue.EnqueueFirst(job);
                    if (take != null) g.jobs.jobQueue.EnqueueFirst(take);
                    if (meal.stackCount <= 1) meals.Remove(meal);
                    shared++;
                }
                else if (take != null)
                {
                    g.jobs.StartJob(take, JobCondition.InterruptForced, null, false, true);
                    g.jobs.jobQueue.EnqueueFirst(job);
                }
                else g.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                sent++;
            }
            if (sent == 0) return false;
            for (int i = 0; i < hosts.Count; i++)
            {
                var h = hosts[i];
                var cell = CellNear(host.map, host.place, 1, 3, h);
                if (!cell.IsValid) continue;
                var hj = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcHost, guests[i % guests.Count], cell);
                hj.count = NpcMeetMath.EveningTicks + GenDate.TicksPerHour / 2;
                // together: the hosts wait at their own fire for the guests walking over (JobDriver_NpcMeet).
                h.jobs.StartJob(hj, JobCondition.InterruptForced, null, false, true);
            }
            pair.evening = now;
            Embers(host.map, host.place);
            if (feast)
            {
                pair.feast = now;
                pair.feasted = true;
                pair.toasted = false;
                var cook = Cook(host, hosts);
                var joined = JoinIn(host);
                // together: the guests are on their way to the hosts' fire with food of their own, where both eat together.
                string text = W(brought > 0 ? "CC_NpcMeet_Feast" : "CC_NpcMeet_FeastNoFood", Words(guest).Named("GUEST"), Words(host).Named("HOST")).CapitalizeFirst();
                if (cook != null) text += " " + W("CC_NpcMeet_FeastCook", cook.Named("PAWN"));
                if (joined.Count > 0) text += " " + W("CC_NpcMeet_FeastJoin", joined.Select(c => c.LabelShort).ToCommaList(true).Named("PAWNS"));
                var look = guests.Concat(hosts).Concat(joined).ToList();
                if (cook != null) look.Add(cook);
                Tell.Message(NewsKind.World, Importance.Notable, host.map, text, new LookTargets(look), MessageTypeDefOf.PositiveEvent);
                return true;
            }
            string key = shared > 0 ? "CC_NpcMeet_EveningMeal" : "CC_NpcMeet_Evening";
            // together: the guests are on their way to the hosts' fire, where they spend the evening together.
            Tell.Message(NewsKind.World, Importance.Notable, host.map, W(key, Words(guest).Named("GUEST"), Words(host).Named("HOST")).CapitalizeFirst(),
                new LookTargets(guests.Concat(hosts)), MessageTypeDefOf.PositiveEvent);
            return true;
        }

        // ---------------- A feast (NPC mind 6) ----------------

        /// <summary>A feast's guests bringing food, by their thing id (who lays it by the fire on arriving).</summary>
        private static readonly HashSet<int> bringing = new HashSet<int>();

        /// <summary>Food fit to bring to a feast: a meal, or food good to eat raw (berries, fruit), never a drug or a body.</summary>
        private static bool FeastFood(Thing t) =>
            t?.def?.ingestible != null && !(t is Corpse) && t.def.ingestible.HumanEdible && !t.def.IsDrug && t.def.ingestible.preferability >= FoodPreferability.RawTasty;

        /// <summary>The host camp's best cook, free and not among those greeting the guests, sets a meal going at the fire (the camp's own cooking, when its pot wants it).</summary>
        private static Pawn Cook(Side host, List<Pawn> hosts)
        {
            if (host.camp == null) return null;
            var cook = host.people.Where(p => Free(p) && Grown(p) && !hosts.Contains(p) && !p.WorkTagIsDisabled(WorkTags.Cooking))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0).FirstOrDefault();
            if (cook == null) return null;
            Job job;
            try
            {
                job = host.camp.CookJob(cook);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: a feast's cooking", e);
                return null;
            }
            if (job == null) return null;
            cook.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            return cook;
        }

        /// <summary>The colony's people at their leisure close by go over to join the feast, when the hosts' people are on good terms with the colony.</summary>
        private static List<Pawn> JoinIn(Side host)
        {
            var joined = new List<Pawn>();
            if (host.faction == null || host.faction.HostileTo(Faction.OfPlayer) || host.faction.HasGoodwill && host.faction.PlayerGoodwill < 0) return joined;
            foreach (var c in host.map.mapPawns.FreeColonistsSpawned.Where(NpcTogether.ColonistFree).Where(c => c.Position.InHorDistOf(host.place, 60f)).InRandomOrder())
            {
                if (joined.Count >= NpcTogetherMath.ColonistsJoin) break;
                var cell = CellNear(host.map, host.place, 2, 5, c);
                if (!cell.IsValid) continue;
                var job = JobMaker.MakeJob(NpcTogetherDefOf.Rimfolk_NpcJoinIn, host.place, cell);
                job.count = NpcMeetMath.EveningTicks / 2;
                job.playerForced = true;
                c.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                joined.Add(c);
            }
            return joined;
        }

        /// <summary>
        /// A guest arrives at a feast: the food they brought laid by the fire (the host camp's now, to cook or eat), and the
        /// first time, the hosts' words by their ways (a song with the game's notes, else cups raised with Quiet Wonders'
        /// glint, the game's own glow without it). False when it isn't a feast.
        /// </summary>
        private static bool FeastArrived(Pawn p, Pawn o)
        {
            var book = NpcMeetBook.Instance;
            if (book == null || p?.Map == null || o == null) return false;
            var sides = Gather(p.Map, Now);
            var gs = sides.FirstOrDefault(s => s.people.Contains(p));
            var hs = sides.FirstOrDefault(s => s.people.Contains(o));
            if (gs == null || hs == null || gs == hs) return false;
            var pair = book.Pair(gs.key, hs.key, false);
            if (pair == null || pair.feast < 0) return false;
            if (bringing.Remove(p.thingIDNumber))
            {
                var food = p.inventory?.innerContainer.FirstOrDefault(FeastFood);
                if (food != null)
                {
                    int n = food.def.ingestible.preferability >= FoodPreferability.MealSimple ? 1 : Math.Min(food.stackCount, 10);
                    if (p.inventory.innerContainer.TryDrop(food, p.Position, p.Map, ThingPlaceMode.Near, n, out var put) && put != null)
                    {
                        if (hs.camp != null) hs.camp.Own(put);
                        else put.SetForbidden(true, false);
                        SayTo(p, o, "feastBring");
                    }
                }
            }
            if (!pair.toasted)
            {
                pair.toasted = true;
                Toast(hs, gs);
            }
            else if (Rand.Chance(0.4f)) SayTo(p, o, "evening");
            return true;
        }

        /// <summary>The hosts' words at the feast by their ways: a song (the game's notes over the singer), a toast or a speech (cups raised all round the fire).</summary>
        private static void Toast(Side hs, Side gs)
        {
            var map = hs.map;
            var near = hs.people.Concat(gs.people).Where(x => x.Spawned && !x.Downed && x.Awake() && x.Position.InHorDistOf(hs.place, 10f)).ToList();
            var speaker = hs.camp?.leader != null && near.Contains(hs.camp.leader) ? hs.camp.leader : near.FirstOrDefault(x => hs.people.Contains(x) && Grown(x));
            if (speaker == null) return;
            string moment = NpcTogetherMath.FeastWay((int)Peoples.TechOf(hs.faction, TechLevel.Neolithic));
            Say(speaker, moment);
            try
            {
                if (moment == "feastSong")
                {
                    var notes = DefDatabase<FleckDef>.GetNamedSilentFail("Music");
                    if (notes != null)
                        foreach (var x in near.Take(4))
                            FleckMaker.ThrowMetaIcon(x.Position, map, notes);
                }
                else Glows.Raise(near, map, CellRect.CenteredOn(hs.place, 12));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: a feast's words", e);
            }
        }

        /// <summary>An evening that ran its course without trouble: the two peoples a little warmer to each other, once.</summary>
        private static void EveningsDone(NpcMeetBook book, List<Side> sides, int now)
        {
            foreach (var pair in book.pairs)
            {
                if (pair.evening < 0 || now - pair.evening < NpcMeetMath.EveningTicks) continue;
                pair.evening = -1;
                bool feast = pair.feast >= 0;
                pair.feast = -1;
                var x = SideOf(sides, pair.a);
                var y = SideOf(sides, pair.b);
                if (x == null || y == null) continue;
                // A feast goes into the colony's book.
                if (feast)
                    CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, W("CC_NpcMeet_FeastBook", Words(x).Named("A"), Words(y).Named("B")).CapitalizeFirst()));
                if (x.faction == y.faction) continue;
                Relation(x.faction, y.faction, feast ? NpcTogetherMath.FeastRelation : NpcMeetMath.Relation(MeetKind.Evening));
            }
        }

        /// <summary>A few embers rising from the fire at the evening's start: Quiet Wonders' own, else the game's sparks.</summary>
        private static void Embers(Map map, IntVec3 at)
        {
            try
            {
                if (map == null || !at.IsValid) return;
                var pos = at.ToVector3Shifted();
                bool shown = false;
                for (int i = 0; i < 3; i++)
                    shown |= QuietWondersFx.Show(map, QWPMath.Ember, pos + new Vector3(Rand.Range(-0.4f, 0.4f), 0f, Rand.Range(-0.2f, 0.4f)), null, Rand.Range(0.8f, 1.1f));
                if (!shown) FleckMaker.ThrowMicroSparks(pos, map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: embers at the fire", e);
            }
        }

        // ---------------- A quarrel ----------------

        /// <summary>One of the group, in a sour mood or sharp-tongued, goes over to the other's fire to have it out with one of them.</summary>
        private static bool Quarrel(Side guest, Side host)
        {
            var target = HostOf(host);
            if (target == null) return false;
            var p = guest.people.Where(x => Free(x) && Grown(x) && x != guest.Trader)
                .OrderByDescending(x => (NpcRhythms.TraitsOf(x).abrasive ? 2f : 0f) + (1f - Math.Max(0f, NpcMind.StayOf(x)?.mood ?? 0.5f)) + Rand.Value).FirstOrDefault();
            if (p == null) return false;
            var cell = CellNear(host.map, target.Position, 1, 2, p);
            if (!cell.IsValid) return false;
            var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcQuarrel, target, cell);
            job.count = NpcMeetMath.QuarrelTicks;
            // together: they walk over and have it out face to face (JobDriver_NpcMeet).
            p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            return true;
        }

        /// <summary>
        /// Words at the fire: the game's own insult, which comes to blows only at the game's own chance; the two peoples a
        /// little cooler to each other. Told when it comes to a fight.
        /// </summary>
        private static void QuarrelDone(Pawn p, Pawn o, MeetKind kind)
        {
            if (p?.interactions == null || o == null || !Together.Can(p, o)) return;
            if (p.Faction != o.Faction) Relation(p.Faction, o.Faction, NpcMeetMath.Relation(kind));
            if (!p.interactions.CanInteractNowWith(o, InteractionDefOf.Insult) || !p.interactions.TryInteractWith(o, InteractionDefOf.Insult)) return;
            if (p.MentalStateDef != MentalStateDefOf.SocialFighting && o.MentalStateDef != MentalStateDefOf.SocialFighting) return;
            // together: the two face each other at the fire (Together.Can above), where it came to blows.
            Tell.Message(NewsKind.World, Importance.Notable, p.Map, W("CC_NpcMeet_Fight", p.Named("A"), o.Named("B"), (p.Faction?.Name ?? "?").Named("FACTION"),
                (o.Faction?.Name ?? "?").Named("FROM")), new LookTargets(new[] { p, o }), MessageTypeDefOf.NegativeEvent);
        }

        // ---------------- Grazing ----------------

        /// <summary>
        /// One of the group's animals goes to graze by the other's fire (the game's own grazing, on a plant there), and one of
        /// the other group walks over to their place to complain about it.
        /// </summary>
        private static bool Grazing(Side guest, Side host)
        {
            var animal = guest.Animals.Where(a => a.jobs != null && !a.InMentalState && a.CurJobDef != JobDefOf.Ingest).InRandomOrder().FirstOrDefault();
            var complainer = HostOf(host);
            var herder = guest.people.Where(p => Free(p) && Grown(p)).OrderBy(p => guest.place.IsValid ? p.Position.DistanceToSquared(guest.place) : 0).FirstOrDefault();
            if (animal == null || complainer == null || herder == null) return false;
            var map = host.map;
            var home = map.areaManager?.Home;
            Plant plant = null;
            foreach (var c in GenRadial.RadialCellsAround(host.place, 9f, false).InRandomOrder())
            {
                if (!c.InBounds(map) || home != null && home[c]) continue;
                var pl = c.GetPlant(map);
                if (pl == null || !pl.IngestibleNow || !animal.RaceProps.CanEverEat(pl) || !animal.CanReserveAndReach(pl, PathEndMode.Touch, Danger.Some)) continue;
                plant = pl;
                break;
            }
            if (plant == null) return false;
            var cell = CellNear(map, herder.Position, 1, 2, complainer);
            if (!cell.IsValid) return false;
            var eat = JobMaker.MakeJob(JobDefOf.Ingest, plant);
            eat.count = 1;
            animal.jobs.StartJob(eat, JobCondition.InterruptForced, null, false, true);
            var job = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcComplain, herder, cell);
            job.count = NpcMeetMath.ComplainTicks;
            job.targetC = animal;
            // together: the complainer walks over to the animal's people and says it to their face (JobDriver_NpcMeet).
            complainer.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            return true;
        }

        private static void Complained(Pawn p, Pawn o, Job job)
        {
            SayTo(p, o, "complain");
            var animal = job.targetC.Thing as Pawn;
            string beast = animal != null ? animal.LabelShort : "?";
            // together: the complainer stands before the animal's people (the job's walk), saying it to their face.
            Tell.Message(NewsKind.World, Importance.Flavor, p.Map, W("CC_NpcMeet_Complain", p.Named("PAWN"), o.Named("OTHER"), (p.Faction?.Name ?? "?").Named("FACTION"),
                (o.Faction?.Name ?? "?").Named("FROM"), beast.Named("ANIMAL")), new LookTargets(animal != null && animal.Spawned ? new Thing[] { p, o, animal } : new Thing[] { p, o }),
                MessageTypeDefOf.NeutralEvent);
        }

        // ---------------- The job's steps ----------------

        /// <summary>Someone of a meeting has got where they were going (JobDriver_NpcMeet): what they do on arriving.</summary>
        internal static void Arrived(Pawn p, Job job)
        {
            try
            {
                var o = job.targetA.Thing as Pawn;
                var d = job.def;
                if (d == NpcMeetDefOf.Rimfolk_NpcCall) CallArrived(p, o, job);
                else if (d == NpcMeetDefOf.Rimfolk_NpcHost)
                {
                    if (Rand.Chance(0.5f)) SayTo(p, o, "welcome");
                }
                else if (d == NpcMeetDefOf.Rimfolk_NpcEvening)
                {
                    if (!FeastArrived(p, o) && Rand.Chance(0.5f)) SayTo(p, o, "evening");
                }
                else if (d == NpcMeetDefOf.Rimfolk_NpcBuy)
                {
                    SayTo(p, o, "buy");
                    if (o != null && Free(o) && Together.Can(p, o))
                    {
                        var hj = JobMaker.MakeJob(NpcMeetDefOf.Rimfolk_NpcHost, p, o.Position);
                        hj.count = job.count;
                        // together: the trader turns to the buyer beside them (Together.Can just above).
                        o.jobs.StartJob(hj, JobCondition.InterruptForced, null, false, true);
                    }
                }
                else if (d == NpcMeetDefOf.Rimfolk_NpcQuarrel) SayTo(p, o, "quarrel");
                else if (d == NpcMeetDefOf.Rimfolk_NpcComplain) Complained(p, o, job);
                else if (d == NpcMeetDefOf.Rimfolk_NpcAccuse) NpcMeetTheft.AccuserArrived(p, o);
                else if (d == NpcMeetDefOf.Rimfolk_NpcHandBack) NpcMeetTheft.HandedBack(p);
                else if (d == NpcMeetDefOf.Rimfolk_NpcThank) NpcMeetTheft.Thanked(p, o);
                else if (d == NpcMeetDefOf.Rimfolk_NpcStand) NpcMeetWar.Stood(p);
                else if (d == NpcMeetDefOf.Rimfolk_NpcCalm) NpcMeetWar.CalmerArrived(p);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: arriving", e);
            }
        }

        /// <summary>Someone of a meeting has stayed their time (JobDriver_NpcMeet): what follows from it.</summary>
        internal static void Done(Pawn p, Job job)
        {
            try
            {
                var o = job.targetA.Thing as Pawn;
                var d = job.def;
                if (d == NpcMeetDefOf.Rimfolk_NpcCall) CallDone(p, o);
                else if (d == NpcMeetDefOf.Rimfolk_NpcBuy) TradeDone(p, o);
                else if (d == NpcMeetDefOf.Rimfolk_NpcQuarrel) QuarrelDone(p, o, MeetKind.Quarrel);
                else if (d == NpcMeetDefOf.Rimfolk_NpcComplain) QuarrelDone(p, o, MeetKind.Grazing);
                else if (d == NpcMeetDefOf.Rimfolk_NpcCalm) NpcMeetWar.CalmDone(p);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("groups meeting: done", e);
            }
        }

        // ---------------- The two peoples, and the colony ----------------

        /// <summary>The two peoples' goodwill toward each other (the game's relations), never into war by a quarrel among their groups here.</summary>
        internal static void Relation(Faction a, Faction b, int change)
        {
            if (a == null || b == null || a == b || change == 0 || a.IsPlayer || b.IsPlayer) return;
            if (change < 0 && !a.HostileTo(b)) change = GoodwillReasonMath.NeverIntoWar(change, a.GoodwillWith(b));
            if (change == 0 || !a.CanChangeGoodwillFor(b, change)) return;
            // As the quarrels' storyline moves two peoples (QuarrelRules.Between), with the reason the Factions tab lists.
            a.TryAffectGoodwillWith(b, change, canSendMessage: false, canSendHostilityLetter: false, reason: change > 0 ? GoodwillWhy.PeoplesMet : GoodwillWhy.PeoplesClashed);
        }

        /// <summary>A people's goodwill with the colony, with the game's message and its reason; a loss never into war.</summary>
        internal static void Goodwill(Faction f, int change, HistoryEventDef why)
        {
            if (f == null || f.IsPlayer || change == 0 || !f.HasGoodwill || f.HostileTo(Faction.OfPlayer)) return;
            int c = GoodwillReasonMath.NeverIntoWar(change, f.PlayerGoodwill);
            if (c != 0) f.TryAffectGoodwillWith(Faction.OfPlayer, c, true, false, why);
        }

        // ---------------- Words ----------------

        internal static string W(string key, params NamedArgument[] args) => key.Translate(args).Resolve();

        /// <summary>How a group is named in a line: "the hunters' camp of the Ironhand", "the caravan from ...", "the visitors from ...", "travellers from ...".</summary>
        internal static string Words(Side s, Pawn fallback = null)
        {
            if (s == null) return W("CC_NpcMeet_Side_Visit", (fallback?.Faction?.Name ?? "?").Named("FACTION"));
            string f = s.faction?.Name ?? "?";
            if (s.camp != null) return W("CC_NpcMeet_Side_Camp", s.camp.Label.Named("NAME"), f.Named("FACTION"));
            if (s.passing) return W("CC_NpcMeet_Side_Passing", f.Named("FACTION"));
            if (s.kind == IdleGroup.Caravan) return W("CC_NpcMeet_Side_Caravan", f.Named("FACTION"));
            return W("CC_NpcMeet_Side_Visit", f.Named("FACTION"));
        }

        /// <summary>How a group is named by its key, while it is on the map (a camp by its id, any other by its lord).</summary>
        internal static string Words(Map map, int key, Faction f)
        {
            string name = f?.Name ?? "?";
            if (key < 0)
            {
                var camp = CampTracker.Instance?.All.FirstOrDefault(c => c != null && -1 - c.id == key);
                if (camp != null) return W("CC_NpcMeet_Side_Camp", camp.Label.Named("NAME"), name.Named("FACTION"));
            }
            var lord = map?.lordManager?.lords.FirstOrDefault(l => l.loadID == key);
            if (lord?.LordJob is LordJob_TradeWithColony) return W("CC_NpcMeet_Side_Caravan", name.Named("FACTION"));
            return W("CC_NpcMeet_Side_Visit", name.Named("FACTION"));
        }

        private static List<string> Tags(Pawn p, string moment)
        {
            var tags = new List<string> { moment };
            if (p.IsColonist) tags.Add("colonist");
            else if (p.Faction?.def != null) tags.Add(Peoples.TechOf(p.Faction) <= TechLevel.Medieval ? "theirLowtech" : "theirHightech");
            if (p.DevelopmentalStage.Juvenile()) tags.Add("young");
            return tags;
        }

        /// <summary>A line of theirs (Rimfolk_Pool_NpcMeet) over their head, to no one; true when it showed.</summary>
        internal static bool Say(Pawn p, string moment)
        {
            if (p == null || !p.Spawned || !Speech.On) return false;
            string line = Flavor.FromPool(Pool, p, null, null, Tags(p, moment).ToArray());
            return !line.NullOrEmpty() && Speech.Say(p, line.Formatted(p.Named("PAWN")).Resolve());
        }

        /// <summary>A line of theirs said to someone beside them ({OTHER}); true when it showed.</summary>
        internal static bool SayTo(Pawn p, Pawn other, string moment)
        {
            if (p == null || other == null || !p.Spawned || !Speech.On || !Together.Can(p, other)) return false;
            string line = Flavor.FromPool(Pool, p, null, null, Tags(p, moment).ToArray());
            // together: the two side by side (Together.Can just above; Speech.Say checks again).
            return !line.NullOrEmpty() && Speech.Say(p, line.Formatted(p.Named("PAWN"), other.Named("OTHER")).Resolve(), other);
        }
    }
}
