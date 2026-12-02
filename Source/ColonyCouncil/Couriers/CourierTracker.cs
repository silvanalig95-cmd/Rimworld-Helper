using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using RimWorld.Planet;

namespace ColonyCouncil
{
    /// <summary>
    /// Courier trips waiting to come, and those on the map (see <see cref="Couriers"/>). Every 250 ticks each trip
    /// looks at the hour, at danger and at its people; the people's group (<see cref="LordJob_Courier"/>) and their jobs
    /// (<see cref="JobGiver_CourierWork"/>) do the rest. Nothing runs when no trip is waiting.
    /// </summary>
    public class CourierTracker : GameComponent
    {
        public List<CourierTrip> trips = new List<CourierTrip>();
        private int nextId = 1;

        private static CourierTracker cached;
        private static Game cachedGame;

        public static CourierTracker Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<CourierTracker>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public CourierTracker(Game game)
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
        }

        private static int Now => Find.TickManager.TicksGame;

        public CourierTrip Get(int id)
        {
            foreach (var t in trips)
                if (t.id == id)
                    return t;
            return null;
        }

        /// <summary>The courier waiting for (or coming to) an errand.</summary>
        public CourierTrip ForPlay(int playId)
        {
            if (playId < 0) return null;
            foreach (var t in trips)
                if (t.playId == playId && t.state != CourierState.Done)
                    return t;
            return null;
        }

        /// <summary>The trip someone is on: by their group, or, for an event's visitor carrying something in, by name.</summary>
        public CourierTrip TripOf(Pawn p)
        {
            if (p == null) return null;
            if (p.GetLord()?.LordJob is LordJob_Courier j) return Get(j.tripId);
            foreach (var t in trips)
                if (t.bearerTrip && t.state == CourierState.Working && t.people.Contains(p))
                    return t;
            return null;
        }

        public void Add(CourierTrip t)
        {
            t.id = nextId++;
            t.state = CourierState.Pending;
            trips.Add(t);
            // Too many at once: the waiting trip due soonest is settled the old way now, never one set for a later day while another
            // is due before it (the review of the open ends: the oldest waiting could be a loan's return ten days off, set down early).
            if (trips.Count(x => x.state != CourierState.Done) > CourierMath.MaxTrips)
            {
                var waiting = trips.Where(x => x.state == CourierState.Pending && x != t).ToList();
                int first = ReviewOpenEndsMath.SettleFirst(waiting.Select(x => x.due).ToList());
                if (first >= 0) SettleNow(waiting[first], CourierEnd.NoWay, true);
            }
        }

        // ---------------- The clock ----------------

        public override void GameComponentTick()
        {
            if (trips.Count == 0) return;
            int now = Now;
            if (!Sched.Every(now, Sched.RareTicks, Sched.RareCouriers)) return;
            using var clock = PassClock.Time(Pass.RareCouriers);
            foreach (var t in trips.ToList())
            {
                try
                {
                    Step(t, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("courier trip " + t.kind, e);
                    try
                    {
                        End(t, CourierEnd.Lost);
                    }
                    catch (Exception e2)
                    {
                        CouncilLog.ErrorOnce("courier trip end", e2);
                        t.settled = true;
                        t.state = CourierState.Done;
                    }
                }
            }
            // Kept a couple of hours after it ended at least, so a dealing waiting on it reads how it went (CourierMath.LetGo).
            trips.RemoveAll(t => t.state == CourierState.Done && CourierMath.LetGo(now, t.endTick, AllGone(t)));
        }

        private void Step(CourierTrip t, int now)
        {
            switch (t.state)
            {
                case CourierState.Pending:
                {
                    bool mapThere = t.MapThere;
                    int hour = mapThere ? GenLocalDate.HourOfDay(t.map) : 12;
                    // An errand's courier comes when the errand may start, whatever the hour.
                    if (t.kind == CourierKind.Await && !t.Mail) hour = CourierMath.DayFrom;
                    var verdict = CourierMath.Verdict(now, t.due, t.giveUp, hour, mapThere && Safe(t.map), Couriers.OnFor(t), mapThere);
                    switch (verdict)
                    {
                        case CourierWait.Drop:
                            End(t, CourierEnd.MapGone);
                            return;
                        case CourierWait.Settle:
                            SettleNow(t, Couriers.OnFor(t) ? CourierEnd.NoWay : CourierEnd.SettingOff, !Couriers.OnFor(t));
                            return;
                        case CourierWait.Go:
                            if (!SetOut(t)) SettleNow(t, CourierEnd.NoWay, false);
                            return;
                    }
                    return;
                }
                case CourierState.Coming:
                case CourierState.Working:
                    if (t.bearerTrip) StepBearer(t, now);
                    else StepHere(t, now);
                    return;
                case CourierState.Leaving:
                case CourierState.Done:
                    // Settled from inside their group's own bookkeeping (one walked off early): the rest go too.
                    if (t.state == CourierState.Leaving && t.lord != null && t.MapThere && t.map.lordManager.lords.Contains(t.lord)
                        && (t.lord.CurLordToil is LordToil_CourierWork || t.lord.CurLordToil is LordToil_Travel))
                        t.lord.ReceiveMemo(LordJob_Courier.MemoLeave);
                    ClearGone(t);
                    // A group whose lord is gone (they all left, or it was lost) is no longer theirs to keep.
                    if (t.lord != null && (!t.MapThere || !t.map.lordManager.lords.Contains(t.lord))) t.lord = null;
                    // Gone, or kept on the map long after leaving (one of them held prisoner): done either way.
                    if (t.state == CourierState.Leaving && (AllGone(t) || (t.endTick >= 0 && now - t.endTick > CourierMath.MaxKeepTicks)))
                    {
                        t.state = CourierState.Done;
                        if (t.endTick < 0) t.endTick = now;
                    }
                    return;
            }
        }

        /// <summary>
        /// No danger on the map and nothing poisonous in the air. The cold or the heat never keeps Rimfolk's own people away
        /// (the player, 15 November 2026: "people should just be dressed for the weather as much as possible, counts for all
        /// events"): they come in their warmest or coolest (Visitors/WeatherDress.cs) and go when the weather really gets to
        /// them (<see cref="Visitors.WeatherHurts"/>). It was -25 to 45 degrees until then, which kept the great caravan's
        /// rider from the gate at -36 and left the colony's answer to nobody.
        /// </summary>
        public static bool Safe(Map map)
        {
            if (map == null || MapFacts.InVacuum(map) || PlayOuts.WhyNotNow(map, false) != null) return false;
            return !map.gameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout);
        }

