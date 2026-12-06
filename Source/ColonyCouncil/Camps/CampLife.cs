using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    // How a camp lives from hour to hour: arriving and unpacking, building, the day's chores and events, and leaving.
    public partial class Camp
    {
        // ---------------- Every few seconds ----------------

        public void Tick250()
        {
            if (phase == CampPhase.Over) return;
            // Their animals taken out of the group before a flight or a fight go off on their own (CampLook.cs).
            if (herd.Count > 0) LeadOffStrays();
            if (!LordAlive)
            {
                Finish();
                return;
            }
            var toil = lord.CurLordToil;
            // Those whose moment has come hear of the group's change of plan, or join its moment (CampRhythm.cs).
            Turns();
            // Their guard against a band let go by their group's own clock (half a day and more): at ease again.
            if (guarding && !(toil is LordToil_CampGuard) && CampRaids.Against(this) == null) guarding = false;
            // Their stand against a beast let go the same way (CampHarm.cs).
            if (fending && !(toil is LordToil_CampGuard)) fending = false;
            if (toil is LordToil_Camp && phase == CampPhase.Coming) Arrived();
            else if (toil is LordToil_DefendPoint && phase != CampPhase.Fighting) Fighting();
            else if (toil is LordToil_ExitMapAndDefendSelf && phase != CampPhase.Leaving && phase != CampPhase.Fighting) Scattered();
            if (Settled)
            {
                // The camp's look at itself, read by each of them as they choose what to do (CampRhythm.cs).
                LookRound();
                WatchHunts();
                WatchTrees();
                // A beast or an insect come at them: fought off by their fire, kept clear of by the rest; the camp stays (CampHarm.cs).
                if (fending || MapFacts.ThreatOn(map) || Here.Any(p => p.mindState?.meleeThreat != null)) Fend();
            }
        }

        /// <summary>Hunts that ended: the kill counted, and the hunter kept from carrying it off to the colony's stores.</summary>
        private void WatchHunts()
        {
            foreach (var animal in prey.ToList())
            {
                if (animal == null)
                {
                    prey.Remove(animal);
                    continue;
                }
                var hunter = Here.FirstOrDefault(p => p.CurJobDef == JobDefOf.Hunt && (p.CurJob.targetA.Thing == animal || (animal.Dead && p.CurJob.targetA.Thing == animal.Corpse)));
                if (animal.Dead)
                {
                    prey.Remove(animal);
                    kills.Add(animal);
                    animalsHunted++;
                    dayHunts++;
                    AddTension(termShare && !skipShare ? 1.5f : 3f);
                    // The vanilla hunt ends by hauling the body to storage; theirs goes to the camp instead.
                    if (hunter != null)
                    {
                        hunter.jobs.EndCurrentJob(JobCondition.Succeeded);
                        SayMoment(hunter, "kill", 0.6f);
                    }
                    continue;
                }
                if (hunter == null || !animal.Spawned || animal.Map != map)
                {
                    // Nobody after it any more, or it's gone from the map (fled off it, carried away).
                    prey.Remove(animal);
                    if (hunter != null) hunter.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    continue;
                }
                // Never into the colony after it, and never with any of the colony's people or animals near the line of
                // fire: a stray shot mustn't hit them.
                var home = map.areaManager.Home;
                if ((home != null && home[hunter.Position]) || !ClearOfColony(animal.Position) || ColonyInLineOfFire(hunter.Position, animal.Position))
                {
                    prey.Remove(animal);
                    hunter.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
            foreach (var k in kills.ToList())
            {
                var corpse = k.Corpse;
                if (corpse == null || !corpse.Spawned || Owns(corpse) || Now - (k.Corpse?.timeOfDeath ?? Now) > GenDate.TicksPerDay * 2) kills.Remove(k);
            }
        }

        /// <summary>Any of the colony's people or animals near the prey, or close to the line between hunter and prey.</summary>
        public bool ColonyInLineOfFire(IntVec3 from, IntVec3 to)
        {
            // Near the animal, or near the line: a pawn in the way could take a shot meant for the animal.
            foreach (var p in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
                if (VisitorActsMath.InLineOfFire(from.x, from.z, to.x, to.z, p.Position.x, p.Position.z)) return true;
            return false;
        }

        private void WatchTrees()
        {
            foreach (var t in trees.ToList())
            {
                if (t == null)
                {
                    trees.Remove(t);
                    continue;
                }
                if (t.Destroyed || !t.Spawned)
                {
                    trees.Remove(t);
                    felled.Add(t.Position);
                    felledTicks.Add(Now);
                    treesFelled++;
                    dayChops++;
                    AddTension(termBoundary && bendBoundary ? 2.5f : 1f);
                    continue;
                }
                if (!Here.Any(p => p.CurJob != null && p.CurJob.targetA.Thing == t)) trees.Remove(t);
            }
            for (int i = felled.Count - 1; i >= 0; i--)
                if (Now - (i < felledTicks.Count ? felledTicks[i] : 0) > GenDate.TicksPerDay * 2)
                {
                    felled.RemoveAt(i);
                    if (i < felledTicks.Count) felledTicks.RemoveAt(i);
                }
        }

        // ---------------- Every hour ----------------

        public void Hourly()
        {
            if (phase == CampPhase.Over) return;
            if (!LordAlive)
            {
                Finish();
                return;
            }
            WatchMembers();
            KeepHerd();
            // The land kinds' hour: the harvest hands' supper, the watchers' shelter, a sale on its way (CampKindsLand.cs).
            LandHourly();
            // A band fated to come against them, a second party for their old site (CampRaid.cs).
            CrowdHour();
            if (phase == CampPhase.Coming)
            {
                // Lost on the way: they give up and go.
                if (Now - startTick > GenDate.TicksPerDay * 1.5f) Leave("lost");
                return;
            }
            if (LeavingTooLong())
            {
                SendOff();
                return;
            }
            if (!Settled) return;
            int day = GenDate.DaysPassed;
            if (day != dayKey) NewDay(day);
            // A part of a stack carried into their store on its own is theirs like the rest (CampStore.cs).
            KeepStores();
            Upkeep();
            KeepBrought();
            WatchRepair();
            WatchErrand();
            WatchCarries();
            WatchDead();
            if (phase == CampPhase.Building) CheckBuilt();
            else PlaceWaiting();
            // What they carry for their pieces under way goes down at their stash (CampGather.cs).
            BuildHourly();
            // What they add as they settle in, a day or so apart (CampGrow.cs).
            GrowHour();
            // The working day: their materials laid in, a garden on a long stay, what work is open beyond the land's (CampWorkday.cs).
            WorkdayHour();
            // The camp takes stock: its food, its hurt, the grove it thins; a trip now and then (CampMind.cs, CampTrips.cs).
            MindHour();
            WatchTrade();
            // Packing up in their last hours (CampPack.cs): no new events, and once it's done they set off. A real threat
            // still sends them at once (Ends), but not a band come against a camp far off (CampRaid.cs), nor a beast (CampHarm.cs).
            if (packingFor != null && (!CampHarm.RealThreatOn(map, faction) || CampRaids.OnlyBandsOn(map)))
            {
                WatchPacking();
                return;
            }
            if (Ends()) return;
            CheckTension();
            if (!Settled) return;
            // A quarrel come to blows at their fire, and the brawl watched until it's over (Harm/CampBrawls.cs).
            BrawlHour();
            if (!Settled) return;
            if (phase == CampPhase.Living && lastEventDay != day && GenLocalDate.HourOfDay(map) >= eventHour)
            {
                lastEventDay = day;
                // The stay's own shape first (CampStory.cs): the ask, the trouble; else the day's chance event.
                if (!StoryBeat()) DailyEvent();
            }
            StoryParting();
            Visitors();
            // The evening by their fire: a word between two of them (CampDay.cs).
            EveningTalk();
            // Travellers who came for something of the land's: their walk out to it, the news of far towns, a quarrel over a claim (CampSeekers.cs).
            SeekHourly();
            if (Rand.Chance(0.12f) && !kind.lines.NullOrEmpty())
            {
                var speaker = Here.Where(p => p.Awake() && !p.Downed).RandomElementWithFallback();
                if (speaker != null) Arrivals.Say(speaker, Bubble(speaker));
            }
        }

        /// <summary>A colonist came over to the camp in their free time: a chat with whoever is nearest.</summary>
        public void Visited(Pawn c)
        {
            if (c == null || !Settled) return;
            var m = Here.Where(x => x.Awake() && !x.Downed && !x.InMentalState).OrderBy(x => x.Position.DistanceToSquared(c.Position)).FirstOrDefault();
            try
            {
                if (m != null && c.interactions != null && Together.Can(c, m)) c.interactions.TryInteractWith(m, InteractionDefOf.Chitchat);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp visit", e);
            }
            Warm(c, 1);
            CouncilRecords.Add(c, CouncilRecords.CampEvenings);
        }

        public void Warm(Pawn colonist, int amount)
        {
            if (colonist == null || !colonist.IsColonist) return;
            warmth[colonist] = (warmth.TryGetValue(colonist, out int w) ? w : 0) + amount;
        }

        /// <summary>
        /// Colonists who come by the camp (out hunting or hauling, or just passing) stop and talk with whoever is about:
        /// the game's own chats, so friendships (and dislikes) form the usual way.
        /// </summary>
        private void Visitors()
        {
            var here = Here.Where(m => m.Awake() && !m.Downed && !m.InMentalState).ToList();
            if (here.Count == 0) return;
            foreach (var c in IncidentWorker_Happening.Colonists(map))
            {
                if (c.Drafted || c.Downed || c.InMentalState || !c.Awake() || c.interactions == null || !c.Position.InHorDistOf(FireCell, 14f)) continue;
                var m = here.Where(x => x.Position.InHorDistOf(c.Position, 8f) && Together.Can(c, x)).OrderBy(x => x.Position.DistanceToSquared(c.Position)).FirstOrDefault();
                if (m == null || !Rand.Chance(0.6f)) continue;
                try
                {
                    if (c.interactions.TryInteractWith(m, Rand.Chance(0.2f) ? InteractionDefOf.DeepTalk : InteractionDefOf.Chitchat)) Warm(c, 1);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp chat", e);
                }
            }
        }

        private void NewDay(int day)
        {
            dayKey = day;
            dayHunts = dayChops = 0;
            bendBoundary = false;
            // The day's work, by the kind's rates and callings and the hands they have (CampDayMath).
            RollDay();
            if (termBoundary)
            {
                huntsToday = Mathf.Min(huntsToday, 1);
                chopsToday = Mathf.Min(chopsToday, 2);
                minesToday = Mathf.Min(minesToday, 2);
                gathersToday = Mathf.Min(gathersToday, 2);
            }
            // Less felling as the grove by their camp thins (CampMind.cs).
            ThinFelling();
            eventHour = Rand.RangeInclusive(9, 18);
            if (holding) HoldingDay();
            else if (arrivedTick >= 0 && Now - arrivedTick > GenDate.TicksPerDay / 2)
            {
                // People who have camped here before settle in quicker.
                float t = kind.tensionPerDay * (Familiar ? CampStoryMath.FamiliarTension : 1f);
                if (Now > untilTick) t += 5f;
                // Colonists who like them ease things a little.
                int friends = 0;
                foreach (var c in IncidentWorker_Happening.Colonists(map))
                    if (Here.Any(m => c.relations != null && c.relations.OpinionOf(m) >= 20)) friends++;
                t -= Mathf.Min(friends, 3);
                AddTension(t);
                if (tension >= 60f) Crowded();
            }
            if (termFee && nextFeeTick > 0 && Now >= nextFeeTick) PayFee();
        }

        /// <summary>Colonists who don't like sharing the land say so.</summary>
        private void Crowded()
        {
            foreach (var c in IncidentWorker_Happening.Colonists(map))
            {
                var traits = c.story?.traits;
                bool minds = traits != null && (traits.HasTrait(TraitDefOf.Greedy) || traits.HasTrait(TraitDefOf.Jealous) || traits.HasTrait(TraitDefOf.Abrasive));
                if (minds || Rand.Chance(0.15f)) CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_Crowded);
            }
        }

        /// <summary>Their goods stay theirs (and out of the colony's hands); the fire is kept fed; a hut gets its roof.</summary>
        private void Upkeep()
        {
            var goods = Goods();
            foreach (var t in goods) if (!t.IsForbidden(Faction.OfPlayer)) t.SetForbidden(true, false);
            // Taken by the colony: their goods turning up in the colony's stockpiles.
            var seen = new HashSet<int>();
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToList())
            {
                if (!Owns(t)) continue;
                seen.Add(t.thingIDNumber);
                if (!t.Spawned || !StoreUtility.IsInAnyStorage(t) || t.Position.InHorDistOf(center, CampSite.CoreRadius + 6)) continue;
                Disown(t);
                timesTaken++;
                AddTension(8f);
                Note(Text("CC_Camp_Taken", null, null, t.stackCount, t.LabelNoCount), MessageTypeDefOf.NegativeEvent, Importance.Notable, t);
            }
            // Gone for good (used up, eaten, built into something): no longer tracked. What someone carries still counts.
            foreach (var p in Here)
                if (p.carryTracker?.CarriedThing != null) seen.Add(p.carryTracker.CarriedThing.thingIDNumber);
            foreach (var id in owned.Where(id => !seen.Contains(id)).ToList())
            {
                owned.Remove(id);
                OwnedSet.Remove(id);
            }
            // Fires and torches burn down: they refuel them with their wood by day (CampWorkday.KeepJob); only one burning
            // right down with nobody up to see to it keeps itself going here.
            foreach (var b in Buildings())
            {
                // Theirs as a group: the colony damaging the camp counts as an attack on them.
                if (b.GetLord() == null && LordAlive) lord.AddBuilding(b);
                var fuel = b.TryGetComp<CompRefuelable>();
                if (fuel == null || fuel.FuelPercentOfMax > CampWorkdayMath.BackstopBelow) continue;
                var wood = goods.FirstOrDefault(t => t.def == ThingDefOf.WoodLog);
                if (wood != null)
                {
                    int take = Mathf.Min(wood.stackCount, 5);
                    wood.SplitOff(take).Destroy();
                }
                fuel.Refuel(fuel.Props.fuelCapacity * 0.6f);
            }
            // A lean-to keeps its roof over their stash while its posts stand (CampGrow.cs).
            if (plans.Any(p => p.role == "post" && !p.dropped)) RoofLeanTo();
            // A hut or a tent gets its roof once its walls and door stand all round (a room the game counts as one).
            foreach (int room in CampSite.Rooms(plans).ToList())
            {
                // Its own walls, and those it shares with the next tent: every wall of the camp's shelters standing.
                var walls = plans.Where(p => p.role == "hut" || p.role == "door").ToList();
                if (walls.Count(p => p.room == room) < 7 || walls.Any(p => p.dropped || p.Built(map, faction) == null)) continue;
                foreach (var c in CampSite.HutInside(plans, room))
                    if (c.InBounds(map) && !c.Roofed(map)) map.roofGrid.SetRoof(c, RoofDefOf.RoofConstructed);
            }
            // Their store tent gets its roof once its walls and door stand: what lies in it keeps (CampStore.cs).
            if (packingFor == null && plans.Any(p => StoreTentRole(p.role) && !p.dropped)) RoofStoreTent();
        }

        private void WatchMembers()
        {
            bool hostile = faction == null || faction.HostileTo(Faction.OfPlayer);
            foreach (var p in members)
            {
                if (p == null) continue;
                if (p.Faction == Faction.OfPlayer && !joined.Contains(p))
                {
                    joined.Add(p);
                    willing.Remove(p);
                }
                if (p.IsPrisonerOfColony && !arrested.Contains(p))
                {
                    arrested.Add(p);
                    // One of them taken: the rest won't wait to be next.
                    if (!hostile && LordAlive && (phase == CampPhase.Building || phase == CampPhase.Living || phase == CampPhase.Coming))
                    {
                        AddTension(40f);
                        lord.ReceiveMemo(LordJob_Camp.MemoFlee);
                        // Gone now, not still camped for the rest of the hour (no talk of tension with a camp in flight).
                        Scattered();
                    }
                }
            }
            willing.RemoveAll(p => p == null || p.Dead || !Here.Contains(p));
            if (trader != null && (trader.Dead || !Here.Contains(trader))) trader = null;
            if (sick != null && (sick.Dead || !Here.Contains(sick))) sick = null;
            if (holding && Settled) HoldingLosses();
        }

        /// <summary>Silver changing hands at their trader: the colony traded with them.</summary>
        private void WatchTrade()
        {
            if (trader == null || trader.inventory == null) return;
            int silver = trader.inventory.innerContainer.TotalStackCountOfDef(ThingDefOf.Silver);
            if (traderSilver >= 0 && silver != traderSilver && lastTradeDay != dayKey)
            {
                lastTradeDay = dayKey;
                tradeDays++;
                AddTension(-6f);
                // Whoever did the trading is the colonist standing closest to their trader.
                Warm(map.mapPawns.FreeColonistsSpawned.Where(c => c.Position.InHorDistOf(trader.Position, 10f)).OrderBy(c => c.Position.DistanceToSquared(trader.Position)).FirstOrDefault(), 2);
                Note(Text("CC_Camp_Traded", trader), MessageTypeDefOf.PositiveEvent, Importance.Flavor, trader);
            }
            traderSilver = silver;
        }

        // ---------------- Arriving and building ----------------

        private void Arrived()
        {
            phase = CampPhase.Building;
            arrivedTick = Now;
            untilTick = Now + stayTicks;
            if (termLimit) untilTick = Mathf.Min(untilTick, Now + GenDate.TicksPerDay * 3);
            buildDeadline = Now + Mathf.RoundToInt(GenDate.TicksPerDay * 1.6f);
            dayKey = -1;
            Unpack();
            Note(Text("CC_Camp_Arrived"), MessageTypeDefOf.NeutralEvent, Importance.Notable, now: true);
            // At an old camp's site, what still stands is theirs again; only what is missing is built (CampGround.cs).
            CampGrounds.TakeOver(this);
            foreach (var p in plans.Where(p => !p.placed && !p.dropped)) PlaceBlueprint(p);
            // They found the old site they came for taken, and say so as they make camp here instead.
            if (!gaveWayAt.NullOrEmpty())
            {
                var speaker = leader != null && Here.Contains(leader) ? leader : Here.FirstOrDefault(p => !p.DevelopmentalStage.Juvenile());
                if (speaker != null) Arrivals.Say(speaker, CampGrounds.Says(this, "CC_CampGround_GaveWaySay", gaveWayAt));
            }
        }

        /// <summary>
        /// The materials they carried for their camp go down in their stash. What they carry for what they mean to add over
        /// their stay stays in their packs until they start on it (CampGrow.cs), and what is left over goes back in their
        /// packs once the camp stands (CampStore.cs, RepackJob).
        /// </summary>
        private void Unpack()
        {
            var needs = new HashSet<ThingDef>(plans.Where(p => !p.reuse).SelectMany(p => Costs(p)).Select(c => c.thingDef));
            foreach (var p in Here)
            {
                var inv = p.inventory?.innerContainer;
                if (inv == null) continue;
                foreach (var t in inv.ToList())
                {
                    if (!needs.Contains(t.def) || (p == trader && !p.inventory.NotForSale(t))) continue;
                    if (inv.TryDrop(t, stash, map, ThingPlaceMode.Near, out var dropped, null, AtStash) && dropped != null) Brought(dropped);
                }
            }
        }

        /// <summary>
        /// A spot at their stash for their goods: close to it, with nothing on it that isn't theirs (what's put down there
        /// becomes theirs, so it mustn't land on, or stack onto, anyone else's things), never in a doorway or on a piece of
        /// theirs still to be built.
        /// </summary>
        private bool AtStash(IntVec3 c) => c.InHorDistOf(stash, 3f) && !c.GetThingList(map).Any(t => t.def.category == ThingCategory.Item && !Owns(t)) && !NotForGoods().Contains(c);

        [Unsaved] private HashSet<IntVec3> notForGoods;
        [Unsaved] private int notForGoodsTick = -1;

        /// <summary>The cells round their stash nothing is set down on: their doors, and their pieces not yet built (looked at again every few seconds).</summary>
        private HashSet<IntVec3> NotForGoods()
        {
            if (notForGoods != null && Now - notForGoodsTick < 250) return notForGoods;
            notForGoodsTick = Now;
            notForGoods = new HashSet<IntVec3>();
            if (map == null) return notForGoods;
            foreach (var p in plans)
            {
                if (p.dropped || p.def == null || !p.cell.InHorDistOf(stash, 5f)) continue;
                bool door = p.role == "door" || p.role == "tentdoor" || p.role == "storedoor" || p.def.IsDoor;
                if (!door && p.Built(map, faction) != null) continue;
                foreach (var c in p.Rect) notForGoods.Add(c);
            }
            return notForGoods;
        }

        public static List<ThingDefCountClass> Costs(CampPlan p)
        {
            try
            {
                return p.def == null ? new List<ThingDefCountClass>() : CostListCalculator.CostListAdjusted(p.def, p.stuff, false) ?? new List<ThingDefCountClass>();
            }
            catch
            {
                return new List<ThingDefCountClass>();
            }
        }

        /// <summary>
        /// A blueprint set down where the plan has it, as a player's builders would: over grass, bushes, trees and chunks
        /// (cleared as they build); plain rock, or a plant no building goes over, cleared first (the plan waits); given up
        /// only for what may never be touched (the colony's, an ore, water, someone else's building).
        /// </summary>
        private void PlaceBlueprint(CampPlan p)
        {
            try
            {
                var worst = CellFate.Free;
                foreach (var c in p.Rect)
                {
                    var f = CampSite.FateAt(map, c, this);
                    if (f > worst) worst = f;
                }
                if (worst == CellFate.Never)
                {
                    p.dropped = true;
                    p.waiting = false;
                    return;
                }
                // A one-cell piece whose place to stand is blocked (a fire whose cooking spot is under a tree): turned to
                // another side, as a player's builder would place it.
                if (worst != CellFate.Mine && p.def.rotatable && p.def.size.x == 1 && p.def.size.z == 1 && !GenConstruct.CanPlaceBlueprintAt(p.def, p.cell, p.rot, map, false, null, null, p.stuff).Accepted)
                    foreach (var rot in new[] { p.rot.Rotated(RotationDirection.Clockwise), p.rot.Opposite, p.rot.Rotated(RotationDirection.Counterclockwise) })
                        if (GenConstruct.CanPlaceBlueprintAt(p.def, p.cell, rot, map, false, null, null, p.stuff).Accepted)
                        {
                            p.rot = rot;
                            break;
                        }
                if (worst == CellFate.Mine || !GenConstruct.CanPlaceBlueprintAt(p.def, p.cell, p.rot, map, false, null, null, p.stuff).Accepted)
                {
                    // Rock to mine, or a tree no building can go over: cleared first. Anything else in the way is no cause to wait.
                    if (worst == CellFate.Mine || worst == CellFate.Fell) p.waiting = true;
                    else p.dropped = true;
                    return;
                }
                GenConstruct.PlaceBlueprintForBuild(p.def, p.cell, map, p.rot, faction, p.stuff);
                p.placed = true;
                p.waiting = false;
            }
            catch (Exception e)
            {
                // Another mod's placement rules can fail off the map being viewed: that building is simply left out.
                CouncilLog.WarnOnce("camp blueprint for " + p.def?.defName + " left out: " + e.Message);
                p.dropped = true;
            }
        }

        /// <summary>Plans whose ground has been cleared since (rock mined, a tree felled): their blueprints go down now.</summary>
        public void PlaceWaiting()
        {
            if (!Settled) return;
            foreach (var p in plans.Where(x => x.waiting && !x.placed && !x.dropped).ToList())
                if (p.Rect.All(c => c.InBounds(map) && c.GetFirstMineable(map) == null && !(c.GetPlant(map)?.def.plant?.IsTree ?? false))) PlaceBlueprint(p);
        }

        /// <summary>The thing in the way of a plan that waits for its ground: plain rock to mine, a tree to fell.</summary>
        public Thing Blocking(CampPlan p)
        {
            foreach (var c in p.Rect)
            {
                if (!c.InBounds(map)) continue;
                var rock = c.GetFirstMineable(map);
                if (rock != null) return CampTake.PlainRock(rock.def) ? rock : null;
                var plant = c.GetPlant(map);
                if (plant != null && plant.def.plant.IsTree) return CampTake.May(plant, this) ? plant : null;
            }
            return null;
        }

        /// <summary>All built (or given up on): the camp is up. Past the deadline, what isn't up is given up.</summary>
        private void CheckBuilt()
        {
            PlaceWaiting();
            var left = Unfinished();
            if ((left.Count > 0 || plans.Any(p => p.waiting && !p.dropped)) && Now < buildDeadline) return;
            foreach (var p in plans.Where(p => p.waiting && !p.placed)) p.dropped = true;
            foreach (var t in left)
            {
                if (t is Frame f && f.resourceContainer != null) f.resourceContainer.TryDropAll(stash, map, ThingPlaceMode.Near, (thing, n) => Brought(thing), AtStash);
                if (!t.Destroyed) t.Destroy(DestroyMode.Vanish);
            }
            foreach (var p in plans.Where(p => p.placed && p.Built(map, faction) == null)) p.dropped = true;
            phase = CampPhase.Living;
            builtTick = Now;
            // What they put out once the camp stands: bales by the beasts, a woodpile by the door (CampLook.cs).
            PutOut();
            Note(Pick(kind.settled) ?? Text("CC_Camp_Built"), MessageTypeDefOf.NeutralEvent, Importance.Notable);
        }

        // ---------------- The day's event ----------------

        private void DailyEvent()
        {
            // Bent terms come first: the colony should hear about those.
            if (AnyTerms && Rand.Chance(kind.breakTerms * (0.5f + tension / 100f)) && BendTerms()) return;
            // Something they'd ask of the colony (a request by letter, CampRequests.cs), when their kind has one.
            if (tension < 55f && Rand.Chance(RequestChance) && TryRequest()) return;
            if (tension < 45f && Rand.Chance(kind.helpChance) && Help()) return;
            if (tension < 40f && DaysHere >= 2f && Now - lastJoinAskTick > GenDate.TicksPerDay * 3 && Rand.Chance(kind.joinChance)) AskToJoin();
        }

        private bool BendTerms()
        {
            var options = new List<string>();
            if (termBoundary) options.Add("boundary");
            if (termShare && kills.Count + animalsHunted > 0) options.Add("share");
            if (termFee && !feeLate) options.Add("fee");
            if (options.Count == 0) return false;
            string which = options.RandomElement();
            switch (which)
            {
                case "boundary": bendBoundary = true; break;
                case "share": skipShare = true; break;
                case "fee": feeLate = true; break;
            }
            Ask("broken", Text("CC_Camp_BrokenTitle"), Text("CC_Camp_Broken_" + which));
            return true;
        }

        private void AskToJoin()
        {
            var here = Here;
            var who = willing.Where(p => here.Contains(p) && !p.DevelopmentalStage.Juvenile() && p != trader).RandomElementWithFallback();
            // Someone camping alone (a hermit) may come to ask for themselves.
            if (who == null && here.Count == 1 && here[0] != trader && !here[0].DevelopmentalStage.Juvenile()) who = here[0];
            if (who == null) return;
            lastJoinAskTick = Now;
            string text = Pick(kind.joinTexts, who) ?? Text("CC_Camp_JoinText", who);
            Ask("join", Text("CC_Camp_JoinTitle", who), text, who);
        }

        /// <summary>A good turn for the colony, of a kind this camp does. False if none came about today.</summary>
        private bool Help()
        {
            foreach (var h in kind.help.InRandomOrder())
            {
                bool done;
                try
                {
                    done = DoHelp(h);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp help " + h, e);
                    done = false;
                }
                if (!done) continue;
                helps++;
                AddTension(-3f);
                return true;
            }
            return false;
        }

        private bool DoHelp(string h)
        {
            var colonists = IncidentWorker_Happening.Colonists(map);
            switch (h)
            {
                case "meat":
                {
                    var meat = Goods().Where(t => t.def.IsMeat).ToList();
                    int total = meat.Sum(t => t.stackCount);
                    if (total < 20) return false;
                    int give = Mathf.Max(10, total * 2 / 5);
                    int given = GiveAway(meat, give);
                    if (given <= 0) return false;
                    Tell(Text("CC_Camp_HelpTitle"), HelpText("meat", null, null, given), LetterDefOf.PositiveEvent, false);
                    foreach (var c in colonists) CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_Helped);
                    return true;
                }
                case "wood":
                {
                    var wood = Goods().Where(t => t.def == ThingDefOf.WoodLog).ToList();
                    if (wood.Sum(t => t.stackCount) < 40) return false;
                    int given = GiveAway(wood, Rand.RangeInclusive(25, 40));
                    if (given <= 0) return false;
                    Tell(Text("CC_Camp_HelpTitle"), HelpText("wood", null, null, given, ThingDefOf.WoodLog.label), LetterDefOf.PositiveEvent, false);
                    return true;
                }
                case "medicine":
                    // Their healer goes out gathering herbs at dawn and carries them over to the camp's edge (CampCarry.cs);
                    // the colony hears of it when they're set down.
                    return StartHerbs("medicine");
                case "mend":
                {
                    // Their best hand walks over to a colonist whose clothes or gear are worn and mends them at their side
                    // (an errand, CampRequests.cs); the colony hears of it once it's done.
                    if (ErrandSet) return false;
                    var mender = ErrandPeople("crafter", 1).FirstOrDefault();
                    if (mender == null) return false;
                    foreach (var c in colonists.InRandomOrder())
                    {
                        if (WornGear(c) == null || !c.Spawned || c.Downed || !c.Awake() || c.InBed() || !mender.CanReach(c, PathEndMode.Touch, Danger.Some)) continue;
                        var errand = new DilemmaEffect_CampComes
                        {
                            to = "A", who = "crafter", count = 1, doing = "mendgear", hours = new FloatRange(1f, 1.5f), when = new IntRange(8, 19)
                        };
                        return StartErrand(errand, c);
                    }
                    return false;
                }
                default:
                    // The newer kinds' good turns: healing, a show, a blessing, a survey (CampKinds.cs).
                    return MoreHelp(h);
            }
        }

        /// <summary>The most worn of a colonist's clothes and gear (below 70%), or null.</summary>
        public static Thing WornGear(Pawn c)
        {
            if (c == null) return null;
            var gear = new List<Thing>();
            if (c.apparel != null) gear.AddRange(c.apparel.WornApparel.Cast<Thing>());
            if (c.equipment?.Primary != null) gear.Add(c.equipment.Primary);
            return gear.Where(t => t.def.useHitPoints && t.HitPoints < t.MaxHitPoints * 0.7f).OrderBy(t => t.HitPoints / (float)t.MaxHitPoints).FirstOrDefault();
        }

        /// <summary>Leaves some of their goods at the spot nearest the colony, for the colony to take. Returns how many.</summary>
        private int GiveAway(List<Thing> from, int count)
        {
            int given = 0;
            foreach (var t in from)
            {
                if (given >= count) break;
                int n = Mathf.Min(count - given, t.stackCount);
                var part = t.SplitOff(n);
                if (part.Spawned) part.DeSpawn();
                Disown(part);
                if (GenPlace.TryPlaceThing(part, share, map, ThingPlaceMode.Near, out var placed))
                {
                    placed?.SetForbidden(false, false);
                    given += n;
                }
            }
            return given;
        }

        private void PayFee()
        {
            nextFeeTick = Now + GenDate.TicksPerDay * 5;
            if (feeLate)
            {
                feeLate = false;
                return;
            }
            var silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = fee;
            // From their trader's purse when they have one; otherwise from their own.
            if (trader != null && trader.inventory != null)
            {
                int have = trader.inventory.innerContainer.TotalStackCountOfDef(ThingDefOf.Silver);
                if (have >= fee)
                {
                    trader.inventory.RemoveCount(ThingDefOf.Silver, fee);
                    traderSilver = -1;
                }
            }
            if (GenPlace.TryPlaceThing(silver, share, map, ThingPlaceMode.Near, out var placed))
            {
                placed?.SetForbidden(false, false);
                Note(Text("CC_Camp_FeePaid", null, null, fee), MessageTypeDefOf.PositiveEvent, Importance.Notable, placed);
            }
        }

        // ---------------- The camp's work (called by their jobs) ----------------

        /// <summary>The cook is done at the fire: meals for everyone, from their meat first, then from what they brought.</summary>
        public void Cooked(Pawn cook)
        {
            var here = Here;
            int wanted = 0;
            foreach (var p in here) wanted += Mathf.Max(0, 2 - MealsOf(p));
            if (wanted <= 0) return;
            int made = 0;
            // Raw food in their stash: half a meal's worth of nutrition each, as in the colony's own kitchens.
            foreach (var t in Goods().Where(IsRawFood).ToList())
            {
                if (made >= wanted) break;
                float per = t.GetStatValue(StatDefOf.Nutrition);
                if (per <= 0f) continue;
                int perMeal = Mathf.Max(1, Mathf.CeilToInt(0.5f / per));
                while (made < wanted && t.stackCount >= perMeal && !t.Destroyed)
                {
                    t.SplitOff(perMeal).Destroy();
                    made++;
                }
            }
            int fromStores = Mathf.Min(wanted - made, provisions);
            provisions -= fromStores;
            made += fromStores;
            foreach (var p in here.OrderBy(MealsOf))
            {
                while (made > 0 && MealsOf(p) < 2)
                {
                    var meal = ThingMaker.MakeThing(ThingDefOf.MealSimple);
                    p.inventory.TryAddItemNotForSale(meal);
                    made--;
                }
            }
        }

        public static bool IsRawFood(Thing t)
        {
            var ing = t.def.ingestible;
            return ing != null && !t.def.IsCorpse && t.def.IsNutritionGivingIngestible && ing.HumanEdible
                   && (ing.preferability == FoodPreferability.RawBad || ing.preferability == FoodPreferability.RawTasty);
        }

        /// <summary>A meal they carry for themselves (not their trader's stock, not a drink or a treat).</summary>
        public static bool IsMeal(Pawn p, Thing t)
        {
            var ing = t.def.ingestible;
            return ing != null && t.def.IsNutritionGivingIngestible && !t.def.IsDrug && ing.HumanEdible && ing.preferability >= FoodPreferability.MealAwful
                   && (p.trader?.traderKind == null || p.inventory.NotForSale(t));
        }

        public static int MealsOf(Pawn p) => p?.inventory?.innerContainer?.Where(t => IsMeal(p, t)).Sum(t => t.stackCount) ?? 0;

        /// <summary>A body they brought in, butchered: the meat and hide go in their stash (a share to the colony, if agreed).</summary>
        public void Butchered(Pawn butcher, Corpse corpse)
        {
            if (corpse == null || corpse.Destroyed) return;
            var products = corpse.ButcherProducts(butcher, 0.85f).ToList();
            corpse.Destroy();
            int shared = 0;
            foreach (var t in products)
            {
                bool share_ = termShare && !skipShare && t.def.IsMeat;
                if (share_)
                {
                    int give = t.stackCount / 3;
                    if (give > 0)
                    {
                        var part = t.SplitOff(give);
                        if (GenPlace.TryPlaceThing(part, share, map, ThingPlaceMode.Near, out var placed))
                        {
                            placed?.SetForbidden(false, false);
                            shared += give;
                        }
                    }
                }
                if (GenPlace.TryPlaceThing(t, stash, map, ThingPlaceMode.Near, out var put, null, AtStash)) Own(put);
            }
            skipShare = false;
            beastsDressed++;
            SayMoment(butcher, "butcher", 0.5f);
            if (shared > 0) Note(Text("CC_Camp_Shared", null, null, shared), MessageTypeDefOf.PositiveEvent, Importance.Notable);
        }

        /// <summary>Their healer tended a colonist lying hurt nearby.</summary>
        public void Tended(Pawn healer, Pawn patient)
        {
// together: the camp healer's tend job, at the patient's side (CampWork).
            helps++;
            AddTension(-4f);
            Warm(patient, 3);
            Note(Text("CC_Camp_Tended", healer, patient), MessageTypeDefOf.PositiveEvent, Importance.Notable, patient);
            CouncilGameComponent.GiveThought(patient, CampDefOf.Council_Camp_Helped, healer);
        }

        /// <summary>
        /// A prospector's day at the diggings: now and then something worth having, a precious metal or stone of the game's
        /// or the player's mods (Things/ThingRoles.cs) by the camp people's ways, worth 15 to 45 silver.
        /// </summary>
        public void Prospected(Pawn p)
        {
            AddTension(0.5f);
            if (!Rand.Chance(0.3f)) return;
            var what = ThingRoles.From(ThingRole.Precious, faction) ?? ThingDefOf.Silver;
            int n = Mathf.Min(what.stackLimit, ThingRoles.CountFor(Rand.RangeInclusive(15, 45), what, 2));
            var found = ThingMaker.MakeThing(what);
            found.stackCount = n;
            // Their trader has it to sell; otherwise it goes in their stash.
            if (trader != null && trader.inventory != null && Here.Contains(trader) && trader.inventory.innerContainer.TryAdd(found))
            {
                traderSilver = trader.inventory.innerContainer.TotalStackCountOfDef(ThingDefOf.Silver);
            }
            else if (GenPlace.TryPlaceThing(found, stash, map, ThingPlaceMode.Near, out var put, null, AtStash)) Own(put);
            Note(Text("CC_Camp_Found", p, null, n, what.label), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
        }

        // ---------------- Endings ----------------

        /// <summary>Whether something sends them on their way now (raid, weather, hunger, crowding, time).</summary>
        private bool Ends()
        {
            // A band come against them: once it moves on them, or they stand guard, the fight decides (CampRaid.cs).
            var band = CampRaids.Against(this);
            if (band != null && (band.Moving || guarding)) return true;
            // Only a real attack is a reason to go (CampHarmMath): raiders, a people at war with theirs, the colony. A beast
            // taking revenge for a hunt, a manhunter, a predator, an insect or a wild man is fought off by their fire (Fend).
            bool danger = CampHarm.RealThreatOn(map, faction);
            if (danger)
            {
                // Neighbours settled for good keep to their huts and hope; what they lose is counted after (Holding.cs).
                if (holding) return false;
                // The only danger is a band come against a camp: their own (gathering, or beaten and going, CampRaid.cs
                // watches it), or another camp's far off: they keep their wits about them.
                if (CampRaids.OnlyBandsOn(map) && (CampRaids.Of(this) != null || !EnemyNear(BandWary))) return false;
                // A war party takes up arms again, as does a camp asked to stand guard, and a people allied to the colony
                // fights beside it; enemies come at their own camp, those of them with weapons defend it. Anyone else wants
                // no part in the colony's fight.
                bool ally = faction != null && !faction.IsPlayer && faction.PlayerRelationKind == FactionRelationKind.Ally;
                bool defend = !kind.fights && !guards && !ally && EnemyNear(DefendRadius) && Here.Any(p => !p.Downed && !p.DevelopmentalStage.Juvenile() && p.equipment?.Primary != null && !p.WorkTagIsDisabled(WorkTags.Violent));
                // A raid for the brave: a brave one among them stands with the colony rather than leave (NpcGiveTake.cs).
                bool brave = !kind.fights && !guards && !ally && !defend && !fighting && phase == CampPhase.Living && BraveStands();
                defend |= brave;
                if (kind.fights || guards || ally || defend || fighting)
                {
                    if (!fighting && LordAlive)
                    {
                        fighting = true;
                        packingFor = null;
                        lord.ReceiveMemo(LordJob_Camp.MemoFight);
                        string key = kind.fights || guards ? "CC_WarCamp_Again" : ally ? "CC_Camp_FightAlly" : brave ? "CC_GiveTake_BraveStand" : "CC_Camp_FightDefend";
                        Note(Text(key), MessageTypeDefOf.NeutralEvent, Importance.Notable, now: true);
                    }
                    return false;
                }
                Leave("raid", true);
                return true;
            }
            if (fighting && !danger) fighting = false;
            if (BadWeather() && (!holding || CampWeather.Hazard(map) != null))
            {
                // Settled neighbours have shelter against the weather; only poisoned air or a sky on fire drives them off.
                Leave("weather");
                return true;
            }
            if ((map.areaManager.Home?[center] ?? false) || map.listerBuildings.allBuildingsColonist.Any(b => b.Position.InHorDistOf(center, 5f)))
            {
                Leave("crowded");
                return true;
            }
            var here = Here;
            if (here.Count == 0)
            {
                Finish();
                return true;
            }
            // No way back to their camp for any of them (walled off, flooded): they give up on it.
            if (here.All(p => !p.CanReach(center, PathEndMode.Touch, Danger.Deadly))) stuckHours++;
            else stuckHours = 0;
            if (stuckHours >= 3)
            {
                Leave("lost");
                return true;
            }
            if (provisions <= 0 && here.All(p => MealsOf(p) == 0) && mealsLying == 0 && !Goods().Any(IsRawFood) && kills.Count == 0
                && here.Any(p => p.needs?.food != null && p.needs.food.CurLevelPercentage < 0.2f))
            {
                Leave("hunger");
                return true;
            }
            if (Now >= untilTick && phase == CampPhase.Living)
            {
                if (!extendAsked && !extended && !asked && !termLimit && tension < 50f && Rand.Chance(kind.extendChance))
                {
                    extendAsked = true;
                    Ask("overstay", Text("CC_Camp_OverstayTitle"), Text("CC_Camp_Overstay"), null, 0.5f);
                    return false;
                }
                // Waiting on the colony's answer to that.
                if (extendAsked && !extended && Find.LetterStack.LettersListForReading.Any(l => l is ChoiceLetter_Camp c && c.campId == id && c.what == "overstay" && !c.resolved)) return false;
                // A last walk first, if their kind takes one: the healer's round, a gift carried to the colony's gate.
                if (FarewellWalking()) return false;
                Leave("time");
                return true;
            }
            return false;
        }

        /// <summary>Enemies come this near their camp: they defend it rather than run through them.</summary>
        public const float DefendRadius = 22f;

        /// <summary>A band come against another camp this near theirs: they go rather than be caught in it.</summary>
        public const float BandWary = 40f;

        /// <summary>
        /// Any real attacker hostile to the colony (and so to them, at peace with it) up and about within <paramref name="radius"/>
        /// of their fire: raiders, not a beast (CampHarmMath).
        /// </summary>
        private bool EnemyNear(float radius)
        {
            foreach (var p in map.mapPawns.AllPawnsSpawned)
                if (!p.Downed && !p.Dead && p.HostileTo(Faction.OfPlayer) && p.Position.InHorDistOf(center, radius) && (faction == null || p.HostileTo(faction))
                    && CampHarmMath.RealAttack(CampHarm.ByOf(p, faction))) return true;
            return false;
        }

        private bool BadWeather()
        {
            float temp = map.mapTemperature.OutdoorTemp;
            // Winter folk wait out the cold as long as it doesn't hurt most of them (CampKindDef.winter).
            if (CampWeatherMath.TooExtremeToStay(temp, kind?.winter ?? false) || CampWeather.Hazard(map) != null) return true;
            // Weather that would start to hurt most of them, dressed as they are (CampWeatherMath).
            var here = Here;
            int exposed = 0;
            foreach (var p in here)
            {
                var comfy = GenTemperature.ComfortableTemperatureRange(p);
                if (CampWeatherMath.Exposed(temp, comfy.min, comfy.max)) exposed++;
            }
            return CampWeatherMath.PackUp(exposed, here.Count);
        }

        /// <summary>They go: packed up and walking out (or hurrying, with a raid about).</summary>
        public void Leave(string reason, bool fast = false)
        {
            if (phase == CampPhase.Leaving || phase == CampPhase.Over || phase == CampPhase.Fighting) return;
            // In their own time they pack first, on the map, in their last hours (CampPack.cs); in haste for an hour, taking
            // their goods; in flight they just go, snatching up what is at hand (CampPackMath.HasteOf).
            var haste = CampPackMath.HasteOf(reason, fast, fast && reason == "raid" && EnemyNear(CampPackMath.FlightRadius));
            if (haste != CampHaste.Flight && !packed)
            {
                if (packingFor != null)
                {
                    if (haste == CampHaste.Orderly) return;
                    // Packing already and now in a hurry (raiders about as they pack at the end of their stay): an hour at most.
                    HurryPacking(reason);
                    if (!PackingOver()) return;
                }
                else if (StartPacking(reason, haste)) return;
            }
            packingFor = null;
            bool wasSettled = Settled;
            phase = CampPhase.Leaving;
            ending = reason;
            leftTick = Now;
            // What was still on its way to the colony is let go, and what the colony paid for set out at the camp's edge.
            LetGoAll();
            // Beds lent for the night given back, the wrecked craft left behind (CampKindsLand.cs).
            LandLeaving();
            // A day's stall at the gate is packed up first.
            PackWares();
            if (LordAlive) lord.ReceiveMemo(fast ? LordJob_Camp.MemoFlee : LordJob_Camp.MemoLeave);
            // People who might come back are held in the world from here (CampMemory.cs).
            try
            {
                CampReturns.Keep(this);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp kept", e);
            }
            try
            {
                if (wasSettled) PackUp(!fast && CampPackMath.Orderly(reason), haste);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp packing", e);
            }
            // Going in their own time, they take their dead with them (a war party's fallen).
            if (!fast)
            {
                try
                {
                    CarryDeadHome();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp dead carried home", e);
                }
            }
            TellEnding();
        }

        /// <summary>How many of their dead they took up to carry home when they went.</summary>
        [Unsaved] private int deadCarried;

        /// <summary>Their own people lying dead on the map (a war party's fallen), carried off by those leaving.</summary>
        private void CarryDeadHome()
        {
            if (map != null && faction != null && !faction.IsPlayer) deadCarried += CarryDead(map, faction, Here, center);
        }

        /// <summary>
        /// The dead of a people lying on the map are taken up by those of them leaving now, one by each who can carry
        /// (the nearest first to <paramref name="near"/>), and carried off the map with them. The colony's graves keep the
        /// ones it buried already. Returns how many were taken up.
        /// </summary>
        public static int CarryDead(Map map, Faction f, IEnumerable<Pawn> people, IntVec3 near)
        {
            if (map == null || f == null || f.IsPlayer || people == null) return 0;
            var bearers = people.Where(p => p != null && p.Spawned && p.Map == map && !p.Dead && !p.Downed && !p.DevelopmentalStage.Juvenile() && !p.InMentalState
                                            && p.carryTracker?.CarriedThing == null && !p.WorkTagIsDisabled(WorkTags.Hauling)).ToList();
            if (bearers.Count == 0) return 0;
            var dead = map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>()
                .Where(c => c.Spawned && c.InnerPawn != null && c.InnerPawn.Faction == f && c.InnerPawn.RaceProps.Humanlike)
                .OrderBy(c => near.IsValid ? c.Position.DistanceToSquared(near) : 0).ToList();
            int taken = 0;
            foreach (var corpse in dead)
            {
                var bearer = bearers.Where(p => p.CanReserveAndReach(corpse, PathEndMode.ClosestTouch, Danger.Some)).OrderBy(p => p.Position.DistanceToSquared(corpse.Position)).FirstOrDefault();
                if (bearer == null) continue;
                if (!RCellFinder.TryFindBestExitSpot(bearer, out var exit)) continue;
                var job = JobMaker.MakeJob(CampDefOf.Council_CampCarryHome, corpse, exit);
                job.count = 1;
                bearer.jobs.StartJob(job, JobCondition.InterruptForced);
                bearers.Remove(bearer);
                if (bearer.CurJob == job) taken++;
                if (bearers.Count == 0) break;
            }
            return taken;
        }

        /// <summary>
        /// Going: half-built things are taken down; what they packed in their last hours is in their packs, and the rest
        /// stands where it is, nobody's (CampPack.cs: their kind may take its own down or hand it to its employer); what the
        /// stay leaves behind is set out; their goods go with them, in flight only what those at their fire can snatch up.
        /// </summary>
        private void PackUp(bool orderly, CampHaste haste)
        {
            foreach (var t in Unfinished())
            {
                // What was put into a half-built piece goes back to their stash, to be packed with the rest (CampGather.cs).
                if (t is Frame f && f.resourceContainer != null && stash.IsValid) f.resourceContainer.TryDropAll(stash, map, ThingPlaceMode.Near, (thing, n) => Own(thing), AtStash);
                if (!t.Destroyed) t.Destroy(DestroyMode.Vanish);
            }
            // Where the fire and their day's work stood, for what they leave there at the end of their stay.
            var fire = FireCell;
            var taskSpot = kind.taskAt != null ? plans.FirstOrDefault(p => p.role == kind.taskAt && !p.dropped)?.cell ?? IntVec3.Invalid : IntVec3.Invalid;
            LeaveStanding(orderly, fire);
            Leftovers(orderly, fire);
            if (!orderly)
            {
                // In haste or flight their goods still go with them, as many as they can carry (the player, 5 December 2026:
                // "most of the time they have probably some time to just take their things that they would also take
                // otherwise"); in flight only those at their fire get to them. What nobody carries stays, anyone's.
                TakeGoods(Bearers(haste == CampHaste.Flight));
                return;
            }
            // What they can't take is left for the colony (the hermit's woodpile, with the hut); the rest is shared out among
            // their packs and their pack animals by what each can carry, what they need first; what doesn't fit stays for anyone.
            LeaveGoods();
            TakeGoods(Bearers(false));
            // At the end of their stay, what they leave at the camp: a ring of seeds round the old fire, a backdrop on the stage.
            if (ending == "time") LeaveGifts(fire, taskSpot);
        }

        /// <summary>
        /// Who carries the camp's goods away: those of them up and about and their pack animals; in flight only those near
        /// their fire who can get to it (<see cref="CampPackMath.Snatches"/>).
        /// </summary>
        private List<Pawn> Bearers(bool flight)
        {
            var list = Here.Where(p => p.inventory != null).ToList();
            if (LordAlive) list.AddRange(lord.ownedPawns.Where(a => a != null && !a.Dead && a.Spawned && a.Map == map && a.RaceProps.packAnimal && a.inventory != null));
            return list.Distinct().Where(p => !p.Downed && (!flight || CampPackMath.Snatches(!p.InMentalState, p.Position.DistanceTo(center), p.CanReach(center, PathEndMode.Touch, Danger.Deadly))))
                .ToList();
        }

        /// <summary>What they couldn't carry as they went, in words, for the leaving message; not saved, the message goes the same hour.</summary>
        [Unsaved] private string leftUncarried;

        /// <summary>
        /// Their goods at the camp into their packs as they go (<see cref="CampDayMath.TakeFirst"/>): each stack, food and
        /// medicine first and then what is worth most for its weight, to whoever can carry the most of it, split where one
        /// can carry only part; what nobody can carry stays where it lies, no longer theirs and free to take. A person's own
        /// things stay in their own pack as they were.
        /// </summary>
        private void TakeGoods(List<Pawn> carriers)
        {
            leftUncarried = null;
            var left = new List<string>();
            float ValuePerKilo(Thing t)
            {
                float mass = t.GetStatValue(StatDefOf.Mass);
                return mass > 0.001f ? t.MarketValue / mass : 999f;
            }
            foreach (var t in Goods().OrderByDescending(x => CampDayMath.TakeFirst(x.def.IsNutritionGivingIngestible && !(x is Corpse), x.def.IsMedicine, ValuePerKilo(x))).ToList())
            {
                Disown(t);
                if (t.Destroyed) continue;
                float each = Mathf.Max(0f, t.GetStatValue(StatDefOf.Mass));
                while (!t.Destroyed && t.stackCount > 0 && carriers.Count > 0)
                {
                    var carrier = carriers.OrderByDescending(MassUtility.FreeSpace).First();
                    float free = MassUtility.FreeSpace(carrier);
                    int n = each <= 0.001f ? t.stackCount : Mathf.Min(t.stackCount, Mathf.FloorToInt(free / each));
                    if (n <= 0) break;
                    var part = n >= t.stackCount ? t : t.SplitOff(n);
                    if (part.Spawned) part.DeSpawn();
                    if (!carrier.inventory.innerContainer.TryAdd(part))
                    {
                        // No room after all: put back where it was taken from, for anyone.
                        if (!part.Destroyed && stash.IsValid) GenPlace.TryPlaceThing(part, stash, map, ThingPlaceMode.Near);
                        break;
                    }
                    if (part == t) break;
                }
                if (t.Destroyed || !t.Spawned || t.ParentHolder is Pawn_InventoryTracker) continue;
                t.SetForbidden(false, false);
                string label = t.LabelNoCount;
                if (!left.Contains(label)) left.Add(label);
            }
            if (left.Count > 0) leftUncarried = TextUtil.JoinAnd(left.Take(4).ToList());
        }

        /// <summary>Half a day after they set off (or broke out of a fight), whoever is still here is stuck: walled in, or lost.</summary>
        private bool LeavingTooLong()
        {
            int limit = GenDate.TicksPerDay / 2;
            if (phase == CampPhase.Leaving) return leftTick >= 0 && Now - leftTick > limit;
            if (phase == CampPhase.Fighting) return lord.CurLordToil is LordToil_ExitMapAndDefendSelf && lord.ticksInToil > limit;
            return false;
        }

        /// <summary>
        /// Too long on the way out: the game's own leaving takes over for those who can still find a way off the map (the
        /// hurt go with them once they can walk), and anyone with no way out at all slips away. The books close.
        /// </summary>
        private void SendOff()
        {
            var walkers = new List<Pawn>();
            // Their animals go with them (and any beast bought from the colony).
            foreach (var p in Here.Concat(lord.ownedPawns.Where(x => x?.RaceProps != null && !x.RaceProps.Humanlike)).Distinct().ToList())
            {
                try
                {
                    lord.RemovePawn(p);
                    if (p.Downed || p.CanReachMapEdge()) walkers.Add(p);
                    else p.ExitMap(false, Rot4.Invalid);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp send-off", e);
                }
            }
            // Their group, empty now, is ended with the camp's books (Finish).
            if (walkers.Count > 0) LordMaker.MakeNewLord(faction ?? walkers[0].Faction, new LordJob_ExitMapBest(LocomotionUrgency.Jog, false, true), map, walkers);
            Finish();
        }

        /// <summary>The colony attacked them while at peace, or arrested one of them: they scattered.</summary>
        private void Scattered()
        {
            phase = CampPhase.Leaving;
            bool arrest = arrested.Count > 0 || map.mapPawns.FreeColonistsSpawned.Any(c => c.CurJobDef == JobDefOf.Arrest && c.CurJob.targetA.Thing is Pawn t && members.Contains(t));
            ending ??= arrest ? "arrest" : "harmed";
            leftTick = Now;
            SendHerdOff();
            // Those at their fire snatch up what they can carry as they run; the rest is left for anyone.
            TakeGoods(Bearers(true));
            foreach (var t in Unfinished())
                if (!t.Destroyed) t.Destroy(DestroyMode.Vanish);
            TellEnding();
        }

        /// <summary>At war with the colony now (the game's own goodwill): they hold their camp.</summary>
        private void Fighting()
        {
            phase = CampPhase.Fighting;
            ending = "fight";
            // Their animals are walked off first: they never fight anyone.
            SendHerdOff();
            foreach (var t in Unfinished())
                if (!t.Destroyed) t.Destroy(DestroyMode.Vanish);
            Tell(Text("CC_Camp_FightTitle"), Text("CC_Camp_Fight"), LetterDefOf.ThreatSmall, true, leader);
        }

        /// <summary>Their goods are left behind for anyone to take.</summary>
        private void AbandonGoods()
        {
            foreach (var t in Goods())
            {
                t.SetForbidden(false, false);
                Disown(t);
            }
        }

        /// <summary>The group is gone from the map: the books are closed.</summary>
        public void Finish()
        {
            if (phase == CampPhase.Over) return;
            if (map == null || !Find.Maps.Contains(map) || !Homes.IsHome(map))
            {
                // The map itself is gone, or no longer the colony's (abandoned, handed over): nothing to tell.
                phase = CampPhase.Over;
                if (LordAlive) Lords.EndIfEmpty(lord);
                CampTracker.Instance?.Ended(this);
                return;
            }
            if (phase == CampPhase.Fighting) AbandonGoods();
            bool allJoined = false;
            if (ending == null)
            {
                ending = "empty";
                // Everyone left joined the colony: the camp and its goods are the colony's now.
                if (joined.Count > 0 && map != null && Find.Maps.Contains(map))
                {
                    allJoined = true;
                    foreach (var b in Buildings())
                        if (!b.Destroyed) b.SetFaction(Faction.OfPlayer);
                    AbandonGoods();
                }
            }
            // Animals of theirs still here go too, or are the colony's with the rest of the camp.
            try
            {
                ReleaseHerd(allJoined);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp herd at the end", e);
            }
            try
            {
                ClearUp();
                LandLeaving();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp clearing up", e);
            }
            // Their group, if nobody is left in it, ends with the camp (Lean/Lords.cs).
            if (LordAlive) Lords.EndIfEmpty(lord);
            // What they left standing, nobody's, is an old camp's site that another may move into (CampGround.cs).
            CampGrounds.Left(this);
            phase = CampPhase.Over;
            if (!told || ending == "fight") TellEnding(true);
            // Their people remember how the camp went: helped, hosted, driven off (World/FactionMemory.cs).
            try
            {
                if (MemoryHooks.Listening) MemoryHooks.CampEnded(this);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp memory", e);
            }
            // A camp that went well enough is remembered, and may come back (CampMemory.cs).
            try
            {
                CampReturns.Remember(this);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp remembered", e);
            }
            // What the colony's people lived through with them: memories, deeds, setbacks (Social/Talk/SharedTimes.cs).
            SharedTimes.CampEnded(this);
            // A camp that came, stayed its time and left on good terms counts toward a name for hospitality (Character/).
            if (ColonyTraitMath.HostedWell(ending, arrivedTick >= 0)) ColonyTraits.Tally("campHosted", helps + gifts > 0 ? 1.5f : 1f, map);
            CampTracker.Instance?.Ended(this);
        }

        /// <summary>
        /// Nobody of theirs is left: nothing of the camp stays forbidden or half-built on the colony's map. Their goods
        /// still lying about are anyone's, and what still stands of the camp (left when they fled or fought) belongs to
        /// nobody, so the colony can use it or take it down.
        /// </summary>
        private void ClearUp()
        {
            foreach (var t in Unfinished())
                if (!t.Destroyed) t.Destroy(DestroyMode.Vanish);
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToList())
            {
                if (!Owns(t)) continue;
                if (t.Spawned) t.SetForbidden(false, false);
                Disown(t);
            }
            if (LordAlive) lord.RemoveAllBuildings();
            if (faction == null || faction == Faction.OfPlayer) return;
            foreach (var b in Buildings())
                if (!b.Destroyed) b.SetFaction(null);
        }

        /// <summary>The ending's letter, its chronicle line and how the colonists took it.</summary>
        private void TellEnding(bool final = false)
        {
            if (told && !(final && ending == "fight")) return;
            told = true;
            if (arrivedTick < 0 && ending != "fight" && ending != "harmed" && ending != "arrest")
            {
                // Turned back before they ever made camp: the answer to the first letter already said so.
                CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.World, Text("CC_Camp_TurnedBack"), leader));
                return;
            }
            string key = "CC_Camp_End_" + (ending ?? "empty");
            if (!key.CanTranslate()) key = "CC_Camp_End_empty";
            // Their own farewell, told as it went (what they left, the healer's round, the smith's mending).
            string text = ending == "time" ? FarewellText() ?? Text(key) : Text(key);
            if (final && ending == "fight") text = Text("CC_Camp_End_fightOver");
            if (joined.Count > 0 && ending != "fight") text += "\n\n" + "CC_Camp_Stayed".Translate(TextUtil.JoinAnd(joined.Select(p => p.LabelShort).ToList())).Resolve();
            // What still stands of their camp, and what they left behind (CampPack.cs), as it lies on the map.
            string left = LeftWords();
            if (!left.NullOrEmpty() && !(final && ending == "fight")) text += "\n\n" + left;
            bool bad = ending == "harmed" || ending == "arrest" || ending == "fight" || ending == "fallout" || ending == "forced" || ending == "brawl";
            // Gone before a band, or driven off by it: the band's own letter tells the fight (CampRaid.cs), this only their going.
            if (ending == "raided" || ending == "warned") Note(text, MessageTypeDefOf.NeutralEvent, Importance.Notable, now: true);
            else Tell(Text("CC_Camp_EndTitle"), text, bad ? LetterDefOf.NegativeEvent : LetterDefOf.NeutralEvent, true, leader);
            try
            {
                Reactions();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp reactions", e);
            }
        }

        /// <summary>
        /// The colony's people react: someone who made a friend at the camp writes about them, someone who resented
        /// them says so, and the colony feels it went well or badly.
        /// </summary>
        private void Reactions()
        {
            if (map == null) return;
            var comp = CouncilGameComponent.Instance;
            var colonists = IncidentWorker_Happening.Colonists(map);
            // apart: the camp has gone; the friendship was made face to face at their fire (Visited, Visitors need them together).
            // In their own time or before raiders: no quarrel with the colony. A tree of their planting felled is a slight.
            bool peaceful = CampPackMath.Orderly(ending) && ending != "felled" || ending == "raid";
            string outcome = peaceful ? "left" : ending == "forced" ? "forced" : ending == "fight" ? "fight" : ending == "fallout" || ending == "brawl" || ending == "felled" ? "fallout" : "fled";
            var them = members.Where(m => m != null && !m.Dead && !joined.Contains(m)).ToList();
            Pawn friend = null, friendOf = null, foe = null, foeOf = null;
            float best = 14f;
            int worst = -9;
            foreach (var c in colonists)
            {
                if (c.relations == null) continue;
                int warm = warmth.TryGetValue(c, out int w) ? w : 0;
                foreach (var m in them)
                {
                    int op = c.relations.OpinionOf(m);
                    // Time spent at their fire counts as much as the opinion the game keeps.
                    float score = op + Mathf.Min(warm, 8) * 3f;
                    if (score > best && op > -5)
                    {
                        best = score;
                        friend = c;
                        friendOf = m;
                    }
                    if (op < worst)
                    {
                        worst = op;
                        foe = c;
                        foeOf = m;
                    }
                }
            }
            if (foe == null && (tension >= 50f || treesFelled + animalsHunted * 3 >= 12))
            {
                foe = colonists.Where(c => c != friend && c.story?.traits != null && (c.story.traits.HasTrait(TraitDefOf.Greedy) || c.story.traits.HasTrait(TraitDefOf.Abrasive) || c.story.traits.HasTrait(TraitDefOf.Jealous)))
                    .RandomElementWithFallback() ?? (tension >= 50f ? colonists.Where(c => c != friend && !c.DevelopmentalStage.Juvenile()).RandomElementWithFallback() : null);
                foeOf = leader ?? them.FirstOrDefault();
            }
            if (friend != null)
            {
                Journal(friend, friendOf, "friend", outcome);
                if (peaceful) CouncilGameComponent.GiveThought(friend, CampDefOf.Council_Camp_FriendLeft, friendOf);
                if (peaceful) Interplay.Notify_CampFriend(friend, friendOf);
            }
            if (foe != null && foe != friend) Journal(foe, foeOf, "resent", outcome);
            if (peaceful && tension < 35f && (tradeDays > 0 || helps > 0 || gifts > 0))
                foreach (var c in colonists) CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_GoodNeighbors);
            if (ending == "forced" || ending == "harmed")
                foreach (var c in colonists.Where(c => c.story?.traits?.HasTrait(TraitDefOf.Kind) == true))
                    CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_DroveThemOff);
            // The colony's character: hosting strangers on its land, or not.
            if (comp != null)
            {
                var ch = CharacterTracker.For(map);
                if (peaceful && ending != "asked" && DaysHere >= 2f) ch?.Shift(new WayShift { openness = 2f }, Label);
                if (ending == "forced") ch?.Shift(new WayShift { mercy = -3f, openness = -2f }, Label);
            }
        }

        private void Journal(Pawn colonist, Pawn them, string how, string outcome)
        {
            var args = new List<NamedArgument>
            {
                them != null ? them.Named("X") : "?".Named("X"),
                (faction?.Name ?? "").Named("FACTION"),
                Label.Named("NAME"),
                (place ?? "").Named("PLACE")
            };
            var tags = new List<string> { how, outcome };
            if (tradeDays > 0) tags.Add("traded");
            if (helps > 0) tags.Add("helped");
            if (joined.Count > 0) tags.Add("hired");
            CouncilGameComponent.Instance?.journals.WriteTagged(colonist, "Council_Journal_Camp", tags.ToArray(), null, args.ToArray());
        }
    }
}
