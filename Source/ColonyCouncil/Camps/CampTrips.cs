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
    [DefOf]
    public static class CampTripDefOf
    {
        public static JobDef Rimfolk_CampExplore;
        public static JobDef Rimfolk_CampTame;

        static CampTripDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(CampTripDefOf));
        }
    }

    /// <summary>
    /// One of a camp off on their own now and then (the player, 5 December 2026: "Maybe one wants to explore a cave or ...
    /// tame a special animal on the map and then actually tame it"; "wandering is fine as walks but not a large majority of
    /// the day"). About one trip in two days once they have settled, in the morning, by one of their grown hands who is
    /// rested and fed and not needed (not their trader at the stall, the watch or the one on the last walk): the loner and
    /// the restless more often, and only in weather they can go out in. One good with animals goes after a wild animal of the land worth having (out of the common
    /// run, not a hunter of people, never one the colony has marked), and tries to tame it by the game's own odds, a few
    /// tries in a go and two goes at most; tamed, it is theirs and goes with them; a try gone wrong can turn the animal on
    /// them, at the game's own risk for its kind. Anyone else goes to look at a place on the land: a cave, something old
    /// left there, a geyser, an old tree, the water's edge, well clear of the colony and not one they have seen; a cave can
    /// end in a fall now and then. All of it on the map and shown.
    /// </summary>
    public partial class Camp
    {
        [Unsaved] private Pawn tripper;
        [Unsaved] private CampTripKind tripKind;
        [Unsaved] private CampPlace tripPlace;
        [Unsaved] private IntVec3 tripCell = IntVec3.Invalid;
        [Unsaved] private LocalTargetInfo tripLook = LocalTargetInfo.Invalid;
        [Unsaved] private int tripUntil, tripTries;
        /// <summary>The trip has begun (its first step handed out) and been told.</summary>
        [Unsaved] private bool tripTold;

        /// <summary>Who is off on a trip now, if anyone.</summary>
        public Pawn Tripper => TripOn ? tripper : null;

        private bool TripOn => tripper != null && !tripper.Dead && tripper.Spawned && tripper.Map == map && !tripper.Downed && Now < tripUntil && Has(tripper);

        /// <summary>The trip over: they come back to the camp by their own choice of what's next.</summary>
        private void EndTrip()
        {
            tripper = null;
            tripKind = CampTripKind.None;
            tripPlace = CampPlace.None;
            tripCell = IntVec3.Invalid;
            tripLook = LocalTargetInfo.Invalid;
            tripTries = 0;
            tripTold = false;
        }

        /// <summary>The hour's look at a trip: one ended if it has run its course; one planned now and then (CampMind.MindHour).</summary>
        private void PlanTrip()
        {
            if (tripper != null && !TripOn) EndTrip();
            if (tripper != null) return;
            int hour = GenLocalDate.HourOfDay(map);
            // Not while their food runs short (those hands go for food first), nor in poisoned air, ash or a storm of fire.
            if (!CampMindMath.TripHour(hour) || FoodHandsNow > 0 || CampWeather.Hazard(map) != null) return;
            float chance = CampMindMath.TripChanceHour(DaysHere, phase == CampPhase.Living, packingFor != null || walker != null && WalkActive, tension >= 40f,
                MapFacts.ThreatOn(map), Hands);
            if (!Rand.Chance(chance)) return;
            var who = TripHands(hour);
            if (who.Count == 0) return;
            var p = who.RandomElementByWeight(x => CampMindMath.TripPull(Social(x), Industry(x), false, false, AnimalsSkill(x)));
            var beast = TameTargetFor(p);
            var kindOf = CampMindMath.TripFor(AnimalsSkill(p), AnimalsPassion(p), beast != null, tames, Rand.Value);
            if (kindOf == CampTripKind.Tame && beast != null)
            {
                if (tameTarget != beast.thingIDNumber)
                {
                    tameTarget = beast.thingIDNumber;
                    tameGoes = 0;
                }
                StartTrip(p, CampTripKind.Tame, CampPlace.None, beast.Position, beast);
                return;
            }
            if (!FindPlace(p, out var place, out var cell, out var look)) return;
            StartTrip(p, CampTripKind.Explore, place, cell, look);
        }

        private void StartTrip(Pawn p, CampTripKind k, CampPlace place, IntVec3 cell, LocalTargetInfo look)
        {
            tripper = p;
            tripKind = k;
            tripPlace = place;
            tripCell = cell;
            tripLook = look;
            tripTries = 0;
            tripUntil = Now + CampMindMath.TripMostTicks;
            tripTold = false;
            // What they are at now is finished first (an errand, a carry, a meal): the trip is their next step of their own (TripJob).
        }

        /// <summary>The trip begun: said now and then over their head, and told in the evening's news (only once they set off).</summary>
        private void TellTrip(Pawn p)
        {
            if (tripTold) return;
            tripTold = true;
            if (tripKind == CampTripKind.Tame)
            {
                SayLine(p, "tame", CampMindMath.SaysChance);
                Note(Text("CC_CampMind_TripTame", p, null, 0, TameLabel()), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
            }
            else if (tripKind == CampTripKind.Explore)
            {
                SayLine(p, "explore", CampMindMath.SaysChance);
                Note(Text("CC_CampMind_TripExplore", p, null, 0, PlaceWords(tripPlace, tripLook)), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
            }
        }

        /// <summary>
        /// Their grown hands free to go: up, rested and fed, not their trader at the stall, the watch or the walker, not at a
        /// need, not hurt, and with the day outside within what they can stand (the game's safe range for them).
        /// </summary>
        private List<Pawn> TripHands(int hour)
        {
            float outdoors = map.mapTemperature.OutdoorTemp;
            return Here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.Downed && !p.InMentalState && p.Awake() && p.Spawned
                                   && !(p == trader && kind?.task != null) && p != walker && !OnWatchNow(p, hour) && !IsLost(p)
                                   && ServingOf(p) == CampNeed.None && (p.needs?.rest == null || p.needs.rest.CurLevelPercentage > 0.5f)
                                   && (p.needs?.food == null || p.needs.food.CurLevelPercentage > 0.35f) && p.CurJobDef != JobDefOf.LayDown
                                   && !p.health.HasHediffsNeedingTend() && p.SafeTemperatureRange().Includes(outdoors)).ToList();
        }

        private static int AnimalsSkill(Pawn p) => p.skills?.GetSkill(SkillDefOf.Animals) is SkillRecord r && !r.TotallyDisabled ? r.Level : -1;

        private static bool AnimalsPassion(Pawn p) => p.skills?.GetSkill(SkillDefOf.Animals) is SkillRecord r && !r.TotallyDisabled && r.passion != Passion.None;

        private static int Industry(Pawn p)
        {
            var t = p.story?.traits;
            return t == null ? 0 : t.DegreeOfTrait(TraitDefOf.Industriousness);
        }

        private static readonly string[] Loners = { "Recluse", "Abrasive", "Misanthrope", "Psychopath" };

        private static int Social(Pawn p)
        {
            var t = p.story?.traits;
            if (t == null) return 0;
            foreach (var n in Loners)
                if (DefDatabase<TraitDef>.GetNamedSilentFail(n) is TraitDef d && t.HasTrait(d)) return -1;
            return 0;
        }

        // ---------------- Taming ----------------

        /// <summary>
        /// The wild animal this one would go after: the one they already want while it's still there and worth it, else the
        /// best worth of those within the land's reach, clear of the colony, that this tamer could tame.
        /// </summary>
        private Pawn TameTargetFor(Pawn tamer)
        {
            int skill = AnimalsSkill(tamer);
            if (skill < 0 || tames >= CampMindMath.TamesMost || tameGoes >= CampMindMath.GoesMost && tameTarget >= 0) return null;
            var all = map.mapPawns.AllPawnsSpawned;
            if (tameTarget >= 0)
            {
                // The one they want, while it is still a wild animal on the land: this one goes after it if they can, else
                // nobody now (their goes at it are kept, not started over by one who can't).
                var want = all.FirstOrDefault(a => a.thingIDNumber == tameTarget);
                if (want != null && Tameable(want)) return TameOk(want, tamer, skill, all) ? want : null;
                tameTarget = -1;
                tameGoes = 0;
            }
            Pawn best = null;
            float bestValue = 0f;
            foreach (var a in all)
            {
                if (!TameOk(a, tamer, skill, all)) continue;
                float v = a.MarketValue;
                if (best == null || v > bestValue)
                {
                    best = a;
                    bestValue = v;
                }
            }
            return best;
        }

        private bool TameOk(Pawn a, Pawn tamer, int skill, IReadOnlyList<Pawn> all)
        {
            if (!Tameable(a)) return false;
            if (!a.Position.InHorDistOf(center, CampMindMath.TripFar) || !CampLand.ClearOfColony(map, a.Position)) return false;
            var race = a.RaceProps;
            float wild = ColonyCouncil.Hands.Wildness(a);
            float min;
            try
            {
                min = TrainableUtility.MinimumHandlingSkill(a);
            }
            catch (Exception)
            {
                min = 0f;
            }
            int same = 0;
            foreach (var o in all)
                if (o.def == a.def && o.Faction == null && ++same > 2) break;
            if (!CampMindMath.TameWorthy(a.MarketValue, same, race.predator && race.baseBodySize > 0.9f, wild, min, skill)) return false;
            return tamer.CanReach(a, PathEndMode.Touch, Danger.Some);
        }

        /// <summary>A wild animal of the land: nobody's, sound and calm, tameable, unnamed, nothing the colony marked it for, no creature of a mod with taming of its own.</summary>
        private static bool Tameable(Pawn a)
        {
            if (a?.RaceProps == null || !a.Spawned || a.Dead || a.Downed || a.Faction != null || a.InMentalState || !a.RaceProps.Animal) return false;
            var race = a.RaceProps;
            if (race.Insect || race.Dryad || race.IsMechanoid || race.IsAnomalyEntity || race.trainability == null) return false;
            if (a.Name != null && !a.Name.Numerical || a.Map.designationManager.DesignationOn(a) != null) return false;
            if (PokeWorldLink.IsPokemon(a)) return false;
            return TameUtility.CanTame(a);
        }

        /// <summary>One try at the animal (Rimfolk_CampTame done): the game's own odds; tamed, it's theirs; else it may turn on them, and after enough tries they give it up.</summary>
        internal void TameTried(Pawn p, Pawn a)
        {
            if (p != tripper || tripKind != CampTripKind.Tame) return;
            if (a == null || !Tameable(a) || !p.Position.InHorDistOf(a.Position, 3f))
            {
                EndTrip();
                return;
            }
            p.skills?.Learn(SkillDefOf.Animals, 100f);
            tripTries++;
            float chance = CampMindMath.TameChance(p.GetStatValue(StatDefOf.TameAnimalChance), HandsWork.TameFactor(ColonyCouncil.Hands.Wildness(a)));
            if (Rand.Chance(chance) && faction != null)
            {
                try
                {
                    a.SetFaction(faction);
                    if (LordAlive && a.GetLord() == null) lord.AddPawn(a);
                    if (!herd.Contains(a)) herd.Add(a);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp tame", e);
                    EndTrip();
                    return;
                }
                tames++;
                tameTarget = -1;
                tameGoes = 0;
                FleckMaker.ThrowMetaIcon(a.Position, map, FleckDefOf.Heart);
                SayLine(p, "tamed", 1f);
                Note(Text("CC_CampMind_Tamed", p, null, 0, a.LabelNoCount), MessageTypeDefOf.NeutralEvent, Importance.Notable, a, true);
                EndTrip();
                return;
            }
            // The game's own risk of that animal turning on whoever tries to tame it, a fifth of a try at most (CampMindMath.TurnsChance).
            if (Rand.Chance(CampMindMath.TurnsChance(a.RaceProps.manhunterOnTameFailChance)) && JobDefOf.AttackMelee != null)
            {
                var job = JobMaker.MakeJob(JobDefOf.AttackMelee, p);
                job.killIncappedTarget = false;
                job.expiryInterval = 1500;
                job.checkOverrideOnExpire = true;
                a.jobs?.StartJob(job, JobCondition.InterruptForced, null, false, true);
                Note(Text("CC_CampMind_TameTurned", p, null, 0, a.LabelNoCount), MessageTypeDefOf.NegativeEvent, Importance.Notable, a, true);
                GoOver(true);
                return;
            }
            if (tripTries >= CampMindMath.TriesAGo) GoOver(false);
        }

        /// <summary>A go at the animal over without it tamed: one go more counted; after the last, given up, and said.</summary>
        private void GoOver(bool turned)
        {
            var p = tripper;
            tameGoes++;
            if (tameGoes >= CampMindMath.GoesMost && p != null && !turned)
                Note(Text("CC_CampMind_TameGivenUp", p, null, 0, TameLabel()), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
            EndTrip();
        }

        private string TameLabel()
        {
            var a = tripLook.Thing as Pawn;
            return a != null ? a.LabelNoCount : "?";
        }

        // ---------------- A look at a place ----------------

        /// <summary>
        /// A place on the land worth a look for this one: within a trip's reach of their fire and past their own ground,
        /// well clear of the colony, seen by the colony (not under the fog), not one they have seen, and reachable. Weighted
        /// by what draws them (CampMindMath.PlaceWeight).
        /// </summary>
        private bool FindPlace(Pawn p, out CampPlace place, out IntVec3 cell, out LocalTargetInfo look)
        {
            place = CampPlace.None;
            cell = IntVec3.Invalid;
            look = LocalTargetInfo.Invalid;
            var found = new List<(CampPlace place, IntVec3 cell, LocalTargetInfo look)>();
            void Consider(CampPlace k, IntVec3 at, LocalTargetInfo what)
            {
                if (!at.IsValid || !at.InBounds(map) || at.Fogged(map)) return;
                float d = at.DistanceTo(center);
                if (d < CampMindMath.TripNear || d > CampMindMath.TripFar || Seen(at) || !CampLand.ClearOfColony(map, at)) return;
                // Somewhere to stand by it.
                IntVec3 stand = at;
                if (!stand.Standable(map) && !CellFinder.TryFindRandomCellNear(at, map, 2, c => c.Standable(map) && !c.Fogged(map), out stand)) return;
                if (!p.CanReach(stand, PathEndMode.OnCell, Danger.Some)) return;
                found.Add((k, stand, what));
            }
            int caves = 0, shores = 0;
            try
            {
                // Things on the land: a geyser, an old or strange tree, something old left there.
                foreach (var t in map.listerThings.ThingsOfDef(ThingDefOf.SteamGeyser)) Consider(CampPlace.Geyser, t.Position, t);
                foreach (var name in OldTrees)
                    if (DefDatabase<ThingDef>.GetNamedSilentFail(name) is ThingDef treeDef)
                        foreach (var t in map.listerThings.ThingsOfDef(treeDef)) Consider(CampPlace.Tree, t.Position, t);
                int ruins = 0;
                foreach (var b in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
                {
                    if (ruins >= 40) break;
                    if (b.Faction != null || !OldThing(b.def)) continue;
                    ruins++;
                    Consider(CampPlace.Ruin, b.Position, b);
                }
                // Cells on the land: a cave under thick rock, the water's edge. A few hundred looked at, at random, and a few
                // of each kept, so one long shore or a big cave doesn't crowd out the rest.
                for (int i = 0; i < 300 && (caves < CellsOfAKind || shores < CellsOfAKind); i++)
                {
                    var c = CellFinder.RandomCell(map);
                    if (c.Fogged(map)) continue;
                    int before = found.Count;
                    if (map.roofGrid.RoofAt(c) is RoofDef roof && roof.isThickRoof && c.Standable(map))
                    {
                        if (caves < CellsOfAKind && !HiveNear(c)) Consider(CampPlace.Cave, c, c);
                        if (found.Count > before) caves++;
                    }
                    else if (shores < CellsOfAKind && c.Standable(map) && WaterNext(c))
                    {
                        Consider(CampPlace.Water, c, c);
                        if (found.Count > before) shores++;
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp trip place", e);
                return false;
            }
            if (found.Count == 0) return false;
            var pick = found.RandomElementByWeight(f => CampMindMath.PlaceWeight(f.place));
            place = pick.place;
            cell = pick.cell;
            look = pick.look;
            return true;
        }

        /// <summary>
        /// The strange trees worth a look, from the game and the player's mods where they are on (by name, softly): the anima,
        /// gauranlen, polux, archean and harbinger trees, Alpha Animals' elder ocular tree.
        /// </summary>
        private static readonly string[] OldTrees = { "Plant_TreeAnima", "Plant_TreeGauranlen", "Plant_TreePolux", "Plant_TreeArchean", "Plant_TreeHarbinger", "AA_ElderAlienTree" };

        /// <summary>Caves and shore cells kept as choices for one trip, of each.</summary>
        private const int CellsOfAKind = 4;

        /// <summary>Something old left on the land worth a look: an ancient piece bigger than a wall's block (a machine, a wreck, a casket).</summary>
        private static bool OldThing(ThingDef d) =>
            d != null && d.defName.StartsWith("Ancient", StringComparison.Ordinal) && !d.IsDoor && d.building != null && !d.building.isNaturalRock
            && (d.Size.x * d.Size.z >= 2 || d.passability != Traversability.Impassable) && !d.defName.Contains("Wall") && !d.defName.Contains("Fence");

        private bool HiveNear(IntVec3 c)
        {
            foreach (var h in map.listerThings.ThingsOfDef(ThingDefOf.Hive))
                if (h.Position.InHorDistOf(c, 30f)) return true;
            return false;
        }

        private bool WaterNext(IntVec3 c)
        {
            if (c.GetTerrain(map)?.IsWater == true) return false;
            foreach (var x in GenAdj.CellsAdjacent8Way(new TargetInfo(c, map)))
                if (x.InBounds(map) && x.GetTerrain(map)?.IsWater == true) return true;
            return false;
        }

        /// <summary>A place they have been to already (within CampMindMath.SeenWithin).</summary>
        private bool Seen(IntVec3 c)
        {
            foreach (var e in explored)
                if (e.InHorDistOf(c, CampMindMath.SeenWithin)) return true;
            return false;
        }

        /// <summary>The place in words: "the cave", the thing's own name.</summary>
        private static string PlaceWords(CampPlace place, LocalTargetInfo look)
        {
            if (look.HasThing && place != CampPlace.Cave && place != CampPlace.Water) return "CC_CampMind_Place_Thing".Translate(look.Thing.LabelNoCount.Named("THING")).Resolve();
            return ("CC_CampMind_Place_" + place).Translate().Resolve();
        }

        /// <summary>The look at the place done (Rimfolk_CampExplore): kept in mind as seen, a word on it now and then, a cave's fall now and then.</summary>
        internal void Explored(Pawn p)
        {
            if (p != tripper || tripKind != CampTripKind.Explore) return;
            var at = tripLook.IsValid ? tripLook.Cell : p.Position;
            explored.Add(at);
            while (explored.Count > CampMindMath.ExploredMost) explored.RemoveAt(0);
            var place = tripPlace;
            var look = tripLook;
            EndTrip();
            // A cave now and then ends in a fall: a bruise or a cut on an arm or a leg, never the head or the body (harm at the
            // game's rate, on the map and told), with stones coming down where they fell (Quiet Wonders, else the game's dust).
            if (place == CampPlace.Cave && Rand.Chance(CampMindMath.CaveFallChance) && p.Spawned && !p.Dead)
            {
                try
                {
                    var part = p.health?.hediffSet?.GetNotMissingParts().Where(x => x.depth == BodyPartDepth.Outside && x.def?.tags != null
                        && (x.def.tags.Contains(BodyPartTagDefOf.MovingLimbCore) || x.def.tags.Contains(BodyPartTagDefOf.ManipulationLimbCore))).RandomElementWithFallback();
                    if (part != null)
                    {
                        if (!QWLand.RockFall(map, p.Position, null, 3, 0.8f)) FleckMaker.ThrowDustPuffThick(p.DrawPos, map, 1.6f, new Color(0.6f, 0.57f, 0.5f, 0.8f));
                        p.TakeDamage(new DamageInfo(Rand.Bool ? DamageDefOf.Blunt : DamageDefOf.Scratch, Rand.Range(3, 7), 0f, -1f, null, part));
                        Note(Text("CC_CampMind_Fell", p, null, 0, PlaceWords(place, look)), MessageTypeDefOf.NegativeEvent, Importance.Notable, p, true);
                        return;
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("camp cave fall", e);
                }
            }
            // Glad of the walk, now and then said (not after a fall).
            SayLine(p, "explored", CampMindMath.SaysChance * 1.5f);
        }

        /// <summary>The words for what the one on a trip is doing ("looking round the cave"), or null.</summary>
        internal string TripReport(Pawn p, Job job)
        {
            if (job?.def == CampTripDefOf.Rimfolk_CampExplore && p == tripper)
                return "CC_CampMind_Report_Explore".Translate(PlaceWords(tripPlace, tripLook).Named("PLACE")).Resolve();
            return null;
        }

        /// <summary>The trip's next step for the one on it: to the place and a look round, or to the animal and a try. Null for anyone else.</summary>
        internal Job TripJob(Pawn p, CampHour part)
        {
            if (p != tripper) return null;
            if (!TripOn || part == CampHour.Night || packingFor != null)
            {
                EndTrip();
                return null;
            }
            if (tripKind == CampTripKind.Explore)
            {
                // The place gone (a tree felled, a wreck taken apart), the colony's there now, or no way there: they give it up.
                if (tripLook.HasThing && (tripLook.Thing.Destroyed || !tripLook.Thing.Spawned) || !CampLand.ClearOfColony(map, tripCell)
                    || !p.CanReach(tripCell, PathEndMode.OnCell, Danger.Some))
                {
                    EndTrip();
                    return null;
                }
                var job = JobMaker.MakeJob(CampTripDefOf.Rimfolk_CampExplore, tripCell, tripLook.IsValid ? tripLook : (LocalTargetInfo)tripCell);
                job.locomotionUrgency = LocomotionUrgency.Walk;
                TellTrip(p);
                return Doing(p, CampDoing.Walk, job);
            }
            if (tripKind == CampTripKind.Tame)
            {
                var a = tripLook.Thing as Pawn;
                if (a == null || !Tameable(a) || !CampLand.ClearOfColony(map, a.Position) || !p.CanReach(a, PathEndMode.Touch, Danger.Some))
                {
                    EndTrip();
                    return null;
                }
                TellTrip(p);
                return Doing(p, CampDoing.Animals, JobMaker.MakeJob(CampTripDefOf.Rimfolk_CampTame, a));
            }
            EndTrip();
            return null;
        }
    }
}