        private void StepHere(CourierTrip t, int now)
        {
            if (!t.MapThere)
            {
                End(t, CourierEnd.MapGone);
                return;
            }
            ClearGone(t);
            if (t.harmed)
            {
                End(t, CourierEnd.Harmed);
                return;
            }
            if (t.faction == null || t.faction.HostileTo(Faction.OfPlayer))
            {
                End(t, CourierEnd.Hostile);
                return;
            }
            if (!Couriers.OnFor(t))
            {
                End(t, CourierEnd.SettingOff);
                return;
            }
            var here = t.Here;
            if (here.Count == 0 || t.lord == null || !t.map.lordManager.lords.Contains(t.lord))
            {
                End(t, CourierEnd.Lost);
                return;
            }
            if (t.lord.CurLordToil is LordToil_ExitMapAndDefendSelf)
            {
                // The group turned to fight its way out (hurt, or their people turned on the colony).
                End(t, t.faction.HostileTo(Faction.OfPlayer) ? CourierEnd.Hostile : CourierEnd.Harmed);
                return;
            }
            if (MapFacts.DangerOf(t.map) != StoryDanger.None)
            {
                End(t, CourierEnd.Danger);
                return;
            }
            // The cold or the heat getting to one of them, at the game's own line: they go, what they carry set down first.
            if (here.Any(Visitors.WeatherHurts))
            {
                End(t, CourierEnd.Weather);
                return;
            }
            if (t.state == CourierState.Coming)
            {
                if (t.lord.CurLordToil is LordToil_CourierWork)
                {
                    t.state = CourierState.Working;
                    t.arrived = now;
                    var first = t.Bearers.FirstOrDefault();
                    if (first != null) CourierWords.Say(first, t, t.kind == CourierKind.Await ? "await" : "arrive");
                    // The word of a hard year at a people comes with them to those at the colony with a tie there (World/KinNews.cs).
                    KinNews.CourierCame(t);
                }
                else
                {
                    // No way in to the spot at all, and they stand as near to it as they can get: their business starts
                    // there now, rather than after the walk's five hours.
                    if (t.lord.CurLordToil is LordToil_CarrierTravel && ShutOut(t)) t.lord.ReceiveMemo("TravelArrived");
                    // A day's walk at most from when they set out (a trip that waited for better weather set out late).
                    if (t.setOut < 0) t.setOut = now;
                    if (now - t.setOut > CourierMath.TicksPerDay) End(t, CourierEnd.TimedOut);
                }
                return;
            }
            // The one they came for is gone (dead, freed, taken in): they don't pay, and go.
            if (t.FetchPending && !FetchOk(t))
            {
                t.fetchFailed = true;
                Forfeit(t);
                CourierWords.FetchGone(t);
                Leave(t, CourierEnd.Done);
                return;
            }
            // A neighbour's messenger waiting for a letter: someone carries it out to them (World/NeighbourLetters.cs).
            if (t.Mail && t.kind == CourierKind.Await && !t.received) NeighbourLetters.AtGate(t, now);
            // At the gate: is the business done?
            if (BusinessDone(t))
            {
                if (t.doneTick < 0)
                {
                    t.doneTick = now;
                    // A neighbour's answer: a word as they hand it over.
                    if (t.Mail && t.kind == CourierKind.Deliver) NeighbourLetters.Delivered(t);
                    // A letter that waited for them comes now; else a word on what they did.
                    if (!CourierWords.SendLetter(t, null)) CourierWords.Done(t);
                }
                // Staying the night (PlayOut/PlayStrangers.cs): they go at first light.
                if (now - t.doneTick >= CourierMath.LingerTicks && now >= t.stayUntil) Leave(t, CourierEnd.Done);
                return;
            }
            int limit = t.kind == CourierKind.Await && !t.received ? CourierMath.AwaitTicks : CourierMath.WorkTicks;
            if (CourierMath.WorkOver(now, t.arrived, limit)) End(t, CourierEnd.TimedOut);
        }

