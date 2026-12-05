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
    /// <summary>
    /// A bounty on enemies on the colony's land (docs/bounties.md), the first kind of hired work (Services/Services.cs): on
    /// one enemy, its group, or all on the land; a dangerous beast counts (a manhunter, a predator big enough to kill, an
    /// insect). Who would take it (the colony's ally, mercenaries, a people whose calling fits the enemy, an old foe of the
    /// enemy's people, or merely a neighbour at peace), what each asks (silver, goods or the spoils), their band walking in
    /// and hunting the enemies by the game's own fighting (a war band, Camps/WarCamp.cs, with Rimfolk's order to go for the
    /// bounty's enemies first, JobGiver_BountyTargets), and the settling: paid in full when the enemies are dead or gone, a
    /// part for their fallen when they give up or none of them is left standing, nothing when they find no way to them. And
    /// the enemies that stay: counted each hour while they stay on a home's land, and after some days someone with a reason
    /// may come with an offer unasked (Services/BountyOffer.cs).
    /// </summary>
    public static class Bounties
    {
        /// <summary>A war band's <see cref="WarBand.called"/> for a bounty's hunters.</summary>
        public const string Called = "bounty";

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static ServiceBook Book => ServiceBook.Instance;

        private static string W(string key, params NamedArgument[] args) => Services.W(key, args);

        // ================= The enemies =================

        /// <summary>A mech cluster's building (a gun, a shield, a dormant mech's shell...), hostile and standing.</summary>
        public static bool IsEnemyBuilding(Thing t) =>
            t is Building b && b.Spawned && b.Faction != null && b.Faction.HostileTo(Faction.OfPlayer) && GenHostility.IsDefMechClusterThreat(b.def);

        /// <summary>
        /// A thing a bounty may be put on: on a home map, a pawn hostile to the colony and up (a raider, a mech, a drone, a
        /// manhunter, an insect), a wild beast that is a danger to the colony now (<see cref="BeastDanger"/>), or a mech
        /// cluster's building.
        /// </summary>
        public static bool IsTarget(Thing t)
        {
            if (t == null || !t.Spawned || t.Map == null || !t.Map.IsPlayerHome) return false;
            if (t is Pawn p)
            {
                if (p.Dead || p.Downed || p.IsPrisonerOfColony || p.Faction == Faction.OfPlayer || p.RaceProps == null) return false;
                bool hostile = p.HostileTo(Faction.OfPlayer);
                if (hostile) return true;
                return p.Faction == null && p.RaceProps.Animal && BeastDanger(p);
            }
            return IsEnemyBuilding(t);
        }

        /// <summary>
        /// A wild beast that is a danger to the colony now (BountyMath.BeastThreat; the player's note on 0.406.0: the button
        /// showed on every big predator): a manhunter or one otherwise hostile, one hunting the colony's people or animals,
        /// or one that attacked them within the day.
        /// </summary>
        public static bool BeastDanger(Pawn p)
        {
            if (p?.RaceProps == null || p.Dead || p.Downed || !p.RaceProps.Animal) return false;
            bool hostile = p.HostileTo(Faction.OfPlayer);
            var job = p.CurJob;
            bool hunting = job != null && job.def == JobDefOf.PredatorHunt && job.targetA.Thing is Pawn prey && prey.Faction == Faction.OfPlayer;
            var mind = p.mindState;
            bool attacked = mind != null && mind.lastAttackedTarget.Thing is Thing hit && hit.Faction == Faction.OfPlayer && mind.lastAttackTargetTick >= 0
                            && Find.TickManager.TicksGame - mind.lastAttackTargetTick < GenDate.TicksPerDay;
            return BountyMath.BeastThreat(hostile, hunting, attacked);
        }

        /// <summary>Done with: dead, destroyed, downed, taken prisoner, or gone from the land.</summary>
        public static bool Done(Thing t, Map home)
        {
            if (t == null || t.Destroyed || !t.Spawned || t.Map != home) return true;
            if (t is Pawn p) return p.Dead || p.Downed || p.IsPrisonerOfColony || p.Faction == Faction.OfPlayer;
            return false;
        }

        /// <summary>The enemies of a bounty still on the land and standing.</summary>
        public static List<Thing> Alive(IEnumerable<Thing> targets, Map home) => targets?.Where(t => !Done(t, home)).ToList() ?? new List<Thing>();

        /// <summary>The kind of enemy a thing is.</summary>
        public static EnemyKind KindOf(Thing t)
        {
            if (t is Pawn p && p.RaceProps != null) return BountyMath.KindOf(p.RaceProps.Humanlike, p.RaceProps.IsMechanoid, p.RaceProps.Animal, false);
            return BountyMath.KindOf(false, false, false, t is Building);
        }

        /// <summary>The kind most of them are.</summary>
        public static EnemyKind KindOf(List<Thing> ts) => ts == null || ts.Count == 0 ? EnemyKind.Other : ts.GroupBy(KindOf).OrderByDescending(g => g.Count()).First().Key;

        /// <summary>The people most of them belong to (none for wild beasts).</summary>
        public static Faction PeopleOf(List<Thing> ts) => ts?.Where(t => t.Faction != null).GroupBy(t => t.Faction).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;

        /// <summary>The key of the group a thing belongs to (its people, else its kind of beast).</summary>
        public static string KeyOf(Thing t) => BountyMath.GroupKey(t?.Faction?.GetUniqueLoadID(), t?.def?.defName);

        /// <summary>Their strength: the game's combat power of each (a mech cluster's building by its own), added up.</summary>
        public static float Points(IEnumerable<Thing> ts)
        {
            float n = 0f;
            foreach (var t in ts ?? Enumerable.Empty<Thing>())
            {
                if (t is Pawn p) n += Mathf.Max(10f, p.kindDef?.combatPower ?? 40f);
                else if (t?.def?.building != null) n += Mathf.Max(10f, t.def.building.combatPower);
            }
            return n;
        }

        /// <summary>Their bodies stay where they fall (the spoils are something to carry off).</summary>
        public static bool Remains(List<Thing> ts) => ts != null && ts.Count > 0 && ts.All(t => t is Pawn p && p.RaceProps?.corpseDef != null);

        /// <summary>Them in words: "3 wasps", "a timber wolf", "4 pirates and 2 hunting dogs".</summary>
        public static string About(List<Thing> ts)
        {
            if (ts == null || ts.Count == 0) return W("CC_Svc_About_None");
            var parts = ts.GroupBy(t => t.def).OrderByDescending(g => g.Count()).Take(3)
                .Select(g => g.Count() == 1 ? Find.ActiveLanguageWorker.WithIndefiniteArticle(LabelOf(g.First())) : g.Count() + " " + Find.ActiveLanguageWorker.Pluralize(LabelOf(g.First()), g.Count()))
                .ToList();
            return TextUtil.JoinAnd(parts);
        }

        private static string LabelOf(Thing t) => t is Pawn p ? (p.kindDef?.label ?? p.def.label) : t.def.label;

        /// <summary>The enemies near a thing that belong to its group (its people or its kind of beast), each within a step of another.</summary>
        public static List<Thing> GroupOf(Thing t)
        {
            var list = new List<Thing>();
            if (!IsTarget(t)) return list;
            string key = KeyOf(t);
            var pool = AllOnLand(t.Map, true).Where(x => KeyOf(x) == key).ToList();
            list.Add(t);
            pool.Remove(t);
            float reach = BountyMath.GroupCells * BountyMath.GroupCells;
            for (int i = 0; i < list.Count; i++)
            {
                var near = pool.Where(x => (x.Position - list[i].Position).LengthHorizontalSquared <= reach).ToList();
                foreach (var x in near)
                {
                    list.Add(x);
                    pool.Remove(x);
                }
            }
            return list;
        }

        /// <summary>Every enemy on a home's land: hostile pawns up and a mech cluster's buildings; with <paramref name="beasts"/>, the dangerous wild beasts too.</summary>
        public static List<Thing> AllOnLand(Map map, bool beasts = false)
        {
            var list = new List<Thing>();
            if (map?.attackTargetsCache == null) return list;
            foreach (var target in map.attackTargetsCache.TargetsHostileToFaction(Faction.OfPlayer))
            {
                var thing = target?.Thing;
                if (thing != null && IsTarget(thing) && !list.Contains(thing)) list.Add(thing);
            }
            if (beasts)
                foreach (var p in map.mapPawns.AllPawnsSpawned)
                    if (p.Faction == null && p.RaceProps != null && p.RaceProps.Animal && !list.Contains(p) && IsTarget(p))
                        list.Add(p);
            return list;
        }

        // ================= The way to them =================

        /// <summary>
        /// Whether hunters walking in from the land's edge could get to a thing: through any open ground and through doors
        /// people open (no one's, the colony's or a friend's, or held open), never through walls or a hostile people's closed
        /// doors. Read before they come, from the map's own regions (Lean/MapFacts.cs CanGetTo reads the enemy's way to the
        /// colony; this, the hunters' way to the enemy). Once they are here, their own reach decides.
        /// </summary>
        public static bool HuntersCanGetTo(Thing t)
        {
            var map = t?.Map;
            if (map == null || !t.Spawned) return false;
            try
            {
                var starts = new List<Region>();
                if (t is Pawn) Add(starts, t.Position.GetRegion(map));
                else
                    foreach (var c in GenAdj.CellsAdjacent8Way(t))
                        if (c.InBounds(map))
                            Add(starts, c.GetRegion(map));
                foreach (var root in starts)
                {
                    bool found = false;
                    RegionTraverser.BreadthFirstTraverse(root, (from, to) => to.door == null || PeopleOpen(to.door), r =>
                    {
                        if (r.touchesMapEdge) found = true;
                        return found;
                    }, 100000);
                    if (found) return true;
                }
                return false;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounties: the way to them", e);
                return true;
            }
        }

        private static void Add(List<Region> list, Region r)
        {
            if (r != null && !list.Contains(r)) list.Add(r);
        }

        /// <summary>A door people coming for the colony's enemies would open: held open, no one's (people open those), the colony's or a friend's.</summary>
        private static bool PeopleOpen(Building_Door d) => d.Open || d.Faction == null || d.Faction == Faction.OfPlayer || !d.Faction.HostileTo(Faction.OfPlayer);

        // ================= Who would take it =================

        /// <summary>A people who would take a bounty: why, how likely, how far their nearest town is.</summary>
        public class Taker
        {
            public Faction people;
            public TakerWhy why;
            public float chance;
            public float tiles;
        }

        private static bool CanSendFighters(Faction f) => f?.def?.pawnGroupMakers != null && f.def.pawnGroupMakers.Any(m => m.kindDef == PawnGroupKindDefOf.Combat);

        /// <summary>Their living is fighting for pay: the Ashen Banner (Rimfolk's mercenaries), and Vanilla Factions Expanded - Pirates' mercenaries by name.</summary>
        public static bool Mercenaries(Faction f) => f != null && (Peoples.CallingOf(f) == PeoplesMath.Mercenaries || f.def?.defName == "VFEP_Mercenaries");

        /// <summary>
        /// The peoples who would take a bounty on such an enemy now, the strongest reason first: who can send fighters, at peace
        /// with the colony (mercenaries whatever their goodwill), not friends of the enemy's people, and not at war with a camp
        /// on the land; each with how likely they are to answer (ServiceMath.AnswerChance: why, goodwill, the road, the season,
        /// their fortunes and strength). Never sure.
        /// </summary>
        public static List<Taker> Takers(Map home, EnemyKind kind, Faction enemy, bool generous)
        {
            var list = new List<Taker>();
            if (home == null || Find.FactionManager == null) return list;
            bool winter = GenLocalDate.Season(home) == Season.Winter || GenLocalDate.Season(home) == Season.PermanentWinter;
            string calling = BountyMath.CallingFor(kind);
            foreach (var f in Find.FactionManager.AllFactionsListForReading)
            {
                if (f == null || f.IsPlayer || f.Hidden || f.defeated || f.temporary || f.def == null || !f.def.humanlikeFaction || f == enemy) continue;
                try
                {
                    bool friendOfEnemy = enemy != null && enemy.def != null && enemy.def.humanlikeFaction && !enemy.def.permanentEnemy && !f.HostileTo(enemy);
                    bool oldFoe = kind == EnemyKind.People && enemy != null && enemy.def != null && !enemy.def.permanentEnemy && f.HostileTo(enemy);
                    int goodwill = f.HasGoodwill ? f.PlayerGoodwill : 0;
                    var why = BountyMath.Why(CanSendFighters(f), f.HostileTo(Faction.OfPlayer), friendOfEnemy, goodwill, Allies.IsAlly(f), Mercenaries(f),
                        calling != null && Peoples.CallingOf(f) == calling, oldFoe);
                    if (why == TakerWhy.None || !CampCrowds.AtPeaceHere(home, f)) continue;
                    var town = WorldSituationWorker.NearestTown(f, home);
                    float tiles = town != null ? WorldSituationWorker.Distance(home, town) : 60f;
                    var fortune = town != null ? RegionFortunes.Of(town.ID) : null;
                    int towns = Find.WorldObjects.Settlements.Count(s => s.Faction == f);
                    float chance = ServiceMath.AnswerChance(why, goodwill, generous, tiles, winter, fortune.HasValue ? (int)fortune.Value : -1, towns);
                    if (chance <= 0f) continue;
                    list.Add(new Taker { people = f, why = why, chance = chance, tiles = tiles });
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("bounties: who would take it", e);
                }
            }
            return list.OrderBy(t => (int)t.why).ThenByDescending(t => t.chance).ToList();
        }

        /// <summary>Those the word reaches: by comms, those who can be called; by a fire, those near enough to see it.</summary>
        public static bool Reached(Taker t, WordWay way) => way == WordWay.Comms ? PostReach.Callable(t.people) || t.tiles <= ServiceMath.FireTiles : t.tiles <= ServiceMath.FireTiles;

        /// <summary>
        /// Those a request's word reaches: by its own means; or, while a hired messenger carries it further (Messengers.Further),
        /// those its own word did not reach, within the messenger's road, who have not answered yet.
        /// </summary>
        public static bool Reached(Taker t, ServiceRequest r)
        {
            if (t == null || r == null) return false;
            if (!r.furtherNow) return Reached(t, r.way);
            return !Reached(t, r.way) && t.tiles <= ServiceMath.MessengerWordTiles && !r.offers.Any(o => o != null && o.people == t.people);
        }

        /// <summary>
        /// The word is out (Services.WordOut): each people it reaches decides now, by its chance, whether it answers and what
        /// it asks, and its answer comes in some hours later, nearest first. Nobody may answer at all.
        /// </summary>
        public static void Offers(ServiceRequest r)
        {
            var takers = Takers(r.home, r.enemy, r.enemyPeople, r.generous).Where(t => (r.to == null || t.people == r.to) && Reached(t, r)).ToList();
            float points = Points(r.targets);
            int fighters = BountyMath.Fighters(points);
            bool remains = Remains(r.targets);
            int before = r.offers.Count;
            foreach (var t in takers)
            {
                if (r.offers.Count >= ServiceMath.MaxOffers) break;
                if (!Rand.Chance(t.chance)) continue;
                r.offers.Add(MakeOffer(r.home, t, r.silver, fighters, r.enemy, remains, r.goodsOk, r.wordOut, r.way == WordWay.Comms));
            }
            // Nobody answered by their own chance: the likeliest of those reached most often answers all the same.
            if (ServiceMath.LikeliestAnyway(r.offers.Count > before, takers.Count, r.furtherNow, Rand.Value))
                r.offers.Add(MakeOffer(r.home, Likeliest(takers), r.silver, fighters, r.enemy, remains, r.goodsOk, r.wordOut, r.way == WordWay.Comms));
        }

        /// <summary>The people likeliest to answer among those reached (Services: when nobody answered by their own chance).</summary>
        public static Taker Likeliest(List<Taker> takers) => takers.OrderByDescending(t => t.chance).ThenBy(t => t.tiles).First();

        /// <summary>One people's offer: their asking in silver (more for a long road, now and then dear), goods they value from the colony's stores, the spoils where they fit.</summary>
        public static ServiceOffer MakeOffer(Map home, Taker t, int offered, int fighters, EnemyKind kind, bool remains, bool goodsOk, int from, bool comms)
        {
            float extra = Mathf.Max(0f, ServiceMath.Wages(fighters, t.tiles) - ServiceMath.Wages(fighters, BountyMath.UsualTiles));
            var o = new ServiceOffer
            {
                people = t.people, why = t.why, tiles = t.tiles, at = from + Mathf.RoundToInt(ServiceMath.AnswerHours(t.tiles, comms) * GenDate.TicksPerHour),
                silver = ServiceMath.Asking(offered, t.why, Rand.Value, extra, ServiceMath.Dear(Rand.Value))
            };
            if (goodsOk && BountyMath.GoodsFit(t.why))
            {
                // What their people value: the plain goods the colony can spare, the kinds their age uses first (Pacts.CartChoices).
                foreach (var (def, _, valuable) in Pacts.CartChoices(home, t.people))
                {
                    if (valuable || def == null) continue;
                    if (!ServiceMath.GoodsFit(o.silver, def.BaseMarketValue, PlayCarry.Have(home, def.defName, def))) continue;
                    o.goods = def.defName;
                    o.count = ServiceMath.GoodsCount(o.silver, def.BaseMarketValue);
                    break;
                }
            }
            o.spoils = goodsOk && BountyMath.SpoilsFit(kind, t.why, remains);
            return o;
        }

        // ================= The band =================

        /// <summary>
        /// Their band is due: they walk in from an edge and hunt the bounty's enemies (Camps/WarCamp.cs, with the order to go
        /// for them first). With the enemies gone before they came, they turn back and nothing is owed; with another band of
        /// fighters on the land, they wait an hour.
        /// </summary>
        public static void Arrive(ServiceContract c)
        {
            var home = c.home;
            var f = c.people;
            if (home == null || !Find.Maps.Contains(home) || f == null || f.defeated || f.HostileTo(Faction.OfPlayer))
            {
                Services.End(c, DealStage.Ended);
                return;
            }
            var alive = Alive(c.targets, home);
            if (alive.Count == 0)
            {
                c.end = BountyEnd.Gone;
                Services.End(c, DealStage.Ended);
                // apart: their band reached the land after the enemies were gone; told in a message.
                Tell.Message(NewsKind.World, Importance.Notable, home, W("CC_Svc_Bounty_Late", Services.People(f).Named("PEOPLE"), c.about.Named("ABOUT")), LookTargets.Invalid,
                    MessageTypeDefOf.NeutralEvent);
                return;
            }
            if (CampTracker.Instance == null) return;
            if (CampTracker.WarBandAt(home) != null)
            {
                c.due = Now + GenDate.TicksPerHour;
                return;
            }
            var pawns = WarCamps.MakeFightersFor(f, home, BountyMath.BandThreat(Points(alive)));
            var band = pawns.Count > 0 ? WarCamps.Start(home, f, PeopleOf(alive) ?? c.enemyPeople, pawns, Called, c.id) : null;
            if (band == null)
            {
                foreach (var p in pawns) Arrivals.Discard(p);
                c.due = Now + GenDate.TicksPerHour;
                return;
            }
            // Hired to go in, not to wait for the colony's fighters: a sleeping enemy is woken by their own attack.
            band.goIn = true;
            band.metEnemy = true;
            c.stage = DealStage.Running;
            c.came = Now;
            c.fighters = pawns.Count;
            Inbox.Dirty();
            // The road's dust as they walk in, Quiet Wonders' where it is on (Touches/VisualTouches.cs), else the game's.
            VisualTouches.BandArrives(home, pawns);
            PeoplesG.SayLine(pawns[0], ServicesDefOf.Rimfolk_Evt_BountyOffer, "arrive");
            Tell.Letter(NewsKind.World, Importance.Important, home, W("CC_Svc_Bounty_ArrivedLabel", Services.People(f).Named("PEOPLE")),
                W("CC_Svc_Bounty_Arrived", Services.People(f).Named("PEOPLE"), pawns.Count.Named("COUNT"), c.about.Named("ABOUT"),
                    Services.Coin(c.pay, c.silver, c.goods, c.count).Named("PRICE")) + (alive.All(HuntersCanGetTo) ? "" : "\n\n" + W("CC_Svc_Bounty_ArrivedShut")),
                LetterDefOf.PositiveEvent, new LookTargets(pawns.Cast<Thing>()), f);
        }

        /// <summary>The contract a band of hunters works for, or null.</summary>
        public static ServiceContract ContractOf(WarBand b) => b == null || b.called != Called ? null : Book?.Contract(b.contract);

        /// <summary>
        /// The band's hour on the land (WarCamps.Watch hands a bounty's band here): the enemies dead or gone, they are done and
        /// paid; none of them left standing, or the colony turned on them, or days at it without an end, it ends there; no way
        /// to the enemies for some hours, they go home.
        /// </summary>
        public static void BandHour(WarBand b, CampTracker tracker)
        {
            var c = ContractOf(b);
            if (c == null || !c.Live)
            {
                tracker.Forget(b);
                if (b.LordAlive) b.lord.ReceiveMemo(LordJob_WarBand.MemoLeave);
                return;
            }
            var map = b.map;
            c.fell = b.Fell;
            if (map == null || !Find.Maps.Contains(map) || !b.LordAlive || b.Here.Count(p => !p.Downed) == 0)
            {
                End(c, b, tracker, BountyEnd.Fled);
                return;
            }
            if (b.faction == null || b.faction.HostileTo(Faction.OfPlayer) || b.lord.CurLordToil is LordToil_ExitMapAndDefendSelf)
            {
                End(c, b, tracker, BountyEnd.Betrayed);
                return;
            }
            var alive = Alive(c.targets, map);
            if (alive.Count == 0)
            {
                End(c, b, tracker, BountyEnd.Done);
                return;
            }
            WarBandOrders.Refresh(b);
            var walker = b.Here.FirstOrDefault(p => !p.Downed);
            bool way = walker != null && alive.Any(t => walker.CanReach(t, PathEndMode.Touch, Danger.Deadly));
            if (!way)
            {
                if (c.noWaySince < 0) c.noWaySince = Now;
                if (!c.toldNoWay)
                {
                    c.toldNoWay = true;
                    // apart: they stand by just outside the colony looking for a way in (the duty's focus), seen.
                    Tell.Message(NewsKind.World, Importance.Notable, map, W("CC_Svc_Bounty_NoWayYet", Services.People(c.people).Named("PEOPLE"), c.about.Named("ABOUT")),
                        new LookTargets(b.Here), MessageTypeDefOf.NeutralEvent);
                }
                if (Now - c.noWaySince >= BountyMath.NoWayHours * GenDate.TicksPerHour) End(c, b, tracker, BountyEnd.NoWay);
                return;
            }
            c.noWaySince = -1;
            if (b.Days >= BountyMath.GiveUpDays) End(c, b, tracker, BountyEnd.GaveUp);
        }

        /// <summary>
        /// The hunt ends: what is owed by how it ended is paid (their courier comes for it, Services.Pay; the spoils carried off
        /// by them now), their people remember how it went, one letter says it plainly, and the band goes home with their dead.
        /// </summary>
        public static void End(ServiceContract c, WarBand b, CampTracker tracker, BountyEnd end)
        {
            var f = c.people;
            var map = b?.map ?? c.home;
            var here = b?.Here ?? new List<Pawn>();
            c.end = end;
            c.fell = b?.Fell ?? c.fell;
            int whole = c.pay == ServicePay.Goods ? c.count : c.silver;
            int owed = BountyMath.Owed(end, c.fell, whole, c.pay);
            bool paidInFull = true;
            // Settled before paying: the courier's own trip holds what it comes for from here on.
            Services.End(c, end == BountyEnd.Betrayed ? DealStage.Broken : end == BountyEnd.Done ? DealStage.Kept : DealStage.Ended);
            int paid = 0;
            int carried = 0;
            if (c.pay == ServicePay.Spoils && owed > 0) carried = CarrySpoils(map, f, here, c.targets);
            else if (owed > 0)
            {
                paid = Services.Pay(c, owed, out bool shortOf);
                paidInFull = !shortOf;
                if (shortOf) c.stage = DealStage.Broken;
            }
            int goodwill = BountyMath.Goodwill(end, paidInFull);
            if (f != null && goodwill != 0) WorldSituationWorker.Goodwill(f, goodwill, goodwill > 0 ? GoodwillWhy.DealKept : GoodwillWhy.DealBroken);
            if (f != null && end == BountyEnd.Done) FactionMemory.Note(f, paidInFull ? "contractKept" : "contractBroken", c.about);
            if (f != null && end == BountyEnd.Betrayed) FactionMemory.Note(f, "contractBroken", c.about);
            // Their own dead carried off with them (never while enemies are still about), and the band on its way home.
            if (map != null && f != null && Alive(c.targets, map).Count == 0 && !MapFacts.HostilesOn(map))
                try
                {
                    Camp.CarryDead(map, f, here, IntVec3.Invalid);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("bounties: their dead carried home", e);
                }
            var speaker = here.FirstOrDefault(p => !p.Downed && p.Spawned);
            if (speaker != null) PeoplesG.SayLine(speaker, ServicesDefOf.Rimfolk_Evt_BountyOffer, end == BountyEnd.Done ? "done" : end == BountyEnd.NoWay ? "noway" : "gaveup");
            if (b != null)
            {
                if (b.LordAlive && b.lord.ownedPawns.Count > 0 && end != BountyEnd.Betrayed) b.lord.ReceiveMemo(LordJob_WarBand.MemoLeave);
                tracker?.Forget(b);
            }
            bool nothing = owed <= 0 && (end == BountyEnd.GaveUp || end == BountyEnd.Fled);
            string text = W("CC_Svc_Bounty_End_" + end + (nothing ? "Nothing" : ""), Services.People(f).Named("PEOPLE"), c.about.Named("ABOUT"), c.fighters.Named("COUNT"), c.fell.Named("FELL"),
                Services.Coin(c.pay, paid, c.goods, paid).Named("PAID"), Services.Coin(c.pay, c.silver, c.goods, c.count).Named("PRICE"));
            if (c.pay == ServicePay.Spoils && end == BountyEnd.Done) text += " " + W(carried > 0 ? "CC_Svc_Bounty_Spoils" : "CC_Svc_Bounty_NoSpoils");
            else if (paid > 0) text += " " + W(Couriers.On ? "CC_Svc_Bounty_PaidCourier" : "CC_Svc_Bounty_PaidNow", Services.Coin(c.pay, paid, c.goods, paid).Named("PAID"));
            if (!paidInFull) text += " " + W("CC_Svc_Bounty_Short", Services.People(f).Named("PEOPLE"));
            Tell.Letter(NewsKind.World, Importance.Notable, map, W("CC_Svc_Bounty_EndLabel_" + (end == BountyEnd.Done ? "Done" : "Not"), Services.People(f).Named("PEOPLE")), text,
                end == BountyEnd.Done ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent, here.Count > 0 ? new LookTargets(here.Cast<Thing>()) : LookTargets.Invalid, f);
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, text));
        }

        /// <summary>
        /// The spoils: the bodies of the bounty's enemies are taken up by the hunters, one by each who can carry, and carried
        /// off the land with them (the camps' own carrying job). Returns how many were taken up.
        /// </summary>
        private static int CarrySpoils(Map map, Faction f, List<Pawn> hunters, List<Thing> targets)
        {
            if (map == null || f == null || CampDefOf.Council_CampCarryHome == null) return 0;
            var bearers = hunters.Where(p => p != null && p.Spawned && p.Map == map && !p.Dead && !p.Downed && !p.InMentalState && p.carryTracker?.CarriedThing == null
                                             && !p.WorkTagIsDisabled(WorkTags.Hauling)).ToList();
            var bodies = targets.OfType<Pawn>().Select(p => p.Corpse).Where(x => x != null && x.Spawned && x.Map == map).ToList();
            int taken = 0;
            foreach (var corpse in bodies)
            {
                var bearer = bearers.Where(p => p.CanReserveAndReach(corpse, PathEndMode.ClosestTouch, Danger.Some)).OrderBy(p => p.Position.DistanceToSquared(corpse.Position)).FirstOrDefault();
                if (bearer == null || !RCellFinder.TryFindBestExitSpot(bearer, out var exit)) continue;
                Lords.Leave(bearer);
                var job = JobMaker.MakeJob(CampDefOf.Council_CampCarryHome, corpse, exit);
                job.count = 1;
                bearer.jobs.StartJob(job, JobCondition.InterruptForced);
                bearers.Remove(bearer);
                if (bearer.CurJob == job) taken++;
                if (bearers.Count == 0) break;
            }
            return taken;
        }

        // ================= Enemies that stay =================

        /// <summary>The group a stay's offer is being made for, while the offer event looks at it (Services/BountyOffer.cs).</summary>
        [ThreadStatic] public static EnemyStay offering;

        /// <summary>
        /// The hour: each home's enemy groups counted while they stay (a group gone is let go); once a day for a group that has
        /// stayed long enough, the roll for someone with a reason to come with an offer (never during a fight, nor with a
        /// bounty on them or one open at the home).
        /// </summary>
        public static void Stays(ServiceBook book, int now)
        {
            foreach (var map in Find.Maps)
            {
                if (map == null || !map.IsPlayerHome) continue;
                try
                {
                    StaysAt(book, map, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("bounties: enemies that stay", e);
                }
            }
        }

        private static void StaysAt(ServiceBook book, Map map, int now)
        {
            var mine = book.stays.Where(s => s.map == map).ToList();
            if (!MapFacts.HostilesOn(map))
            {
                if (mine.Count > 0) book.stays.RemoveAll(s => s.map == map);
                return;
            }
            var keys = new HashSet<string>(AllOnLand(map).Select(KeyOf));
            foreach (var s in mine)
                if (!keys.Contains(s.key))
                    book.stays.Remove(s);
            foreach (var key in keys)
            {
                var s = book.stays.FirstOrDefault(x => x.map == map && x.key == key);
                if (s == null)
                {
                    if (book.stays.Count(x => x.map == map) >= BountyMath.MaxStays) continue;
                    book.stays.Add(new EnemyStay { map = map, key = key, lastSeen = now });
                    continue;
                }
                s.stayed = BountyMath.Stayed(s.stayed, s.lastSeen, now);
                s.lastSeen = now;
                if (s.lastRoll >= 0 && now - s.lastRoll < GenDate.TicksPerDay) continue;
                if (!BountyMath.MayOffer(s.stayed, s.lastOffer, book.lastOffer, now)) continue;
                s.lastRoll = now;
                if (!BountyMath.OfferRoll(Rand.Value)) continue;
                if (MapFacts.ThreatOn(map) || Services.OpenAt(map) != null || Services.LiveAt(map).Any()) continue;
                if (TryOffer(map, s))
                {
                    s.lastOffer = now;
                    book.lastOffer = now;
                }
            }
        }

        /// <summary>The group's enemies on the land now.</summary>
        public static List<Thing> GroupNow(Map map, EnemyStay s) => s == null ? new List<Thing>() : AllOnLand(map).Where(t => KeyOf(t) == s.key).ToList();

        private static bool TryOffer(Map map, EnemyStay s)
        {
            var def = ServicesDefOf.Rimfolk_Evt_BountyOffer;
            if (def?.Worker == null) return false;
            offering = s;
            try
            {
                var parms = StorytellerUtility.DefaultParmsNow(def.category ?? IncidentCategoryDefOf.Misc, map);
                parms.forced = true;
                return def.Worker.CanFireNow(parms) && def.Worker.TryExecute(parms);
            }
            finally
            {
                offering = null;
            }
        }

        /// <summary>Dev mode: the group of enemies at a home that has stayed longest counts as staying long enough, and an offer is tried now.</summary>
        public static string OfferNow(Map map)
        {
            var book = Book;
            if (book == null || map == null) return "no book or map.";
            var s = book.stays.Where(x => x.map == map).OrderByDescending(x => x.stayed).FirstOrDefault();
            if (s == null)
            {
                var first = AllOnLand(map).FirstOrDefault();
                if (first == null) return "no enemies on the land.";
                s = new EnemyStay { map = map, key = KeyOf(first), lastSeen = Now };
                book.stays.Add(s);
            }
            s.stayed = Mathf.Max(s.stayed, (int)(BountyMath.StayDays * GenDate.TicksPerDay));
            return TryOffer(map, s) ? "someone came with an offer." : "nobody could come (no one with a reason, a fight on, a letter waiting, or a bounty already).";
        }
    }

    /// <summary>
    /// A bounty's hunters go for its enemies first, wherever they are on the land (a quiet drone shut in a room, a wild
    /// predator the game's own hunt never looks at): to the nearest they can reach, then their attack. Others' bands do not.
    /// </summary>
    public class JobGiver_BountyTargets : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            var band = WarBandOrders.BandOf(pawn);
            var c = Bounties.ContractOf(band);
            if (c == null || !c.Live) return null;
            Thing best = null;
            int bestDist = int.MaxValue;
            foreach (var t in Bounties.Alive(c.targets, pawn.Map))
            {
                int d = t.Position.DistanceToSquared(pawn.Position);
                if (d < bestDist && pawn.CanReach(t, PathEndMode.Touch, Danger.Deadly))
                {
                    best = t;
                    bestDist = d;
                }
            }
            return best == null ? null : Attack(pawn, best);
        }

        /// <summary>An attack on a thing: in melee, or from where their weapon reaches it (WarBandOrders.Attack, for any thing).</summary>
        public static Job Attack(Pawn pawn, Thing target)
        {
            var verb = pawn.TryGetAttackVerb(target, true);
            if (verb == null) return null;
            if (verb.verbProps.IsMeleeAttack)
            {
                var melee = JobMaker.MakeJob(JobDefOf.AttackMelee, target);
                melee.expiryInterval = 480;
                melee.checkOverrideOnExpire = true;
                return melee;
            }
            if (verb.CanHitTarget(target))
            {
                var shoot = JobMaker.MakeJob(JobDefOf.AttackStatic, target);
                shoot.endIfCantShootTargetFromCurPos = true;
                shoot.expiryInterval = 400;
                shoot.checkOverrideOnExpire = true;
                return shoot;
            }
            var req = new CastPositionRequest { caster = pawn, target = target, verb = verb, maxRangeFromTarget = verb.EffectiveRange, wantCoverFromTarget = verb.EffectiveRange > 5f };
            var go = JobMaker.MakeJob(JobDefOf.Goto, CastPositionFinder.TryFindCastPosition(req, out var dest) ? (LocalTargetInfo)dest : (LocalTargetInfo)target);
            go.expiryInterval = 500;
            go.checkOverrideOnExpire = true;
            return go;
        }
    }
}
