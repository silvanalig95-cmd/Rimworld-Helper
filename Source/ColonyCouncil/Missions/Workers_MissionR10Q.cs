using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 10's quests at home, the first half (docs/content-round-10-quests.md; the words in
    // Defs/MissionDefs/Rimfolk_Round10_Quests.xml, the pure rules in R10QMath.cs, what they share in R10QQuests.cs): an old
    // fighter's weapon mended at the colony's smithy, a shelter built where their road comes onto the colony's land, and a seam
    // their prospector found in the colony's rock. The dish, the firebreak and the snowed-in road are in Workers_MissionR10Q2.cs.

    // ===================== An old fighter's weapon mended =====================

    /// <summary>
    /// An old fighter of a neighbouring people asks the colony to mend the weapon they carried for years (a blade of their
    /// people's ways from every enabled mod, worn to a quarter or so of its condition). They bring it to the gate in person
    /// and leave it; the colony's crafters mend it at one of its benches that make weapons, as part of their smithing work,
    /// learning as they go; whole again, their people come for it and pay. Half mended when the days are up, they take it as
    /// it is and pay half.
    /// </summary>
    public class HappeningWorker_MissionR10QMend : HappeningWorker_Mission
    {
        protected override string Kind => R10QMath.MendKind;

        protected override float RestDays => R10QMath.RestDays;

        protected override int Rating => 2;

        /// <summary>The weapon being mended at this home now (left with the colony, not yet whole), or null.</summary>
        public static Thing Mending(Map map)
        {
            var m = R10Q.Active(R10QMath.MendKind, map);
            var w = m?.thing;
            if (m == null || m.stage != 1 || w == null || w.Destroyed || w.MapHeld != map) return null;
            return w.HitPoints < w.MaxHitPoints ? w : null;
        }

        private static ThingDef WeaponDef(Mission m, Map map) => m.faction == null ? null : R10Q.BladeFor(m.faction, map);

        protected override bool Possible(Map map)
        {
            var f = Neighbor(map);
            return f != null && R10Q.Bench(map, null, R10Q.IsSmithy) != null && R10Q.BladeFor(f, map) != null
                   && StorytellerEvents.Adults(map).Any(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Smithing));
        }

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var map = ctx.map;
            m.faction = Neighbor(map);
            if (m.faction == null) return false;
            var def = WeaponDef(m, map);
            if (def == null) return false;
            var x = HomeQuests.Person(m.faction, new FloatRange(55f, 78f), HomeQuests.FighterKind(m.faction, 120f));
            if (x == null) return false;
            m.x = x;
            m.name = x.LabelShort;
            // The weapon's kind, kept by name for when it is made (taken on).
            m.tale = def.label;
            m.variant = def.defName;
            m.place = LivingEvents.TownOf(m.faction, map) ?? m.faction.Name;
            m.a = R10Q.Best(map, SkillDefOf.Crafting);
            if (m.a == null) return false;
            m.days = R10QMath.Days(R10QQuest.Mend, Rand.Value);
            m.reward = R10Q.Reward(R10QQuest.Mend, m.faction, map);
            m.goodwill = R10QMath.Goodwill(R10QQuest.Mend);
            m.penalty = R10QMath.Penalty(R10QQuest.Mend);
            Fill(m, ctx);
            ctx.stranger = x;
            ctx.tale = m.tale;
            return true;
        }

        /// <summary>The terms: {X} the old fighter, {TALE} the weapon, {DAYS} the days, {ITEM} the pay.</summary>
        protected override string Extra(HappeningContext ctx) => HomeQuests.Terms(this, ctx, Missions.Of(ctx) ?? Making, mm => Mathf.RoundToInt(mm.days), mm => mm.reward);

        public override bool Start(Mission m, Map map)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(m.variant) == null) return false;
            m.stage = 0;
            m.due = Find.TickManager.TicksGame + Mathf.RoundToInt(Rand.Range(HomeQuestsMath.ComeMin, HomeQuestsMath.ComeMax) * GenDate.TicksPerDay);
            return true;
        }

        public override void Check(Mission m, Map map, int now)
        {
            switch (m.stage)
            {
                case 0:
                    if (now >= m.due) Bring(m, map, now);
                    return;
                case 4:
                    Handing(m, map, now);
                    return;
                case 5:
                {
                    // Their courier carrying it in: on the land once set down; else set down by the gate after a day and a half.
                    var w = m.thing;
                    if (w != null && w.Spawned && w.Map == map)
                    {
                        Left(m, map, now, w);
                        return;
                    }
                    if (now - m.lastLook < GenDate.TicksPerDay * 3 / 2) return;
                    if (w != null && !w.Destroyed && !w.Spawned && w.holdingOwner == null && GenPlace.TryPlaceThing(w, DropCellFinder.TradeDropSpot(map), map, ThingPlaceMode.Near, out var placed))
                        Left(m, map, now, placed ?? w);
                    else Missions.Finish(m, MissionState.Failed, "ended", null);
                    return;
                }
                case 1:
                    Mend(m, map, now);
                    return;
                default:
                    Collect(m, map, now);
                    return;
            }
        }

        /// <summary>The weapon as it comes to the colony, worn.</summary>
        private static Thing Make(Mission m)
        {
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(m.variant);
            var t = R10Q.MakeWorn(def, R10QMath.Worn(Rand.Value));
            if (t != null) m.target = Mathf.RoundToInt(t.HitPoints * 1000f / Mathf.Max(1, t.MaxHitPoints));
            return t;
        }

        /// <summary>The old fighter walks in with it; nobody can come in person, their courier brings it.</summary>
        private void Bring(Mission m, Map map, int now)
        {
            var x = m.x;
            var gate = PeoplesD.GateSpot(map);
            m.lastLook = now;
            if (x != null && !x.Dead && !x.Discarded && Arrivals.Visit(new List<Pawn> { x }, map, m.faction, gate, 6f) != null)
            {
                m.stage = 4;
                return;
            }
            var w = Make(m);
            if (w == null)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            m.thing = w;
            m.stage = 5;
            if (!Couriers.Deliver(map, new List<Thing> { w }, m.faction, gate ?? DropCellFinder.TradeDropSpot(map)))
            {
                if (GenPlace.TryPlaceThing(w, DropCellFinder.TradeDropSpot(map), map, ThingPlaceMode.Near, out var placed)) Left(m, map, now, placed ?? w);
                else Missions.Finish(m, MissionState.Failed, "ended", null);
            }
        }

        /// <summary>The old fighter at the gate: they lay the weapon down at their feet, say a word, and go home.</summary>
        private void Handing(Mission m, Map map, int now)
        {
            var x = m.x;
            bool here = x != null && x.Spawned && x.Map == map && !x.Dead && !x.Downed;
            var gate = PeoplesD.GateSpot(map);
            bool atGate = here && (gate == null || x.Position.InHorDistOf(gate.Value, 12f));
            if (!atGate && now - m.lastLook < GenDate.TicksPerHour * 8) return;
            var w = Make(m);
            if (w == null)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            var at = here ? x.Position : DropCellFinder.TradeDropSpot(map);
            if (!GenPlace.TryPlaceThing(w, at, map, ThingPlaceMode.Near, out var placed))
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            if (here)
            {
                R10Q.Say(x, "Rimfolk_Pool_R10Q_MendLeave");
                Arrivals.SendAway(new List<Pawn> { x });
            }
            Left(m, map, now, placed ?? w);
        }

        /// <summary>The weapon is on the colony's land, kept aside (forbidden) so nobody takes it up: the mending can begin.</summary>
        private void Left(Mission m, Map map, int now, Thing w)
        {
            m.thing = w;
            m.stage = 1;
            m.lastLook = now;
            if (w.Spawned) w.SetForbidden(true, false);
            string line = Line(More?.ready, m, map, null, null);
            if (!line.NullOrEmpty()) Tell.Message(NewsKind.World, Importance.Important, map, line, Targets(m), MessageTypeDefOf.NeutralEvent);
        }

        private static float StartShare(Mission m) => Mathf.Clamp01(m.target / 1000f);

        private static float Progress(Mission m)
        {
            var w = m.thing;
            if (w == null || w.Destroyed) return 0f;
            return R10QMath.MendProgress(StartShare(m), w.HitPoints / (float)Mathf.Max(1, w.MaxHitPoints));
        }

        /// <summary>Every look while it is mended: gone, whole, or the days up; and never left in someone's hands or pack.</summary>
        private void Mend(Mission m, Map map, int now)
        {
            var w = m.thing;
            bool gone = w == null || w.Destroyed || !HomeQuests.OnMap(w, map);
            if (!gone) Unstick(w);
            var end = R10QMath.MendOutcome(gone, gone ? 0f : Progress(m), now >= m.deadline);
            switch (end)
            {
                case MendEnd.Mending:
                    return;
                case MendEnd.Lost:
                    Missions.Goodwill(m, -m.penalty * 2);
                    Missions.Finish(m, MissionState.Failed, "lost", null);
                    return;
                default:
                    if (!w.Spawned)
                    {
                        // Somewhere it can't be set down from (a transport pod, a mod's container): the days well past, their people
                        // take it as it is where it lies, so the quest never stays open for good.
                        bool drafted = w.ParentHolder is Pawn_EquipmentTracker held && (held.pawn?.Drafted ?? false);
                        if (!drafted && R10QMath.MendStuck(now - m.deadline)) Done(m, map, true, end);
                        return;
                    }
                    Collecting(m, map, now, end);
                    return;
            }
        }

        /// <summary>
        /// Picked up by someone not mending it (a hauler, a mod's pack), left in a pack, or taken up as someone's own weapon: set
        /// down again where they are, kept aside.
        /// </summary>
        private static void Unstick(Thing w)
        {
            try
            {
                if (w.ParentHolder is Pawn_CarryTracker c && c.pawn != null && c.pawn.CurJobDef != R10QDefOf.Rimfolk_R10Q_Mend)
                {
                    if (c.TryDropCarriedThing(c.pawn.Position, ThingPlaceMode.Near, out var dropped)) dropped?.SetForbidden(true, false);
                }
                else if (w.ParentHolder is Pawn_InventoryTracker inv && inv.pawn != null && inv.pawn.Spawned)
                {
                    if (inv.innerContainer.TryDrop(w, inv.pawn.Position, inv.pawn.Map, ThingPlaceMode.Near, out var dropped)) dropped?.SetForbidden(true, false);
                }
                else if (w.ParentHolder is Pawn_EquipmentTracker eq && eq.pawn != null && eq.pawn.Spawned && !eq.pawn.Drafted && w is ThingWithComps weapon)
                {
                    // Taken up as someone's own weapon (by the player's order): once they are no longer drafted, set down at their
                    // feet, kept aside again; never out of the hands of one the player is leading.
                    eq.TryDropEquipment(weapon, out _, eq.pawn.Position, true);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 10 quests: the weapon set down", e);
            }
        }

        /// <summary>Mended, or the days up: their people come for it and bring the pay (half for half the mending, none for less).</summary>
        private void Collecting(Mission m, Map map, int now, MendEnd end)
        {
            m.stage = 2;
            m.lastLook = now;
            m.lacks = (int)end;
            int pay = R10QMath.MendPay(m.reward, end);
            var w = m.thing;
            if (end == MendEnd.Mended) R10Q.Say(R10Q.Best(map, SkillDefOf.Crafting), "Rimfolk_Pool_R10Q_MendDone");
            if (!Couriers.CollectThings(map, new List<Thing> { w }, m.faction, pay > 0 ? HomeQuests.PayThings(m, pay) : null)) Done(m, map, true);
        }

        private void Collect(Mission m, Map map, int now)
        {
            var w = m.thing;
            if (w == null || w.Destroyed || HomeQuests.HeldBy(w, m.faction) || !HomeQuests.OnMap(w, map)) Done(m, map, false);
            else if (now - m.lastLook > GenDate.TicksPerDay * 3 / 2) Done(m, map, true);
        }

        private void Done(Mission m, Map map, bool takeNow, MendEnd? how = null)
        {
            var end = how ?? (MendEnd)m.lacks;
            int pay = R10QMath.MendPay(m.reward, end);
            if (takeNow)
            {
                if (m.thing != null && !m.thing.Destroyed) m.thing.Destroy();
                if (pay > 0) HomeQuests.Pay(m, map, IntVec3.Invalid, null, pay);
            }
            switch (end)
            {
                case MendEnd.Mended:
                    Missions.Goodwill(m, m.goodwill);
                    FactionMemory.Note(m.faction, "mission", m.title);
                    Missions.Finish(m, MissionState.Done, "mended", HomeQuests.RewardWords(m, pay));
                    return;
                case MendEnd.Half:
                    Missions.Goodwill(m, m.goodwill / 2);
                    Missions.Finish(m, MissionState.Done, "half", HomeQuests.RewardWords(m, pay));
                    return;
                default:
                    Missions.Goodwill(m, -m.penalty);
                    Missions.Finish(m, MissionState.Failed, "unmended", null);
                    return;
            }
        }

        /// <summary>The old fighter never came, or the weapon was never left: they were only ever names.</summary>
        public override void Release(Mission m)
        {
            if (m.x != null && !m.x.Spawned && !m.x.Dead && m.started < 0) Arrivals.Discard(m.x);
            if (m.thing != null && !m.thing.Destroyed && !m.thing.Spawned && m.thing.holdingOwner == null) m.thing.Destroy();
            // Kept aside for the quest: the colony's to use as it likes if it stays.
            if (m.thing != null && m.thing.Spawned && m.state != MissionState.Done) m.thing.SetForbidden(false, false);
        }

        public override LookTargets Targets(Mission m)
        {
            var t = m.thing;
            if (t != null && !t.Destroyed && t.SpawnedOrAnyParentSpawned) return new LookTargets(t.SpawnedParentOrMe);
            return m.x != null && m.x.Spawned ? new LookTargets(m.x) : LookTargets.Invalid;
        }

        public override string Status(Mission m)
        {
            var map = m.Map;
            switch (m.stage)
            {
                case 0:
                case 4:
                case 5:
                    return "CC_R10Q_Mend_Status0".Translate((m.name ?? "?").Named("NAME"), (m.tale ?? "?").Named("THING")).Resolve();
                case 1:
                {
                    string bench = R10Q.Bench(map, null, R10Q.IsSmithy)?.LabelShort;
                    return "CC_R10Q_Mend_Status1".Translate(Mathf.RoundToInt(Progress(m) * 100f).Named("DONE")).Resolve() + " "
                           + (bench != null ? "CC_R10Q_Mend_Bench".Translate(bench.Named("BENCH")).Resolve() : "CC_R10Q_Mend_NoBench".Translate().Resolve());
                }
                default:
                    return "CC_R10Q_Mend_Status2".Translate((m.faction?.Name ?? "?").Named("FACTION")).Resolve();
            }
        }
    }

    // ===================== A shelter on their road =====================

    /// <summary>
    /// A neighbouring people whose people travel the roads ask for a shelter where their road comes onto the colony's land:
    /// a room in the marked ground, walled in and roofed all over, of six cells or more, with a door and a bed, a bedroll or a
    /// sleeping spot inside, built by the colony with whatever it builds with. Once it stands, their surveyor comes, walks
    /// through it and pays; the shelter stays the colony's.
    /// </summary>
    public class HappeningWorker_MissionR10QShelter : HappeningWorker_Mission, IR10QArea
    {
        protected override string Kind => R10QMath.ShelterKind;

        protected override float RestDays => R10QMath.RestDays;

        protected override int Rating => 2;

        /// <summary>Ground the colony may build on: standable, dry, nobody's building on it, not its home area or a zone, seen.</summary>
        private static bool Open(Map map, IntVec3 c) =>
            c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && c.GetEdifice(map) == null && !(c.GetTerrain(map)?.IsWater ?? false)
            && !(map.areaManager.Home?[c] ?? false) && c.GetZone(map) == null;

        /// <summary>A square of ground by an edge where people come in, mostly open, that the colony can walk to.</summary>
        public static bool Plot(Map map, out CellRect rect)
        {
            rect = CellRect.Empty;
            if (map == null) return false;
            var center = CampSite.ColonyCenter(map);
            var tp = TraverseParms.For(TraverseMode.PassDoors, Danger.Some, false);
            int half = R10QMath.ShelterSize / 2;
            for (int tries = 0; tries < 12; tries++)
            {
                if (!Arrivals.TryEntryCell(map, out var entry)) continue;
                int side = R10Q.SideOf(map, entry, out int along);
                int from = Rand.RangeInclusive(R10QMath.ShelterFromEdgeMin, R10QMath.ShelterFromEdgeMax);
                var r = R10Q.AgainstSide(map, side, from - half, R10QMath.ShelterSize, R10QMath.ShelterSize, along);
                if (r.Width < R10QMath.ShelterSize || r.Height < R10QMath.ShelterSize) continue;
                int open = r.Cells.Count(c => Open(map, c));
                if (open * 4 < r.Area * 3) continue;
                if (!map.reachability.CanReach(center, r.CenterCell, PathEndMode.Touch, tp)) continue;
                rect = r;
                return true;
            }
            return false;
        }

        protected override bool Possible(Map map) => Neighbor(map) != null && Plot(map, out _) && StorytellerEvents.Adults(map).Any(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Construction));

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var map = ctx.map;
            m.faction = Neighbor(map);
            if (m.faction == null || !Plot(map, out var rect)) return false;
            R10Q.SetRect(m, rect);
            var x = HomeQuests.Person(m.faction, new FloatRange(28f, 60f));
            if (x == null) return false;
            m.x = x;
            m.name = x.LabelShort;
            m.tale = ("CC_R10Q_Shelter_Word_" + (Ages.IsEmpire(m.faction) ? "empire" : Ages.Tag(Ages.Of(m.faction)))).Translate().Resolve();
            m.place = LivingEvents.TownOf(m.faction, map) ?? m.faction.Name;
            m.a = R10Q.Best(map, SkillDefOf.Construction);
            if (m.a == null) return false;
            m.days = R10QMath.Days(R10QQuest.Shelter, Rand.Value);
            m.reward = R10Q.Reward(R10QQuest.Shelter, m.faction, map);
            m.goodwill = R10QMath.Goodwill(R10QQuest.Shelter);
            m.penalty = R10QMath.Penalty(R10QQuest.Shelter);
            Fill(m, ctx);
            ctx.stranger = x;
            ctx.tale = m.tale;
            return true;
        }

        /// <summary>The terms: {TALE} the shelter by their ways, {X} their surveyor, {DAYS} the days, {ITEM} the pay.</summary>
        protected override string Extra(HappeningContext ctx) => HomeQuests.Terms(this, ctx, Missions.Of(ctx) ?? Making, mm => Mathf.RoundToInt(mm.days), mm => mm.reward);

        public override bool Start(Mission m, Map map)
        {
            if (R10Q.Rect(m).Area <= 0) return false;
            m.stage = 0;
            m.lastLook = Find.TickManager.TicksGame;
            return true;
        }

        public bool Marked(Mission m, Map map, out List<IntVec3> cells)
        {
            cells = m.stage == 0 ? R10Q.Cells(m, map) : null;
            return cells != null && cells.Count > 0;
        }

        /// <summary>A room inside the marked ground that is a shelter now (walled, roofed, a door, somewhere to sleep, big enough).</summary>
        public static Room Shelter(Mission m, Map map)
        {
            var rect = R10Q.Rect(m);
            if (map == null || rect.Area <= 0) return null;
            var seen = new HashSet<Room>();
            foreach (var c in rect.Cells)
            {
                if (!c.InBounds(map)) continue;
                var room = c.GetRoom(map);
                if (room == null || !seen.Add(room) || room.Dereferenced || room.PsychologicallyOutdoors || room.CellCount > rect.Area) continue;
                if (!room.Cells.All(rect.Contains)) continue;
                bool door = room.ContainedAndAdjacentThings.Any(t => t is Building_Door);
                bool sleep = room.ContainedBeds.Any();
                if (R10QMath.ShelterReady(room.OpenRoofCount == 0 && !room.UsesOutdoorTemperature, room.CellCount, door, sleep)) return room;
            }
            return null;
        }

        public override void Check(Mission m, Map map, int now)
        {
            var x = m.x;
            // The marked ground lost (an older save, a map changed under it): nothing to build on.
            if (R10Q.Rect(m).Area <= 0)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            switch (m.stage)
            {
                case 0:
                {
                    if (now - m.lastLook < GenDate.TicksPerHour && now < m.deadline) return;
                    m.lastLook = now;
                    var room = Shelter(m, map);
                    if (room != null)
                    {
                        Built(m, map, now, room);
                        return;
                    }
                    if (now < m.deadline) return;
                    Missions.Goodwill(m, -m.penalty);
                    Missions.Finish(m, MissionState.Failed, "unbuilt", null);
                    return;
                }
                default:
                {
                    // Their surveyor on the way: once they stand at the shelter (or a few hours on), they walk through it and pay.
                    bool here = x != null && x.Spawned && x.Map == map && !x.Dead && !x.Downed;
                    var room = Shelter(m, map);
                    bool there = here && room != null && x.Position.InHorDistOf(room.Cells.First(), 8f) && now - m.lastLook > GenDate.TicksPerHour;
                    if (!there && now < m.due) return;
                    if (room == null)
                    {
                        if (here) Arrivals.SendAway(new List<Pawn> { x });
                        if (now < m.deadline)
                        {
                            m.stage = 0;
                            Tell.Message(NewsKind.World, Importance.Important, map, "CC_R10Q_Shelter_Gone".Translate((m.name ?? "?").Named("NAME")).Resolve(), LookTargets.Invalid,
                                MessageTypeDefOf.NegativeEvent);
                            return;
                        }
                        Missions.Goodwill(m, -m.penalty);
                        Missions.Finish(m, MissionState.Failed, "unbuilt", null);
                        return;
                    }
                    if (here) R10Q.Say(x, "Rimfolk_Pool_R10Q_ShelterLooked");
                    HomeQuests2.PayInPerson(m, map, here ? x : null, m.reward);
                    if (here) Arrivals.SendAway(new List<Pawn> { x });
                    Missions.Goodwill(m, m.goodwill);
                    FactionMemory.Note(m.faction, "builtTogether", m.title);
                    Missions.Finish(m, MissionState.Done, "built", HomeQuests.RewardWords(m, m.reward), new LookTargets(room.Cells.First(), map));
                    return;
                }
            }
        }

        /// <summary>It stands: their surveyor walks in to look it over; nobody can come, they send the pay.</summary>
        private void Built(Mission m, Map map, int now, Room room)
        {
            m.stage = 1;
            m.lastLook = now;
            m.due = now + Mathf.RoundToInt((R10QMath.SurveyHours + 6f) * GenDate.TicksPerHour);
            var x = m.x;
            var at = room.Cells.FirstOrDefault(c => c.Standable(map));
            string line = Line(More?.ready, m, map, null, null);
            if (!line.NullOrEmpty()) Tell.Message(NewsKind.World, Importance.Important, map, line, new LookTargets(at, map), MessageTypeDefOf.PositiveEvent);
            if (x == null || x.Dead || x.Discarded || Arrivals.Visit(new List<Pawn> { x }, map, m.faction, at.IsValid ? at : (IntVec3?)null, R10QMath.SurveyHours + 4f) == null)
                m.due = now;
        }

        public override void Release(Mission m)
        {
            if (m.x != null && !m.x.Spawned && !m.x.Dead && m.stage == 0) Arrivals.Discard(m.x);
        }

        public override LookTargets Targets(Mission m)
        {
            var map = m.Map;
            if (m.x != null && m.x.Spawned) return new LookTargets(m.x);
            var r = R10Q.Rect(m);
            return map != null && r.Area > 0 ? new LookTargets(r.CenterCell, map) : LookTargets.Invalid;
        }

        public override string Status(Mission m) =>
            m.stage == 0
                ? "CC_R10Q_Shelter_Status0".Translate(R10QMath.ShelterMinCells.Named("CELLS")).Resolve()
                : "CC_R10Q_Shelter_Status1".Translate((m.name ?? "?").Named("NAME")).Resolve();
    }

    // ===================== A seam in the rock =====================

    /// <summary>
    /// A neighbouring people's prospector has seen signs of ore in the colony's rock and offers a share: they come to show
    /// where, tap the rock for an hour, and there it is (the game's own ore of a kind its rock may hold, every enabled mod's,
    /// set in the rock face and marked for the colony's miners). The colony digs it out within the days; their carts come for
    /// their share (half of what an ordinary miner would get from it) and the rest is the colony's.
    /// </summary>
    public class HappeningWorker_MissionR10QSeam : HappeningWorker_Mission, IR10QArea
    {
        protected override string Kind => R10QMath.SeamKind;

        protected override float RestDays => R10QMath.RestDays;

        protected override int Rating => 2;

        private static ThingDef Ore(Mission m) => DefDatabase<ThingDef>.GetNamedSilentFail(m.variant);

        /// <summary>Whether a seam could be shown on a map, looked at once a day per map (the rock does not change much in a day).</summary>
        private static readonly Dictionary<int, (int day, bool ok)> rockDay = new Dictionary<int, (int, bool)>();

        private static bool RockFor(Map map)
        {
            int day = Find.TickManager.TicksGame / GenDate.TicksPerDay;
            if (rockDay.TryGetValue(map.uniqueID, out var seen) && seen.day == day) return seen.ok;
            bool ok = R10Q.SeamSpot(map, 3, out _, out _);
            rockDay[map.uniqueID] = (day, ok);
            return ok;
        }

        protected override bool Possible(Map map) =>
            Neighbor(map) != null && R10Q.Ores().Count > 0 && RockFor(map) && StorytellerEvents.Adults(map).Any(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Mining));

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var map = ctx.map;
            m.faction = Neighbor(map);
            var ore = R10Q.PickOre();
            if (m.faction == null || ore == null) return false;
            var res = ore.building.mineableThing;
            int yield = ore.building.mineableYield;
            int cells = R10QMath.SeamCells(Rand.Range(R10QMath.SeamWorthMin, R10QMath.SeamWorthMax) * LivingEvents.WealthFactor(map), yield, res.BaseMarketValue);
            if (!R10Q.SeamSpot(map, cells, out var spot, out var stand))
            {
                cells = 3;
                if (!R10Q.SeamSpot(map, cells, out spot, out stand)) return false;
            }
            var x = HomeQuests.Person(m.faction, new FloatRange(30f, 62f));
            if (x == null) return false;
            m.x = x;
            m.name = x.LabelShort;
            m.variant = ore.defName;
            m.cell = spot;
            m.area = stand;
            m.target = cells;
            m.goals.Add(new MissionGoal { what = res.defName, count = R10QMath.SeamShare(cells, yield) });
            m.tale = res.label;
            m.place = LivingEvents.TownOf(m.faction, map) ?? m.faction.Name;
            m.a = R10Q.Best(map, SkillDefOf.Mining);
            if (m.a == null) return false;
            m.days = R10QMath.Days(R10QQuest.Seam, Rand.Value);
            m.reward = 0;
            m.goodwill = R10QMath.Goodwill(R10QQuest.Seam);
            m.penalty = R10QMath.Penalty(R10QQuest.Seam);
            Fill(m, ctx);
            ctx.stranger = x;
            ctx.thing = res;
            ctx.count = m.goals[0].count;
            ctx.tale = m.tale;
            return true;
        }

        /// <summary>The terms: {X} the prospector, {TALE} the ore, {COUNT} {THING} their share, {DAYS} the days, {ITEM} their share in words.</summary>
        protected override string Extra(HappeningContext ctx)
        {
            var m = Missions.Of(ctx) ?? Making;
            return m == null ? null : HomeQuests.Terms(this, ctx, m, mm => Mathf.RoundToInt(mm.days), mm => 0, Missions.GoodsText(m));
        }

        public override bool Start(Mission m, Map map)
        {
            if (Ore(m) == null || !m.cell.IsValid || m.goals.Count == 0) return false;
            foreach (var g in m.goals) g.have = Missions.Count(map, g.what);
            m.stage = 0;
            m.due = Find.TickManager.TicksGame + Mathf.RoundToInt(Rand.Range(0.3f, 0.8f) * GenDate.TicksPerDay);
            return true;
        }

        public bool Marked(Mission m, Map map, out List<IntVec3> cells)
        {
            cells = m.cell.IsValid && map != null ? GenRadial.RadialCellsAround(m.cell, R10Q.R10QSeamRadius, true).Where(c => c.InBounds(map)).ToList() : null;
            return cells != null && cells.Count > 0;
        }

        public override void Check(Mission m, Map map, int now)
        {
            var x = m.x;
            var ore = Ore(m);
            if (ore == null || m.goals.Count == 0)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            var g = m.goals[0];
            g.have = Missions.Count(map, g.what);
            bool here = x != null && x.Spawned && x.Map == map && !x.Dead && !x.Downed;
            switch (m.stage)
            {
                case 0:
                    if (now < m.due) return;
                    m.lastLook = now;
                    if (x != null && !x.Dead && !x.Discarded && Arrivals.Visit(new List<Pawn> { x }, map, m.faction, m.area, 6f) != null) m.stage = 1;
                    else Place(m, map, now, null);
                    return;
                case 1:
                    // The prospector walking to the rock face: once there, an hour's tapping; never there, the seam shows all the same.
                    if (here && x.Position.InHorDistOf(m.area, 5f))
                    {
                        m.stage = 2;
                        m.due = now + R10QMath.ProspectTicks;
                        R10Q.Say(x, "Rimfolk_Pool_R10Q_SeamTap");
                        return;
                    }
                    if (now - m.lastLook > GenDate.TicksPerHour * 8) Place(m, map, now, here ? x : null);
                    return;
                case 2:
                    // Tapping the rock: a chip now and then, Quiet Wonders' first.
                    if (here && Rand.Chance(0.3f) && !QWSweep.Stone(map, m.cell, QWSweep.RockNear(map, m.cell), 1, 0.3f)) FleckMaker.ThrowDustPuff(m.cell.ToVector3Shifted(), map, 0.4f);
                    if (now >= m.due) Place(m, map, now, here ? x : null);
                    return;
                case 3:
                {
                    int left = R10Q.SeamLeft(map, m.cell, ore);
                    if (left == 0 && now < m.deadline)
                    {
                        // All dug out: half a day to carry it into the stores before their carts come.
                        m.stage = 4;
                        m.due = Mathf.Min(m.deadline, now + GenDate.TicksPerDay / 2);
                        return;
                    }
                    if (now >= m.deadline) Share(m, map);
                    return;
                }
                default:
                    if (g.have >= g.count || now >= m.due) Share(m, map);
                    return;
            }
        }

        /// <summary>The seam shows in the rock: the ore set in it, marked for the miners; the prospector says so and goes home.</summary>
        private void Place(Mission m, Map map, int now, Pawn x)
        {
            var ore = Ore(m);
            var placed = R10Q.PlaceSeam(map, m.cell, ore, m.target);
            if (placed.Count == 0)
            {
                if (x != null) Arrivals.SendAway(new List<Pawn> { x });
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            m.target = placed.Count;
            m.goals[0].count = R10QMath.SeamShare(placed.Count, ore.building.mineableYield);
            m.stage = 3;
            m.lastLook = now;
            if (x != null)
            {
                R10Q.Say(x, "Rimfolk_Pool_R10Q_SeamFound");
                Arrivals.SendAway(new List<Pawn> { x });
            }
            string line = Line(More?.ready, m, map, Missions.GoodsText(m), null);
            if (!line.NullOrEmpty()) Tell.Message(NewsKind.World, Importance.Important, map, line, new LookTargets(m.cell, map), MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>
        /// Their carts come for their share of what came out of the seam (R10QMath.SeamDue: the share of the seam's cells dug
        /// out), from what is in the stores: all of it, part of it, or nothing to take. Never more than the seam gave: the
        /// colony's own stock of the same ore is no part of the bargain.
        /// </summary>
        private void Share(Mission m, Map map)
        {
            var g = m.goals[0];
            int due = R10QMath.SeamDue(g.count, m.target, R10Q.SeamLeft(map, m.cell, Ore(m)));
            int take = Mathf.Min(due, Missions.Count(map, g.what));
            var end = R10QMath.SeamOutcome(take, g.count, true);
            if (take > 0) StorylineRound3.Collect(map, m.faction, g.what, take, 0);
            string item = Missions.Need(new MissionGoal { what = g.what, count = take });
            switch (end)
            {
                case SeamEnd.All:
                    Missions.Goodwill(m, m.goodwill);
                    FactionMemory.Note(m.faction, "mission", m.title);
                    Missions.Finish(m, MissionState.Done, "dug", item, new LookTargets(m.cell, map));
                    return;
                case SeamEnd.Part:
                    Missions.Goodwill(m, m.goodwill / 2);
                    Missions.Finish(m, MissionState.Done, "part", item, new LookTargets(m.cell, map));
                    return;
                default:
                    Missions.Goodwill(m, -m.penalty);
                    Missions.Finish(m, MissionState.Failed, "undug", item, new LookTargets(m.cell, map));
                    return;
            }
        }

        public override void Release(Mission m)
        {
            if (m.x != null && !m.x.Spawned && !m.x.Dead && m.started < 0) Arrivals.Discard(m.x);
        }

        public override LookTargets Targets(Mission m)
        {
            var map = m.Map;
            if (m.x != null && m.x.Spawned) return new LookTargets(m.x);
            return map != null && m.cell.IsValid ? new LookTargets(m.cell, map) : LookTargets.Invalid;
        }

        public override string Status(Mission m)
        {
            var map = m.Map;
            if (m.stage < 3) return "CC_R10Q_Seam_Status0".Translate((m.name ?? "?").Named("NAME")).Resolve();
            int left = map == null ? 0 : R10Q.SeamLeft(map, m.cell, Ore(m));
            return "CC_R10Q_Seam_Status1".Translate(left.Named("LEFT"), m.target.Named("ALL")).Resolve();
        }
    }
}