        /// <summary>None of the trip's people can get to the spot by any way at all, and none is still walking (CarrierMath.ShutOut).</summary>
        private static bool ShutOut(CourierTrip t)
        {
            if (!t.spot.IsValid) return false;
            var people = t.Bearers;
            int reach = 0, walking = 0;
            foreach (var p in people)
            {
                if (p.pather != null && p.pather.Moving) walking++;
                else if (p.CanReach(t.spot, PathEndMode.ClosestTouch, Danger.Deadly)) reach++;
                if (walking > 0 || reach > 0) break;
            }
            return CarrierMath.ShutOut(people.Count, reach, walking);
        }

        private static bool BusinessDone(CourierTrip t)
        {
            if (t.FetchPending) return false;
            if (t.Brings && t.StillCarrying) return false;
            if (t.kind == CourierKind.Await) return t.received;
            if (t.Takes)
            {
                // Taken all, or the colony has none of it left at all.
                int stock = CourierStock.Have(t);
                if (CourierStock.Particular(t) && stock == 0) return true;
                return CourierMath.CollectDone(t.amount, t.taken, stock);
            }
            return true;
        }

        /// <summary>
        /// An event's own visitor carrying something in: once they're at the colony, they set it down (at the trip's spot
        /// if it has one, else where they stand). Gone, or a day on: what's left is settled the old way.
        /// </summary>
        private void StepBearer(CourierTrip t, int now)
        {
            if (!t.MapThere)
            {
                End(t, CourierEnd.MapGone);
                return;
            }
            var x = t.people.FirstOrDefault();
            if (t.goods.Count == 0)
            {
                t.settled = true;
                t.state = CourierState.Done;
                t.endTick = now;
                t.people.Clear();
                return;
            }
            if (!Couriers.On)
            {
                End(t, CourierEnd.SettingOff);
                return;
            }
            if (!Couriers.InPerson(x, t.map))
            {
                End(t, CourierEnd.Lost);
                return;
            }
            if (now - t.created > CourierMath.TicksPerDay)
            {
                End(t, CourierEnd.TimedOut);
                return;
            }
            if (now < t.nextTry || x.CurJobDef == CourierDefOf.Council_CourierDrop || !x.Awake() || MapFacts.DangerOf(t.map) != StoryDanger.None) return;
            if (!Couriers.AtColony(x) && !(t.spot.IsValid && x.Position.InHorDistOf(t.spot, 25f))) return;
            t.nextTry = now + CourierMath.TicksPerHour;
            var at = t.spot.IsValid && t.spot.InBounds(t.map) && x.CanReach(t.spot, PathEndMode.OnCell, Danger.Deadly) ? t.spot : x.Position;
            var job = JobMaker.MakeJob(CourierDefOf.Council_CourierDrop, at);
            job.locomotionUrgency = Pace.Errand;
            x.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
        }

        // ---------------- Setting out ----------------

        /// <summary>
        /// The people (and the pack animal) are made, given what they bring, and walk in from the edge: straight to the
        /// colony's mailbag, else its gate, else where traders leave goods (CarrierSpots), by the way in nearest to it. Each
        /// of them is made new, of a kind drawn from their people's range, on a beast drawn from theirs (CarrierKinds).
        /// </summary>
        private bool SetOut(CourierTrip t)
        {
            var map = t.map;
            // Someone sold or given back goes only to the people who paid: nobody else comes for them.
            var f = t.fetch != null ? (Couriers.Usable(t.preferred) ? t.preferred : null) : Couriers.Choose(t.preferred, map);
            if (f == null) return false;
            var spot = CarrierSpots.Spot(map, out var where);
            if (!spot.IsValid || !spot.InBounds(map)) return false;
            var tp = TraverseParms.For(TraverseMode.PassDoors, Danger.Deadly, false);
            if (!CarrierSpots.EntryCell(map, spot, out var entry)
                && !RCellFinder.TryFindRandomPawnEntryCell(out entry, map, CellFinder.EdgeRoadChance_Friendly, false, c => map.reachability.CanReach(c, spot, PathEndMode.OnCell, tp)))
                return false;
            if (!CarrierKinds.AnyPerson(f)) return false;
            float bulk = Bulk(t);
            var animalKind = Couriers.AnimalKind(f, map);
            bool animal = t.kind != CourierKind.Await && CourierMath.PackAnimal(bulk, animalKind != null);
            int n = t.kind == CourierKind.Await ? 1 : CourierMath.PeopleWithAnimal(bulk, animal);
            // Taking a prisoner away: never fewer than two.
            if (t.fetchPrisoner) n = Math.Max(2, n);
            var people = new List<Pawn>();
            var mounts = new List<Pawn>();
            Pawn beast = null;
            try
            {
                for (int i = 0; i < n; i++)
                {
                    // A kind drawn for each of them, so two porters needn't be two of a kind.
                    var kind = CarrierKinds.Person(f);
                    var p = kind != null ? Arrivals.Make(kind, f) : null;
                    if (p == null) continue;
                    // Their own things stay at home: what they carry here is the trip's.
                    p.inventory?.DestroyAll();
                    people.Add(p);
                }
                if (animal)
                {
                    beast = PawnGenerator.GeneratePawn(new PawnGenerationRequest(animalKind, f, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true));
                    beast?.inventory?.DestroyAll();
                }
                // With Giddy-Up, porters and couriers of a riding age come in on a mount each, as the post rider does: mounts[i]
                // is people[i]'s (null for one who walks), so a rider who gets off finds theirs again.
                bool ride = GiddyUpMounts.On && CourierMath.Rides((int)f.def.techLevel);
                foreach (var p in people)
                {
                    var mountKind = ride ? CarrierKinds.Mount(f, map) : null;
                    var m = mountKind != null ? PawnGenerator.GeneratePawn(new PawnGenerationRequest(mountKind, f, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true)) : null;
                    m?.inventory?.DestroyAll();
                    mounts.Add(m);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier people", e);
            }
            if (people.Count == 0)
            {
                if (beast != null) Arrivals.Discard(beast);
                foreach (var m in mounts) Arrivals.Discard(m);
                return false;
            }
            while (mounts.Count > people.Count)
            {
                Arrivals.Discard(mounts[mounts.Count - 1]);
                mounts.RemoveAt(mounts.Count - 1);
            }
            var party = new List<Pawn>(people);
            if (beast != null) party.Add(beast);
            var bearers = new List<Pawn>(party);
            party.AddRange(mounts.Where(m => m != null));
            foreach (var p in party) GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(entry, map, 3), map);
            // A neighbour's messenger set upon on the road comes in hurt (World/NeighbourLetters.cs), or, half the time, is
            // set upon at the colony's own edge as they come on (harm, part 7: Harm/Stories.cs).
            if (t.Mail && t.hurt && !Stories.SetUpon(t, people[0], map, entry)) NeighbourLetters.Waylaid(t, people[0]);
            // Harm, part 5: a courier of a people under a plague may bring it (Harm/Carriers.cs).
            Carriers.CourierCame(f, people, map);
            t.faction = f;
            t.spot = spot;
            t.atGate = where == CarrierSpot.Gate;
            t.atBag = where == CarrierSpot.Mailbag;
            t.people = people;
            t.animal = beast;
            t.mounts = mounts;
            if (!t.oldSpot.IsValid) t.oldSpot = DropCellFinder.TradeDropSpot(map);
            // The goods go with the people and the pack animal, never on a mount someone sits on.
            Pack(t, bearers);
            try
            {
                t.lord = LordMaker.MakeNewLord(f, new LordJob_Courier(t.id, spot), map, party);
            }
            catch (Exception e)
            {
                // No group to walk in with: what they carry is set down where they stand, and they go.
                CouncilLog.ErrorOnce("courier group", e);
                foreach (var p in party) DropAll(t, p, p.Position);
                t.goods.TryDropAll(spot, map, ThingPlaceMode.Near);
                Arrivals.SendAway(people);
                SendAway(t);
                t.settled = true;
                t.state = CourierState.Done;
                t.endTick = Now;
                return true;
            }
            t.state = CourierState.Coming;
            t.setOut = Now;
            // In the saddle from the edge of the map, as Giddy-Up brings its own riders in.
            for (int i = 0; i < mounts.Count && i < people.Count; i++)
                if (mounts[i] != null)
                    GiddyUpMounts.MountUp(people[i], mounts[i]);
            CourierWords.Arrive(t);
            return true;
        }

        /// <summary>The trip's load, in bulk: what they bring or what they take, whichever is more.</summary>
        private static float Bulk(CourierTrip t)
        {
            float bring = 0f;
            foreach (var thing in t.goods)
                bring += CourierMath.Bulk(thing.GetStatValue(StatDefOf.Mass) * thing.stackCount, thing.stackCount / (float)Mathf.Max(1, thing.def.stackLimit));
            float take = 0f;
            if (CourierStock.Particular(t))
            {
                foreach (var thing in t.things.Where(x => x != null && !x.Destroyed))
                    take += CourierMath.Bulk(thing.GetStatValue(StatDefOf.Mass) * thing.stackCount, thing.stackCount / (float)Mathf.Max(1, thing.def.stackLimit));
            }
            else if (t.amount > 0)
            {
                var d = t.def ?? CourierStock.Of(t, t.map).FirstOrDefault()?.def;
                if (d != null) take = CourierMath.Bulk(d.GetStatValueAbstract(StatDefOf.Mass) * t.amount, t.amount / (float)Mathf.Max(1, d.stackLimit));
                else take = t.amount * 0.1f;
            }
            return Mathf.Max(bring, take);
        }

        /// <summary>What they bring goes in their packs, shared out by how much each can carry (the animal most).</summary>
        private static void Pack(CourierTrip t, List<Pawn> party)
        {
            party = party.Where(p => p?.inventory?.innerContainer != null).ToList();
            if (t.goods.Count == 0 || party.Count == 0) return;
            var room = party.Select(p => Mathf.Max(1f, MassUtility.Capacity(p))).ToList();
            var load = new float[party.Count];
            foreach (var thing in t.goods.OrderByDescending(x => x.GetStatValue(StatDefOf.Mass) * x.stackCount).ToList())
            {
                int left = thing.stackCount;
                float unit = Mathf.Max(0.001f, thing.GetStatValue(StatDefOf.Mass));
                while (left > 0 && !thing.Destroyed)
                {
                    int best = 0;
                    for (int i = 1; i < party.Count; i++)
                        if (room[i] - load[i] > room[best] - load[best]) best = i;
                    int fits = Mathf.Max(1, Mathf.FloorToInt((room[best] - load[best]) / unit));
                    int n = Mathf.Min(left, fits);
                    // The last bearer with room takes the rest, rather than split hairs over a few.
                    if (party.Count == 1 || room.Select((r, i) => r - load[i]).Count(r => r > unit) <= 1) n = left;
                    var inv = party[best].inventory?.innerContainer;
                    int moved = inv == null ? 0 : t.goods.TryTransferToContainer(thing, inv, n, true);
                    if (moved <= 0) break;
                    load[best] += moved * unit;
                    left -= moved;
                    if (!t.toUnload.Contains(party[best])) t.toUnload.Add(party[best]);
                }
            }
        }

        // ---------------- Their business ----------------

        /// <summary>
        /// Someone of the trip sets down what <paramref name="from"/> (themselves, or the pack animal beside them) carries
        /// for the colony, by <paramref name="at"/>. What's set down is the colony's. An event's visitor sets down what
        /// they carried in.
        /// </summary>
        public void Unload(CourierTrip t, Pawn by, Pawn from, IntVec3 at)
        {
            if (t == null) return;
            if (t.bearerTrip)
            {
                var map = by?.Map ?? t.map;
                if (!at.IsValid || map == null || !at.InBounds(map)) at = by != null && by.Spawned ? by.Position : t.oldSpot;
                if (map == null || !at.IsValid) return;
                var placed = new List<Thing>();
                foreach (var thing in t.goods.ToList())
                    if (t.goods.TryDrop(thing, at, map, ThingPlaceMode.Near, thing.stackCount, out var lying))
                    {
                        lying?.SetForbidden(false, false);
                        if (lying != null) placed.Add(lying);
                    }
                if (by != null) CourierWords.SayInPerson(by, t.bringTag);
                QWCouriers.SetDown(placed);
                if (!CourierWords.SendLetter(t, placed.Count > 0 ? new LookTargets(placed) : null))
                    CourierWords.HandedOver(t, by, placed);
                return;
            }
            if (from == null || !t.toUnload.Contains(from)) return;
            var down = t.shutOut && !t.shutTold ? new List<Thing>() : null;
            var setDown = down ?? new List<Thing>();
            int n = DropAll(t, from, at, setDown);
            t.toUnload.Remove(from);
            t.unloaded += n;
            // Quiet Wonders: a little dust where the load goes down by the mailbag (nothing without it, as before).
            if (n > 0) QWCouriers.SetDown(setDown);
            // The road's news when a world event runs on it (World/Home/WorldHome.cs, B3), else their usual word.
            if (by != null && n > 0 && !RoadNews.Say(by, t.faction, by.MapHeld)) CourierWords.Say(by, t, "deliver");
            // Set down short of the mailbag for want of a way in: the message says why, once a trip, the porter standing by it.
            if (down != null && n > 0)
            {
                t.shutTold = true;
                CourierWords.ShutOut(t, by ?? from, down);
            }
        }

        /// <summary>
        /// Everything in someone's pack set down near a cell (theirs, for a courier, is all the trip's); how many things. At
        /// the colony's mailbag, on the cells beside it (a pile of stacks goes round it), never on the bag itself.
        /// </summary>
        private static int DropAll(CourierTrip t, Pawn p, IntVec3 at, List<Thing> placed = null)
        {
            var inv = p?.inventory?.innerContainer;
            var map = p?.MapHeld ?? t.map;
            if (inv == null || inv.Count == 0 || map == null) return 0;
            if (!at.IsValid || !at.InBounds(map)) at = p.Spawned ? p.Position : t.oldSpot;
            bool bag = t.atBag && at == t.spot;
            int n = 0;
            foreach (var thing in inv.ToList())
            {
                int count = thing.stackCount;
                Thing lying;
                bool down = bag ? CarrierSpots.SetDownBeside(inv, thing, count, map, at, out lying) : inv.TryDrop(thing, at, map, ThingPlaceMode.Near, count, out lying);
                if (down)
                {
                    lying?.SetForbidden(false, false);
                    if (lying != null) placed?.Add(lying);
                    n += count;
                }
            }
            return n;
        }

        /// <summary>One of them took <paramref name="n"/> from the stores.</summary>
        public void Notify_Loaded(CourierTrip t, Pawn by, int n)
        {
            if (t == null || n <= 0) return;
            bool first = t.taken == 0;
            t.taken += n;
            if (first && by != null) CourierWords.Say(by, t, "collect");
        }

        /// <summary>
        /// Still there to be taken away: the colony's prisoner, or the colony's animal (or one of their own the colony
        /// kept for them: a stray, Happenings/StrayBeast.cs), on this map.
        /// </summary>
        public static bool FetchOk(CourierTrip t)
        {
            var x = t.fetch;
            if (x == null || x.Dead || !x.Spawned || x.Map != t.map) return false;
            if (t.fetchPrisoner) return x.IsPrisonerOfColony;
            return x.Faction == Faction.OfPlayer || (x.Faction != null && x.Faction == t.preferred);
        }

        /// <summary>The one they came for is handed over: theirs now, and they walk off with the group.</summary>
        public void Fetched(CourierTrip t, Pawn by)
        {
            if (t == null || !t.FetchPending || !FetchOk(t) || t.lord == null) return;
            var x = t.fetch;
            try
            {
                x.jobs?.StopAll();
                Lords.Leave(x);
                x.roping?.BreakAllRopes();
                if (x.playerSettings != null && !x.RaceProps.Humanlike) x.playerSettings.Master = null;
                if (t.fetchPrisoner)
                {
                    t.fetchFaction = x.Faction;
                    x.guest?.SetGuestStatus(null);
                }
                if (x.Faction != t.faction) x.SetFaction(t.faction);
                if (t.lord.CanAddPawn(x)) t.lord.AddPawn(x);
                t.fetched = true;
                if (by != null) CourierWords.Say(by, t, "fetch");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier fetched", e);
                t.fetchFailed = true;
            }
        }

        /// <summary>The old way of handing someone over (no courier, or one who never got to them): gone at once.</summary>
        private static void FetchNow(CourierTrip t)
        {
            var x = t.fetch;
            if (!FetchOk(t)) return;
            try
            {
                if (t.fetchPrisoner)
                {
                    x.DeSpawn();
                    x.guest?.SetGuestStatus(null);
                    if (!Find.WorldPawns.Contains(x)) Find.WorldPawns.PassToWorld(x, PawnDiscardDecideMode.Decide);
                }
                else
                {
                    // An animal given back walks off by itself.
                    Lords.Leave(x);
                    x.roping?.BreakAllRopes();
                    if (x.playerSettings != null) x.playerSettings.Master = null;
                    var to = t.preferred ?? t.faction;
                    if (to != null && x.Faction != to) x.SetFaction(to);
                    if (!x.Downed && ReachabilityUtility.CanReachMapEdge(x))
                        LordMaker.MakeNewLord(x.Faction, new LordJob_ExitMapBest(Pace.Errand, false, false), x.Map, new List<Pawn> { x });
                    else
                    {
                        x.DeSpawn();
                        if (!Find.WorldPawns.Contains(x)) Find.WorldPawns.PassToWorld(x, PawnDiscardDecideMode.Decide);
                    }
                }
                t.fetched = true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier fetch now", e);
            }
        }

        /// <summary>They don't pay (the one they came for is gone): nothing left in their packs is set down.</summary>
        private static void Forfeit(CourierTrip t)
        {
            t.toUnload.Clear();
            if (t.goods.Count > 0) t.goods.ClearAndDestroyContents();
        }

        // ---------------- Ending ----------------

        /// <summary>A trip that never came (or couldn't): what it brought is set down and what it was to take is taken, the old way, now.</summary>
        private void SettleNow(CourierTrip t, CourierEnd end, bool quiet)
        {
            t.quiet = t.quiet || quiet;
            End(t, end);
        }

        /// <summary>
        /// It's over, early or not: the rest of the deal settled (or not) as CourierMath says, once; the group sent on its
        /// way if they're still about.
        /// </summary>
        private void End(CourierTrip t, CourierEnd end)
        {
            if (t.state == CourierState.Done || t.state == CourierState.Leaving)
            {
                if (!t.settled) Settle(t, end);
                return;
            }
            bool wasHere = (t.state == CourierState.Coming || t.state == CourierState.Working) && !t.bearerTrip;
            Settle(t, end);
            // The event's own visitor goes about their own business, as before.
            if (t.bearerTrip) t.people.Clear();
            if (end == CourierEnd.Harmed || end == CourierEnd.Hostile || !wasHere)
            {
                // A group that fights its way out (or never came, or the event's own visitor) goes on its own.
                t.state = wasHere ? CourierState.Leaving : CourierState.Done;
                t.endTick = Now;
                return;
            }
            Leave(t, end);
        }

        /// <summary>They walk off (their business done, or given up on).</summary>
        private void Leave(CourierTrip t, CourierEnd end)
        {
            if (!t.settled) Settle(t, end);
            t.end = end;
            t.state = CourierState.Leaving;
            t.endTick = Now;
            try
            {
                if (t.lord != null && t.MapThere && t.map.lordManager.lords.Contains(t.lord)) t.lord.ReceiveMemo(LordJob_Courier.MemoLeave);
                else SendAway(t);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier leave", e);
            }
            if (end == CourierEnd.Done)
            {
                var last = t.Bearers.FirstOrDefault();
                if (last != null && Rand.Chance(0.5f)) CourierWords.Say(last, t, "leave");
            }
        }

        /// <summary>
        /// The rest of the deal, once: goods still owed to the colony set down, goods still owed by it taken, someone
        /// still to be handed over handed over; and a held letter sent.
        /// </summary>
        private void Settle(CourierTrip t, CourierEnd end)
        {
            if (t.settled) return;
            t.settled = true;
            t.end = end;
            var map = t.MapThere ? t.map : null;
            var look = new List<Thing>();
            bool incoming = false, outgoing = false;
            // Someone they came for and never took: handed over the old way (and then they pay), unless the deal broke.
            if (map != null && t.FetchPending && CourierMath.SettleOutgoing(end))
            {
                if (FetchOk(t))
                {
                    FetchNow(t);
                    outgoing = true;
                }
                else
                {
                    t.fetchFailed = true;
                    Forfeit(t);
                }
            }
            else if (t.FetchPending) Forfeit(t);
            // Owed to the colony.
            if (map != null && CourierMath.SettleIncoming(end))
            {
                foreach (var p in t.toUnload.ToList())
                {
                    if (p == null || p.Dead || !p.Spawned || p.Map != map)
                    {
                        // Gone off the map with it: what they carried comes the old way. Dead, or carried off by
                        // someone here: it stays with them.
                        if (p != null && !p.Dead && p.MapHeld == null) t.goods.TryAddRangeOrTransfer(p.inventory?.innerContainer?.ToList() ?? new List<Thing>(), true, true);
                        continue;
                    }
                    // They set it down where they stand (if the colony can get to it), else where traders leave goods.
                    var at = p.Position.InBounds(map) && map.reachability.CanReachColony(p.Position) ? p.Position : t.oldSpot;
                    if (DropAll(t, p, at) > 0) incoming = true;
                    look.Add(p);
                }
                t.toUnload.Clear();
                if (t.goods.Count > 0)
                {
                    // The event's visitor who never got to the colony leaves it at their feet if they're still about.
                    var x = t.bearerTrip ? t.people.FirstOrDefault() : null;
                    var at = x != null && x.Spawned && x.Map == map && map.reachability.CanReachColony(x.Position) ? x.Position
                        : t.oldSpot.IsValid && t.oldSpot.InBounds(map) ? t.oldSpot : DropCellFinder.TradeDropSpot(map);
                    foreach (var thing in t.goods.ToList())
                        if (t.goods.TryDrop(thing, at, map, ThingPlaceMode.Near, thing.stackCount, out var lying))
                        {
                            lying?.SetForbidden(false, false);
                            if (lying != null) look.Add(lying);
                            incoming = true;
                        }
                }
            }
            if (t.goods.Count > 0) t.goods.ClearAndDestroyContents();
            // Owed by the colony.
            if (map != null && t.Takes && CourierMath.SettleOutgoing(end))
            {
                int left = t.LeftToTake;
                if (left > 0)
                {
                    int got = CourierStock.TakeNow(t, left);
                    if (got > 0) outgoing = true;
                    t.taken += got;
                }
                // Paid in full by the gate for goods the stores no longer held: the payment for what is missing goes back
                // with them (CourierMath.PayBack). Before, the colony kept the whole payment and the goods it no longer had.
                int back = t.payDef != null ? CourierMath.PayBack(t.payCount, t.amount, t.taken) : 0;
                if (back > 0)
                {
                    int paidBack = PlayCarry.Take(map, null, t.payDef, back);
                    if (paidBack > 0) CourierWords.PaidBack(t, paidBack);
                }
            }
            // A letter that waited for them comes now, whatever happened (it tells of something already decided).
            bool lettered = map != null && CourierWords.SendLetter(t, look.Count > 0 ? new LookTargets(look.Where(x => x.Spawned)) : null);
            if (!t.quiet && !lettered && (incoming || outgoing)) CourierWords.Settled(t, end, incoming, outgoing, look);
        }

        /// <summary>One of them was lost to the group (from its LordJob).</summary>
        public void Notify_Lost(int tripId, Pawn p, PawnLostCondition cond)
        {
            var t = Get(tripId);
            if (t == null || p == null) return;
            try
            {
                if (p == t.fetch)
                {
                    // The one they took away, off the map: back to their own people.
                    if (cond == PawnLostCondition.ExitedMap && t.fetchFaction != null && !t.fetchFaction.defeated && p.Faction != t.fetchFaction)
                        p.SetFaction(t.fetchFaction);
                    return;
                }
                switch (cond)
                {
                    case PawnLostCondition.MadePrisoner:
                    case PawnLostCondition.MadeSlave:
                        t.harmed = true;
                        if (!t.settled && t.state != CourierState.Pending) End(t, CourierEnd.Harmed);
                        break;
                    case PawnLostCondition.ExitedMap:
                        // Off the map before their business was settled (the group's own clock): settle it first, from
                        // what they still carry, then clear their packs. The rest of the group is sent on its way from the
                        // next pass, not from inside the group's own bookkeeping.
                        if (!t.settled)
                        {
                            Settle(t, t.harmed ? CourierEnd.Harmed : CourierEnd.Lost);
                            if (t.state == CourierState.Coming || t.state == CourierState.Working)
                            {
                                t.state = CourierState.Leaving;
                                t.endTick = Now;
                            }
                        }
                        Clear(p);
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier lost", e);
            }
        }

        public void Notify_Harmed(int tripId)
        {
            var t = Get(tripId);
            if (t != null) t.harmed = true;
        }

        /// <summary>What a courier carries off the map is gone with them, not kept by the world's people.</summary>
        private static void Clear(Pawn p)
        {
            try
            {
                if (p?.inventory?.innerContainer != null && p.inventory.innerContainer.Count > 0) p.inventory.DestroyAll();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("courier clear", e);
            }
        }

        /// <summary>Couriers who have gone off the map (alive) have their packs cleared (never an event's own visitor's).</summary>
        private static void ClearGone(CourierTrip t)
        {
            if (t.bearerTrip) return;
            // Off the map (not just carried by someone, or in a bed being tended).
            foreach (var p in t.Party)
                if (!p.Dead && p.MapHeld == null && !p.Discarded && p.Faction != Faction.OfPlayer && !p.IsPrisoner) Clear(p);
        }

        /// <summary>None of them left on the map as theirs: dead, gone, joined the colony, or held as its prisoner or slave.</summary>
        private static bool AllGone(CourierTrip t) =>
            t.Party.All(p => p.Dead || p.Discarded || p.MapHeld != t.map || p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony);

        /// <summary>
        /// Sends the group off the map without their lord: the people, their pack animal with them, and any mount nobody
        /// sits on any more (a ridden one goes with its rider, as Giddy-Up carries it).
        /// </summary>
        private static void SendAway(CourierTrip t)
        {
            Arrivals.SendAway(t.people);
            var beasts = new List<Pawn>();
            if (t.animal != null) beasts.Add(t.animal);
            beasts.AddRange(t.mounts.Where(m => m != null && !GiddyUpMounts.CarryingRider(m)));
            foreach (var a in beasts)
            {
                if (a == null || !a.Spawned || a.Dead || a.Downed || a.Faction == null || a.Faction == Faction.OfPlayer) continue;
                Lords.Leave(a);
                LordMaker.MakeNewLord(a.Faction, new LordJob_ExitMapBest(Pace.Errand, false, true), a.Map, new List<Pawn> { a });
            }
        }

        // ---------------- Saving ----------------

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref trips, "trips", LookMode.Deep);
            Scribe_Values.Look(ref nextId, "nextId", 1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // A group lost in loading (a mod gone, an old save) is noticed on the trip's next turn: settled, and let go.
                if (trips == null) trips = new List<CourierTrip>();
                trips.RemoveAll(t => t == null);
            }
        }
    }
}
