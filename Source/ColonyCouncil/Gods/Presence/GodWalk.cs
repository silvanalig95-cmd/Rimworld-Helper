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
    /// <summary>
    /// A walking god's stay with the colony, saved with it (Gods/Presence/GodWalk.cs): when it began and where, which god,
    /// its work, its temper this stay, what it wants, the place it stood longest, and the small counts that keep it rare.
    /// </summary>
    public class GodWalkState : IExposable
    {
        public int since = -1, map = -1, god = -1;
        public int lastWork = -999999, workDay = -1, worksToday, worksSeen;
        public int temper;
        public int answerDay = -1, answersToday;
        /// <summary>Where it is going or standing now (its Doing line), and the want it stands for.</summary>
        public WalkPlace placeNow = WalkPlace.Open;
        public WalkWant want = WalkWant.None;
        public int wantSince = -1, wants;
        public Thing wantThing;
        public IntVec3 wantCell = IntVec3.Invalid;
        public bool honoured, angered, wantSaid;
        /// <summary>The place it stands now and the one it stood longest, by the hour.</summary>
        public IntVec3 stand = IntVec3.Invalid, best = IntVec3.Invalid;
        public int standHours, bestHours;
        public WalkPlace standPlace = WalkPlace.Open, bestPlace = WalkPlace.Open;
        public int weatherDay = -1, guestsDay = -1, lastAnimalHeal = -999999, lastFiner = -999999;
        public int fled, gifts;
        public bool fledTold, steadyTold;
        /// <summary>A wild animal walking with it, and since when.</summary>
        public Pawn train;
        public int trainSince = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref since, "since", -1);
            Scribe_Values.Look(ref map, "map", -1);
            Scribe_Values.Look(ref god, "god", -1);
            Scribe_Values.Look(ref lastWork, "lastWork", -999999);
            Scribe_Values.Look(ref workDay, "workDay", -1);
            Scribe_Values.Look(ref worksToday, "worksToday");
            Scribe_Values.Look(ref worksSeen, "worksSeen");
            Scribe_Values.Look(ref temper, "temper");
            Scribe_Values.Look(ref answerDay, "answerDay", -1);
            Scribe_Values.Look(ref answersToday, "answersToday");
            Scribe_Values.Look(ref placeNow, "placeNow", WalkPlace.Open);
            Scribe_Values.Look(ref want, "want", WalkWant.None);
            Scribe_Values.Look(ref wantSince, "wantSince", -1);
            Scribe_Values.Look(ref wants, "wants");
            Scribe_References.Look(ref wantThing, "wantThing");
            Scribe_Values.Look(ref wantCell, "wantCell", IntVec3.Invalid);
            Scribe_Values.Look(ref honoured, "honoured");
            Scribe_Values.Look(ref angered, "angered");
            Scribe_Values.Look(ref wantSaid, "wantSaid");
            Scribe_Values.Look(ref stand, "stand", IntVec3.Invalid);
            Scribe_Values.Look(ref best, "best", IntVec3.Invalid);
            Scribe_Values.Look(ref standHours, "standHours");
            Scribe_Values.Look(ref bestHours, "bestHours");
            Scribe_Values.Look(ref standPlace, "standPlace", WalkPlace.Open);
            Scribe_Values.Look(ref bestPlace, "bestPlace", WalkPlace.Open);
            Scribe_Values.Look(ref weatherDay, "weatherDay", -1);
            Scribe_Values.Look(ref guestsDay, "guestsDay", -1);
            Scribe_Values.Look(ref lastAnimalHeal, "lastAnimalHeal", -999999);
            Scribe_Values.Look(ref lastFiner, "lastFiner", -999999);
            Scribe_Values.Look(ref fled, "fled");
            Scribe_Values.Look(ref gifts, "gifts");
            Scribe_Values.Look(ref fledTold, "fledTold");
            Scribe_Values.Look(ref steadyTold, "steadyTold");
            Scribe_References.Look(ref train, "train");
            Scribe_Values.Look(ref trainSince, "trainSince", -1);
        }
    }

    /// <summary>
    /// What a god walking on the map does (docs/gods-walking.md; the player, 5 December 2026: "while she's cool and certainly
    /// having a godly presence, there isn't really any impact"): every shown god on a home map, whatever brought it (the
    /// sacred animal, the sleeper woken, a form risen, the horned reveller), keeps a stay of its own here. In the gods' hour
    /// it goes to its domain's places when it is free (the fields, the sick beds, the walls, the graves, the kitchen fire, the
    /// water...) and its Doing line says what it does there; every few hours it does its domain's work where it stands
    /// (crops grow on, a fever eases, a wall is mended, flowers by a grave, a cold hearth lit, fish on the bank), shown and,
    /// the first time, kept in the colony's book; those near it feel it (awe, wonder, unease, fear) and a firm believer of
    /// another faith wavers; the animals answer (one walks with it, a hurt one heals); its weather comes with it and plants
    /// grow round it; guests of its people are glad and a visitor brings it something; and once it has been here a while it
    /// wants something, shown by where it stands, which done brings a blessing and ignored turns its temper (and, at the
    /// harm budget's rate, a thing broken, a strip of field wilted or someone frightened). Every few seconds near it:
    /// predators leave off hunting, fires steady or go out, the room warms or chills, raiders falter and some run, and the
    /// war's god steadies the colony's fighters. When it goes, the place it stood longest becomes a place people visit and
    /// those who were there share the memory; a wild animal that walked with it may stay. Those who come to it by right-click:
    /// GodWalkAsk.cs. Nothing here makes a new god event (the gods' pacing, GodWill): it is the walking god's own stay.
    /// </summary>
    public static class GodWalk
    {
        public const string PlaceJob = "Rimfolk_GodAtPlace";
        public const string GiftJob = "Rimfolk_GiftBeforeGod";
        public const string NearThought = "Rimfolk_Thought_NearGod";
        public const string GuestThought = "Rimfolk_Thought_GuestGodHere";
        public const string SteadiedHediff = "Rimfolk_GodWalk_Steadied";
        public const string CarriedHediff = "Rimfolk_GodCarried";
        public const string WorkPool = "Rimfolk_Pool_GodWalk_Work";
        public const string WantPool = "Rimfolk_Pool_GodWalk_Want";

        private static int Now => Find.TickManager.TicksGame;

        private static ThingDef Thing(string n) => DefDatabase<ThingDef>.GetNamedSilentFail(n);

        // ================= Which god, walking where =================

        /// <summary>The god a shown avatar is: the stay that brought it (the beast, the stranger, the sleeper), its stay's, else by the name it goes by.</summary>
        public static God GodOf(HediffComp_GodAvatar c)
        {
            var p = c?.Pawn;
            if (p == null || Current.Game == null) return null;
            var b = GodsOnMapBook.Instance;
            if (b != null)
            {
                if (b.beast?.a == p) return b.beast.God;
                if (b.stranger?.x == p) return b.stranger.God;
                if (b.woken == p) return Gods.ById(b.wokenGod);
            }
            if (c.walk != null && c.walk.god >= 0) return Gods.ById(c.walk.god);
            string n = c.godName;
            if (!n.NullOrEmpty())
            {
                var g = Gods.All.FirstOrDefault(x => x != null && Gods.Name(x) == n);
                if (g != null) return g;
            }
            var byLook = Gods.All.Where(x => x != null && (GodShapes.TrueLook(x) == c.look || GodShapes.Look(x) == c.look)).ToList();
            return byLook.Count == 1 ? byLook[0] : null;
        }

        /// <summary>A shown god on a home map, standing on its own feet.</summary>
        private static bool Walking(HediffComp_GodAvatar c, out Pawn p)
        {
            p = c?.Pawn;
            return p != null && c.look != null && !c.disguised && p.Spawned && !p.Dead && !p.Downed && p.Map != null && Homes.IsHome(p.Map);
        }

        /// <summary>The name to put in words: as the colony knows it (GodAvatar.ShownName).</summary>
        internal static string NameOf(HediffComp_GodAvatar c) => GodAvatar.ShownName(c?.Pawn) ?? c?.Name ?? "";

        private static bool Night(Map map) => map.skyManager.CurSkyGlow < 0.35f;

        // ================= The gods' hour =================

        /// <summary>The gods' hour (GodsOnMapBook.Hourly): each walking god's stay.</summary>
        internal static void Hourly(int now)
        {
            if (!GodAvatar.Any) return;
            foreach (var c in GodAvatar.All.ToList())
            {
                if (!Walking(c, out var p)) continue;
                try
                {
                    One(c, p, now);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: a walking god's hour", e);
                }
            }
        }

        private static void One(HediffComp_GodAvatar c, Pawn p, int now)
        {
            var s = c.walk;
            var map = p.Map;
            var god = GodOf(c);
            if (s.since < 0 || s.map != map.uniqueID)
            {
                s.since = now;
                s.map = map.uniqueID;
            }
            if (god != null) s.god = god.id;
            string domain = c.look.Domain;
            Stand(s, p);
            Wants(c, p, god, domain, now);
            Go(c, p, domain, now);
            Work(c, p, god, domain, now);
            Felt(c, p, god, now);
            Animals(c, p, domain, now);
            Land(c, p, domain, now);
            Guests(c, p, god, now);
        }

        /// <summary>The place it stands now, by the hour; the place it stood longest kept (point 10).</summary>
        private static void Stand(GodWalkState s, Pawn p)
        {
            var pos = p.Position;
            if (s.stand.IsValid && pos.InHorDistOf(s.stand, GodWalkMath.AtPlaceCells)) s.standHours++;
            else
            {
                s.stand = pos;
                s.standHours = 1;
                s.standPlace = p.CurJobDef?.defName == PlaceJob ? s.placeNow : WalkPlace.Open;
            }
            if (GodWalkMath.Better(s.standHours, s.bestHours))
            {
                s.best = s.stand;
                s.bestHours = s.standHours;
                s.bestPlace = s.standPlace;
            }
        }

        // ================= 1. Its places =================

        /// <summary>It is free to go where it likes: wandering, not leaving, not led or following or kept by anyone.</summary>
        private static bool Free(Pawn p, int now)
        {
            if (p.InMentalState || p.Drafted || p.GetLord() != null || p.Faction != null && p.Faction.IsPlayer) return false;
            int exit = p.mindState?.exitMapAfterTick ?? -1;
            if (exit >= 0 && now >= exit - GenDate.TicksPerHour * 2) return false;
            var d = p.CurJobDef;
            return d == null || d == JobDefOf.GotoWander || d == JobDefOf.Wait_Wander || d == JobDefOf.Wait_MaintainPosture;
        }

        /// <summary>When free, it sets out for one of its places (or the place it wants something done), and stays there a few hours.</summary>
        private static void Go(HediffComp_GodAvatar c, Pawn p, string domain, int now)
        {
            var s = c.walk;
            if (!Free(p, now)) return;
            WalkPlace kind;
            Thing thing = null;
            IntVec3 cell = IntVec3.Invalid;
            if (s.want != WalkWant.None && (s.wantThing != null && s.wantThing.Spawned || s.wantCell.IsValid))
            {
                kind = WalkPlace.Want;
                thing = s.wantThing != null && s.wantThing.Spawned ? s.wantThing : null;
                cell = thing?.Position ?? s.wantCell;
                if (!Reach(p, ref cell)) return;
            }
            else
            {
                if (!Rand.Chance(GodWalkMath.GoChance)) return;
                bool powered = Ages.Ours >= WorldAge.Industrial;
                kind = GodWalkMath.ForAge(GodWalkMath.PlaceOf(domain, Night(p.Map)), powered);
                if (!PlaceFor(p, kind, out cell, out thing))
                {
                    kind = WalkPlace.Open;
                    if (!PlaceFor(p, kind, out cell, out thing)) return;
                }
            }
            try
            {
                var def = DefDatabase<JobDef>.GetNamedSilentFail(PlaceJob);
                if (def == null) return;
                var job = JobMaker.MakeJob(def, cell, thing);
                job.count = Rand.RangeInclusive(GodWalkMath.StayHoursMin, GodWalkMath.StayHoursMax) * GenDate.TicksPerHour;
                job.locomotionUrgency = LocomotionUrgency.Walk;
                job.expiryInterval = job.count + GenDate.TicksPerHour * 2;
                s.placeNow = kind;
                p.jobs.StartJob(job, JobCondition.InterruptForced);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a walking god going to its place", e);
            }
        }

        /// <summary>A place of its kind on the map for it to reach: the cell, and the thing it stands by (a bed, a bench, a grave), when there is one.</summary>
        private static bool PlaceFor(Pawn god, WalkPlace kind, out IntVec3 cell, out Thing thing)
        {
            cell = IntVec3.Invalid;
            thing = null;
            var map = god.Map;
            var mine = map.listerBuildings.allBuildingsColonist;
            switch (kind)
            {
                case WalkPlace.Fields:
                {
                    var zone = map.zoneManager.AllZones.OfType<Zone_Growing>().Where(z => z.cells.Count > 0).RandomElementWithFallback();
                    if (zone == null) return false;
                    cell = zone.cells.RandomElement();
                    thing = cell.GetPlant(map);
                    break;
                }
                case WalkPlace.SickBed:
                    thing = map.mapPawns.FreeColonistsSpawned.Where(x => x.InBed() && (HealthAIUtility.ShouldSeekMedicalRest(x) || x.health.HasHediffsNeedingTend())).RandomElementWithFallback()
                        ?.CurrentBed();
                    break;
                case WalkPlace.Walls:
                    thing = mine.Where(b => b.Spawned && (b.def.IsWall && b.def.useHitPoints || b is Building_TurretGun)).RandomElementWithFallback();
                    break;
                case WalkPlace.Workshop:
                    thing = mine.Where(b => b.Spawned && b is Building_WorkTable).RandomElementWithFallback();
                    break;
                case WalkPlace.Road:
                    cell = PlaySpots.GateCell(map, god);
                    break;
                case WalkPlace.Graves:
                    thing = mine.Where(b => b.Spawned && b is Building_Grave g && g.HasCorpse).RandomElementWithFallback();
                    break;
                case WalkPlace.Dark:
                    if (!CellFinder.TryFindRandomCellNear(god.Position, map, 40, x => map.areaManager.Home[x] && x.Roofed(map) && x.Standable(map) && map.glowGrid.GroundGlowAt(x) < 0.3f,
                            out cell))
                        return false;
                    break;
                case WalkPlace.Hearth:
                    thing = Hearths(map).RandomElementWithFallback();
                    break;
                case WalkPlace.Trees:
                    if (!CellFinder.TryFindRandomCellNear(god.Position, map, 40, x => x.GetPlant(map)?.def.plant?.IsTree == true && !x.Fogged(map), out cell)) return false;
                    thing = cell.GetPlant(map);
                    break;
                case WalkPlace.Water:
                    if (!CellFinder.TryFindRandomCellNear(god.Position, map, 50, x => x.GetTerrain(map)?.IsWater == true && !x.Fogged(map), out cell)) return false;
                    break;
                case WalkPlace.Machines:
                    thing = mine.Where(b => b.Spawned && (b.TryGetComp<CompPowerTrader>() != null || b.TryGetComp<CompPowerPlant>() != null)).RandomElementWithFallback();
                    break;
                case WalkPlace.Empty:
                    if (!CellFinder.TryFindRandomCellNear(god.Position, map, 30,
                            x => x.Standable(map) && !x.Roofed(map) && !x.Fogged(map) && !map.areaManager.Home[x] && map.thingGrid.ThingsListAtFast(x).Count == 0, out cell))
                        return false;
                    break;
                case WalkPlace.Herd:
                    thing = map.mapPawns.AllPawnsSpawned.Where(x => x != god && x.RaceProps.Animal && x.Faction == null && !x.Dead && !x.Downed && !GodAvatar.Is(x)
                                                                    && !x.HostileTo(Faction.OfPlayer)).RandomElementWithFallback();
                    if (thing != null && CellFinder.TryFindRandomCellNear(thing.Position, map, 6, x => x.Standable(map), out var near)) cell = near;
                    break;
                default:
                    if (!CellFinder.TryFindRandomCellNear(god.Position, map, 25, x => x.Standable(map) && !x.Roofed(map) && !x.Fogged(map), out cell)) return false;
                    break;
            }
            if (thing != null && !cell.IsValid) cell = thing.Position;
            return Reach(god, ref cell);
        }

        /// <summary>The colony's hearths: a fire that burns fuel and warms (a campfire, a fireplace, a brazier, a stove of the old kind).</summary>
        internal static IEnumerable<Building> Hearths(Map map) =>
            map.listerBuildings.allBuildingsColonist.Where(b => b.Spawned && b.GetComp<CompRefuelable>() != null && (b.GetComp<CompHeatPusher>() != null || b.GetComp<CompFireOverlay>() != null));

        /// <summary>A standable cell at or near <paramref name="cell"/> the god can walk to (a few tries; a room shut by doors is out of a beast's reach).</summary>
        private static bool Reach(Pawn god, ref IntVec3 cell)
        {
            var map = god.Map;
            if (!cell.IsValid || !cell.InBounds(map)) return false;
            int tries = 0;
            foreach (var x in GenRadial.RadialCellsAround(cell, 5f, true))
            {
                if (!x.InBounds(map) || !x.Standable(map) || x.Fogged(map)) continue;
                if (god.CanReach(x, PathEndMode.OnCell, Danger.Some))
                {
                    cell = x;
                    return true;
                }
                if (++tries >= 6) break;
            }
            return false;
        }

        /// <summary>Its Doing line: going to its place, or what it does there (by the place, the thing it stands by, the want it stands for).</summary>
        internal static string Doing(Pawn p, Job job)
        {
            var c = GodAvatar.Of(p);
            var s = c?.walk;
            if (s == null || job == null) return "CC_GodW_At_Open".Translate().Resolve();
            bool there = job.targetA.IsValid && p.Position.InHorDistOf(job.targetA.Cell, GodWalkMath.AtPlaceCells);
            var t = job.targetB.Thing;
            string what = t != null ? (t is Corpse corpse ? corpse.InnerPawn?.LabelShort ?? t.LabelNoCount : t.LabelNoCount) : null;
            if (s.placeNow == WalkPlace.Want && s.want != WalkWant.None)
            {
                what ??= ("CC_GodW_Thing_Want_" + s.want).Translate().Resolve();
                return (there ? "CC_GodW_At_Want_" + s.want : "CC_GodW_Going_Want").Translate(what.Named("THING")).Resolve();
            }
            what ??= ("CC_GodW_Thing_" + s.placeNow).Translate().Resolve();
            return (there ? "CC_GodW_At_" + s.placeNow : "CC_GodW_Going_" + s.placeNow).Translate(what.Named("THING")).Resolve();
        }

        // ================= 2. Its work where it stays =================

        private sealed class Done
        {
            public string key;
            public IntVec3 at;
            public string who, what;
            public bool dark;
        }

        /// <summary>Every few hours (a few times a day at most) its domain's work where it stands, shown, and the first of each kind in a stay kept in the book.</summary>
        private static void Work(HediffComp_GodAvatar c, Pawn p, God god, string domain, int now)
        {
            var s = c.walk;
            int day = now / GenDate.TicksPerDay;
            if (s.workDay != day)
            {
                s.workDay = day;
                s.worksToday = 0;
            }
            if (!GodWalkMath.WorkDue((now - s.lastWork) / GenDate.TicksPerHour, s.worksToday)) return;
            var d = DoWork(p, domain);
            if (d == null) return;
            s.lastWork = now;
            s.worksToday++;
            var map = p.Map;
            string name = NameOf(c);
            string text = ("CC_GodW_Work_" + d.key).Translate(name.Named("GOD"), (d.who ?? "").Named("PAWN"), (d.what ?? "").Named("THING")).Resolve().CapitalizeFirst();
            // Shown where it happened every time; told and kept in the book the first time of each kind in a stay.
            Fx(c, god, map, d.at, d.dark);
            if (!First(s, d.key)) return;
            Tell.FromGod(NewsKind.Land, map, text, new LookTargets(d.at, map), MessageTypeDefOf.PositiveEvent);
            var seer = GodsOnMapWords.Seer(map, d.at, 30f);
            if (god != null)
                GodsOnMapWords.Saw(god, map, d.at, GodActKind.Act, seer, "CC_GodW_Saw_Work_" + d.key, name.Named("GOD"), (d.who ?? "").Named("PAWN"), (d.what ?? "").Named("THING"));
            if (seer != null)
            {
                // apart: said aloud by the one who saw it, to nobody in particular.
                string line = Flavor.FromPool(WorkPool, seer, null, null, domain.ToLowerInvariant());
                if (!line.NullOrEmpty()) Speech.Say(seer, line.Replace("{NAME}", name));
            }
        }

        /// <summary>The first of this work in the stay (noted as seen).</summary>
        private static bool First(GodWalkState s, string key)
        {
            int bit = GodWalkMath.WorkBit(key);
            bool first = !GodWalkMath.Booked(s.worksSeen, bit);
            s.worksSeen = GodWalkMath.Book(s.worksSeen, bit);
            return first;
        }

        /// <summary>Its domain's work at the place it stands, or null when there is nothing for it to do there.</summary>
        private static Done DoWork(Pawn god, string domain)
        {
            var map = god.Map;
            var at = god.Position;
            switch (domain)
            {
                case "Harvest": return Grow(map, at, true, GodWalkMath.CropsOn, "Harvest");
                case "Wild": return Grow(map, at, false, GodWalkMath.WildOn, "Wild");
                case "Storm": return map.weatherManager.RainRate > 0.1f ? Grow(map, at, false, GodWalkMath.RainOn, "Storm") : null;
                case "Healing": return Heal(map, at);
                case "Hunt": return AnimalHealed(map, at, null);
                case "War": return Mend(map, at, b => b.def.IsWall || b.def.IsDoor || b is Building_TurretGun, "War");
                case "Craft": return Mend(map, at, b => b.def.building != null && !b.def.IsWall, "Craft");
                case "Way": return Rest(map, at, false);
                case "Dead": return Graves(map, at);
                case "Night": return Night(map) ? Rest(map, at, true) : null;
                case "Hearth": return Hearth(map, at);
                case "Waters": return Fish(map, at);
                case "Machine": return Machine(map, at) ?? Mend(map, at, b => b.TryGetComp<CompPowerTrader>() != null, "MachineMend");
                case "Void": return Clear(map, at);
                default: return null;
            }
        }

        private static Done Grow(Map map, IntVec3 at, bool crops, float by, string key)
        {
            int n = 0;
            IntVec3 first = IntVec3.Invalid;
            string what = null;
            foreach (var cell in GenRadial.RadialCellsAround(at, GodWalkMath.WorkCells, true))
            {
                if (!cell.InBounds(map)) continue;
                var pl = cell.GetPlant(map);
                if (pl?.def.plant == null || pl.Growth >= 0.98f || pl.LifeStage == PlantLifeStage.Sowing || pl.Blighted) continue;
                bool field = map.zoneManager.ZoneAt(cell) is Zone_Growing;
                if (crops != field) continue;
                pl.Growth = Mathf.Min(1f, pl.Growth + by);
                pl.DirtyMapMesh(map);
                if (!first.IsValid)
                {
                    first = cell;
                    what = pl.def.label;
                }
                if (++n >= GodWalkMath.PlantsAWork) break;
            }
            return n == 0 ? null : new Done { key = key, at = first, what = what };
        }

        private static Done Heal(Map map, IntVec3 at)
        {
            foreach (var x in map.mapPawns.AllPawnsSpawned.Where(x => x.RaceProps.Humanlike && !x.Dead && x.Position.InHorDistOf(at, GodWalkMath.WorkCells + 4f)
                                                                     && (x.Faction == Faction.OfPlayer || !x.HostileTo(Faction.OfPlayer)))
                         .OrderByDescending(x => x.Faction == Faction.OfPlayer ? 1 : 0).ToList())
            {
                var ill = x.health.hediffSet.hediffs.Where(h => h != null && h.Visible && h.def.makesSickThought && !(h is Hediff_Injury) && h.def.lethalSeverity > 0f)
                    .OrderByDescending(h => h.Severity).FirstOrDefault();
                if (ill != null)
                {
                    ill.Severity = Mathf.Max(0.01f, ill.Severity * (1f - GodWalkMath.IllnessEased));
                    return new Done { key = "Healing", at = x.Position, who = x.LabelShort, what = ill.LabelBase };
                }
                var wound = x.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(i => !i.IsPermanent()).OrderByDescending(i => i.Severity).FirstOrDefault();
                if (wound != null)
                {
                    wound.Heal(GodWalkMath.WoundClosed);
                    return new Done { key = "HealingWound", at = x.Position, who = x.LabelShort, what = wound.Label };
                }
            }
            return null;
        }

        /// <summary>A hurt animal near it heals (the hunt's work; any god's, now and then, for the animals' answer).</summary>
        private static Done AnimalHealed(Map map, IntVec3 at, Pawn god)
        {
            foreach (var a in map.mapPawns.AllPawnsSpawned)
            {
                if (a == god || !a.RaceProps.Animal || a.Dead || GodAvatar.Is(a) || !a.Position.InHorDistOf(at, GodWalkMath.WorkCells + 6f)) continue;
                var wound = a.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(i => !i.IsPermanent()).OrderByDescending(i => i.Severity).FirstOrDefault();
                if (wound == null) continue;
                foreach (var i in a.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(i => !i.IsPermanent()).Take(3).ToList())
                    i.Heal(i.Severity);
                return new Done { key = "Hunt", at = a.Position, who = a.LabelShort };
            }
            return null;
        }

        private static Done Mend(Map map, IntVec3 at, Func<Building, bool> which, string key)
        {
            int n = 0;
            IntVec3 first = IntVec3.Invalid;
            string what = null;
            foreach (var b in map.listerBuildings.allBuildingsColonist.Where(b => b.Spawned && b.def.useHitPoints && b.HitPoints < b.MaxHitPoints * 0.95f
                                                                                && b.Position.InHorDistOf(at, GodWalkMath.WorkCells + 2f) && which(b)).Take(GodWalkMath.MendedAtMost).ToList())
            {
                b.HitPoints = Mathf.Min(b.MaxHitPoints, b.HitPoints + Mathf.CeilToInt(b.MaxHitPoints * GodWalkMath.Mended));
                if (!first.IsValid)
                {
                    first = b.Position;
                    what = b.LabelNoCount;
                }
                n++;
            }
            return n == 0 ? null : new Done { key = key, at = first, what = what };
        }

        private static Done Machine(Map map, IntVec3 at)
        {
            var b = map.listerBuildings.allBuildingsColonist.FirstOrDefault(x => x.Spawned && x.Position.InHorDistOf(at, GodWalkMath.WorkCells + 6f)
                                                                                 && x.GetComp<CompBreakdownable>()?.BrokenDown == true);
            if (b == null) return null;
            b.GetComp<CompBreakdownable>().Notify_Repaired();
            return new Done { key = "Machine", at = b.Position, what = b.LabelNoCount };
        }

        /// <summary>The way's god: a traveller walking by rests as they go; the night's: a sleeper near it sleeps deeper.</summary>
        private static Done Rest(Map map, IntVec3 at, bool sleepers)
        {
            foreach (var x in map.mapPawns.AllPawnsSpawned)
            {
                if (!x.RaceProps.Humanlike || x.Dead || x.needs?.rest == null || !x.Position.InHorDistOf(at, GodWalkMath.WorkCells + 6f)) continue;
                if (x.Faction != Faction.OfPlayer && x.HostileTo(Faction.OfPlayer)) continue;
                if (sleepers ? x.Awake() : !x.Awake() || x.pather == null || !x.pather.Moving) continue;
                if (x.needs.rest.CurLevelPercentage > 0.8f) continue;
                x.needs.rest.CurLevel = Mathf.Min(x.needs.rest.MaxLevel, x.needs.rest.CurLevel + (sleepers ? GodWalkMath.SleepDeeper : GodWalkMath.Rested));
                return new Done { key = sleepers ? "Night" : "Way", at = x.Position, who = x.LabelShort };
            }
            return null;
        }

        /// <summary>The dead's god: flowers come up beside a grave near it.</summary>
        private static Done Graves(Map map, IntVec3 at)
        {
            var grave = map.listerBuildings.allBuildingsColonist.Where(b => b.Spawned && b is Building_Grave g && g.HasCorpse && b.Position.InHorDistOf(at, GodWalkMath.WorkCells + 4f))
                .RandomElementWithFallback();
            if (grave == null) return null;
            var c = new TouchContext(null, map, grave.Position, new List<Pawn>(), null, false, TouchTier.Small, false);
            if (!GodTouchEffects.Plants(c, GodTouchEffects.Flowers(), 1.9f, 2, 1f)) return null;
            string who = (grave as Building_Grave)?.Corpse?.InnerPawn?.LabelShort;
            return new Done { key = who.NullOrEmpty() ? "DeadAny" : "Dead", at = grave.Position, who = who };
        }

        /// <summary>The hearth's god: a cold fire near it lights again; a low one is filled.</summary>
        private static Done Hearth(Map map, IntVec3 at)
        {
            var fire = Hearths(map).Where(b => b.Position.InHorDistOf(at, GodWalkMath.WorkCells + 4f)).Select(b => b.GetComp<CompRefuelable>())
                .Where(r => r != null && r.FuelPercentOfMax < 0.5f).OrderBy(r => r.Fuel).FirstOrDefault();
            if (fire == null) return null;
            bool cold = !fire.HasFuel;
            fire.Refuel(fire.GetFuelCountToFullyRefuel());
            return new Done { key = cold ? "HearthLit" : "Hearth", at = fire.parent.Position, what = fire.parent.LabelNoCount };
        }

        /// <summary>The waters' god: fish left on the bank by the water near it (Odyssey's fish); without them, the plants by the water grow on.</summary>
        private static Done Fish(Map map, IntVec3 at)
        {
            IntVec3 water = IntVec3.Invalid;
            foreach (var x in GenRadial.RadialCellsAround(at, GodWalkMath.WorkCells + 2f, true))
                if (x.InBounds(map) && x.GetTerrain(map)?.IsWater == true)
                {
                    water = x;
                    break;
                }
            if (!water.IsValid) return null;
            var d = GodTouchEffects.Fishes().RandomElementWithFallback();
            if (d == null) return Grow(map, water, false, GodWalkMath.WildOn, "WatersGreen");
            var bank = CellFinder.StandableCellNear(water, map, 3f);
            if (!bank.IsValid) return null;
            var t = ThingMaker.MakeThing(d);
            t.stackCount = Math.Min(d.stackLimit, Rand.RangeInclusive(3, 7));
            if (!GenPlace.TryPlaceThing(t, bank, map, ThingPlaceMode.Near, out var placed) || placed == null) return null;
            return new Done { key = "Waters", at = placed.Position, what = placed.LabelNoCount };
        }

        /// <summary>The void's god: the dirt and filth round it gone, the ground bare.</summary>
        private static Done Clear(Map map, IntVec3 at)
        {
            int n = 0;
            foreach (var x in GenRadial.RadialCellsAround(at, GodWalkMath.WorkCells, true))
            {
                if (!x.InBounds(map)) continue;
                var list = map.thingGrid.ThingsListAtFast(x);
                for (int i = list.Count - 1; i >= 0 && n < GodWalkMath.FilthCleared; i--)
                    if (list[i] is Filth f)
                    {
                        f.Destroy();
                        n++;
                    }
                if (n >= GodWalkMath.FilthCleared) break;
            }
            return n == 0 ? null : new Done { key = "Void", at = at };
        }

        /// <summary>A craft or machine god stands near someone making something: the piece comes out a step finer (GodWalkPatches).</summary>
        internal static HediffComp_GodAvatar CraftGodNear(Pawn maker)
        {
            if (maker?.Map == null) return null;
            foreach (var c in GodAvatar.All)
            {
                if (!Walking(c, out var p) || p.Map != maker.Map) continue;
                string d = c.look.Domain;
                if ((d == "Craft" || d == "Machine") && p.Position.InHorDistOf(maker.Position, GodWalkMath.WorkCells)
                    && Find.TickManager.TicksGame - c.walk.lastFiner >= GodWalkMath.FinerGapHours * GenDate.TicksPerHour) return c;
            }
            return null;
        }

        /// <summary>The piece made beside it came out finer: a word over the maker and a line in the news.</summary>
        internal static void Finer(HediffComp_GodAvatar c, Pawn maker, QualityCategory q)
        {
            var map = maker.Map;
            c.walk.lastFiner = Find.TickManager.TicksGame;
            Fx(c, GodOf(c), map, maker.Position, false);
            Tell.FromGod(NewsKind.Land, map,
                "CC_GodW_Work_Finer".Translate(NameOf(c).Named("GOD"), maker.LabelShort.Named("PAWN"), q.GetLabel().Named("QUALITY")).Resolve().CapitalizeFirst(), new LookTargets(maker),
                MessageTypeDefOf.PositiveEvent);
        }

        /// <summary>The god's look where it did something: its own (GodTouchFx, Quiet Wonders' first), else its domain's, else the game's.</summary>
        internal static void Fx(HediffComp_GodAvatar c, God god, Map map, IntVec3 at, bool dark)
        {
            if (map == null || !at.IsValid || map != Find.CurrentMap) return;
            try
            {
                if (god != null && Array.IndexOf(QWGodsMath.Gods, god.Key) >= 0)
                {
                    GodTouchFx.Show(god, map, at, TouchTier.Small, dark);
                    return;
                }
                var v = at.ToVector3Shifted();
                int qw = dark ? QWGodFx.Scatter(map, QWGodsMath.Dark(god?.Key, c.look.Domain), v, 4, 1.2f, c.ColorB) : QWGodFx.Domain(map, c.look.Domain, v, 4, 1.2f, c.ColorA);
                if (qw > 0) return;
                if (dark) FleckMaker.ThrowSmoke(v, map, 1.2f);
                else FleckMaker.ThrowLightningGlow(v, map, 0.9f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a walking god's look", e);
            }
        }

        // ================= 4. Those near it =================

        /// <summary>
        /// Those of the colony near it who can see it feel it for half a day (awe, wonder, unease, fear by how they stand toward
        /// it and its temper), and a firm believer of another faith wavers a little; its devout grow steadier.
        /// </summary>
        private static void Felt(HediffComp_GodAvatar c, Pawn p, God god, int now)
        {
            var def = DefDatabase<ThoughtDef>.GetNamedSilentFail(NearThought);
            if (def == null) return;
            var map = p.Map;
            int temper = Temper(c, god, map);
            foreach (var x in map.mapPawns.FreeColonistsSpawned)
            {
                if (!Worship.Ours(x) || !x.Awake() || x.needs?.mood == null || !x.Position.InHorDistOf(p.Position, GodWalkMath.FeltCells)
                    || !GenSight.LineOfSight(x.Position, p.Position, map, true))
                    continue;
                var stance = GodTouch.StanceOf(x, god);
                int stage = GodWalkMath.NearStage(GodWalkMath.Near(stance, temper));
                if (stage >= 0) CouncilGameComponent.GiveThought(x, def, stage: stage);
                if (!Faiths.On || x.ideo == null || x.Ideo == null) continue;
                float w = GodWalkMath.Waver(stance, x.ideo.Certainty, god != null && !god.ideos.Contains(x.Ideo));
                if (w > 0f) Faiths.Steady(x, w);
                else if (w < 0f) Faiths.Shake(x, -w);
            }
        }

        /// <summary>Its temper now: this stay's and the colony's standing with it.</summary>
        internal static int Temper(HediffComp_GodAvatar c, God god, Map map) => GodWalkMath.TemperNow(c.walk.temper, god == null ? 0f : Gods.FavourValue(god, map));

        // ================= 5. The animals =================

        /// <summary>An animal near it takes to walking with it for a while (its train); a wild one that walked with it long may stay; a hurt one heals.</summary>
        private static void Animals(HediffComp_GodAvatar c, Pawn p, string domain, int now)
        {
            var s = c.walk;
            var map = p.Map;
            if (s.train != null && (s.train.Dead || !s.train.Spawned || s.train.Map != map || s.train.Faction != null && s.train.Faction.IsPlayer))
            {
                s.train = null;
                s.trainSince = -1;
            }
            // The train: an animal near it follows it for an hour; a wild one keeps on with it.
            Pawn a = s.train;
            if (a == null && Rand.Chance(GodWalkMath.TrainChance(domain)))
                a = map.mapPawns.AllPawnsSpawned.Where(x => x != p && x.RaceProps.Animal && !x.Dead && !x.Downed && x.Awake() && !GodAvatar.Is(x) && !SacredAnimal.IsKin(x)
                                                         && !x.InMentalState && !x.HostileTo(Faction.OfPlayer) && x.Position.InHorDistOf(p.Position, 16f)
                                                         && (x.CurJob == null || x.CurJob.def.casualInterruptible) && !(x.roping?.IsRoped ?? false))
                    .RandomElementWithFallback();
            if (a != null && !(a.CurJobDef == JobDefOf.FollowClose && a.CurJob?.targetA.Thing == p) && !a.Downed && !a.InMentalState && a.Awake()
                && (a.CurJob == null || a.CurJob.def.casualInterruptible))
            {
                try
                {
                    var j = JobMaker.MakeJob(JobDefOf.FollowClose, p);
                    j.followRadius = 4f;
                    j.expiryInterval = GenDate.TicksPerHour;
                    j.checkOverrideOnExpire = true;
                    j.locomotionUrgency = LocomotionUrgency.Walk;
                    a.jobs.StartJob(j, JobCondition.InterruptForced);
                    if (a.Faction == null && s.train == null)
                    {
                        s.train = a;
                        s.trainSince = now;
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: an animal walking with a god", e);
                }
            }
            // A hurt animal near it heals, twice a day at most.
            if (now - s.lastAnimalHeal >= GodWalkMath.AnimalHealHours * GenDate.TicksPerHour && domain != "Hunt")
            {
                var d = AnimalHealed(map, p.Position, p);
                if (d != null)
                {
                    s.lastAnimalHeal = now;
                    Fx(c, GodOf(c), map, d.at, false);
                    if (First(s, d.key))
                        Tell.FromGod(NewsKind.Land, map, "CC_GodW_Work_Hunt".Translate(NameOf(c).Named("GOD"), d.who.Named("PAWN")).Resolve().CapitalizeFirst(),
                            new LookTargets(d.at, map), MessageTypeDefOf.PositiveEvent);
                }
            }
        }

        // ================= 6. The land and the air =================

        /// <summary>Its weather comes with it (once a day at most), and the plants round it grow on a little each hour (the green domains).</summary>
        private static void Land(HediffComp_GodAvatar c, Pawn p, string domain, int now)
        {
            var s = c.walk;
            var map = p.Map;
            int day = now / GenDate.TicksPerDay;
            if (s.weatherDay != day && Rand.Chance(GodWalkMath.WeatherHourChance))
            {
                var wm = map.weatherManager;
                bool freezing = map.mapTemperature.OutdoorTemp < 0f;
                bool raining = wm.RainRate > 0.1f || wm.SnowRate > 0.1f;
                bool dry = map.weatherManager.curWeather?.rainRate <= 0f && map.mapTemperature.OutdoorTemp > 10f;
                string name = GodWalkMath.WeatherOf(domain, freezing, raining, Night(map), dry);
                var w = name == null ? null : DefDatabase<WeatherDef>.GetNamedSilentFail(name);
                // Never over a weather a god's presence holds (the sky kept clear) or a weather already as it would bring.
                if (w != null && wm.curWeather != w && GodPresenceOwn.EffectOn(map, out _, out _) != PresenceEffect.HighSky)
                {
                    s.weatherDay = day;
                    try
                    {
                        wm.TransitionTo(w);
                        Tell.FromGod(NewsKind.Land, map, "CC_GodW_Weather".Translate(NameOf(c).Named("GOD"), w.label.Named("WEATHER")).Resolve().CapitalizeFirst(),
                            new LookTargets(p), MessageTypeDefOf.NeutralEvent);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("gods: a walking god's weather", e);
                    }
                }
            }
            float grow = GodWalkMath.HourlyGrowth(domain);
            if (grow <= 0f) return;
            foreach (var cell in GenRadial.RadialCellsAround(p.Position, GodWalkMath.GrowCells, true))
            {
                if (!cell.InBounds(map)) continue;
                var pl = cell.GetPlant(map);
                if (pl?.def.plant == null || pl.Growth >= 0.99f || pl.Blighted || pl.LifeStage == PlantLifeStage.Sowing) continue;
                pl.Growth = Mathf.Min(1f, pl.Growth + grow);
            }
        }

        // ================= 7. Guests =================

        /// <summary>Guests of its people are glad of it (once a day), and now and then a visitor near it walks over and brings it something.</summary>
        private static void Guests(HediffComp_GodAvatar c, Pawn p, God god, int now)
        {
            var s = c.walk;
            var map = p.Map;
            var guests = map.mapPawns.AllPawnsSpawned.Where(x => x.RaceProps.Humanlike && !x.Dead && !x.Downed && x.Faction != null && !x.Faction.IsPlayer && !x.IsPrisoner
                                                               && !x.HostileTo(Faction.OfPlayer) && x.GetLord() != null).ToList();
            if (guests.Count == 0) return;
            int day = now / GenDate.TicksPerDay;
            var glad = DefDatabase<ThoughtDef>.GetNamedSilentFail(GuestThought);
            if (god != null && glad != null && s.guestsDay != day)
            {
                s.guestsDay = day;
                foreach (var x in guests.Where(x => god.factions.Contains(x.Faction) && x.needs?.mood != null))
                    CouncilGameComponent.GiveThought(x, glad);
            }
            if (s.gifts >= GodWalkMath.GiftsAStay || !Rand.Chance(GodWalkMath.GiftChance)) return;
            var giver = guests.Where(x => x.Awake() && !x.InMentalState && x.Position.InHorDistOf(p.Position, 40f) && (x.CurJob == null || x.CurJob.def.casualInterruptible)
                                          && x.inventory?.innerContainer != null && x.inventory.innerContainer.Any(Giftable) && x.CanReach(p, PathEndMode.Touch, Danger.Some))
                .OrderByDescending(x => god != null && god.factions.Contains(x.Faction) ? 1 : 0).ThenBy(x => x.Position.DistanceToSquared(p.Position)).FirstOrDefault();
            var def = DefDatabase<JobDef>.GetNamedSilentFail(GiftJob);
            if (giver == null || def == null) return;
            s.gifts++;
            try
            {
                var job = JobMaker.MakeJob(def, p);
                job.expiryInterval = GenDate.TicksPerHour;
                giver.jobs.StartJob(job, JobCondition.InterruptForced, null, true);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a visitor's gift to a god", e);
            }
        }

        /// <summary>Something a visitor might give: an item, not a weapon or a drug, of some small worth.</summary>
        internal static bool Giftable(Thing t) => t != null && t.def.category == ThingCategory.Item && !t.def.IsWeapon && !t.def.IsDrug && !t.def.IsCorpse && t.MarketValue > 0.5f;

        /// <summary>The visitor laid it before the god: it takes it in a light, the visitor's people think the better of the colony that hosts it.</summary>
        internal static void Given(Pawn giver, Pawn god, Thing gift)
        {
            var c = GodAvatar.Of(god);
            if (c == null || giver?.Map == null || gift == null) return;
            var map = giver.Map;
            string label = gift.LabelShort;
            var at = gift.Spawned ? gift.Position : god.Position;
            Fx(c, GodOf(c), map, at, false);
            if (gift.Spawned) gift.Destroy();
            try
            {
                if (giver.Faction != null && !giver.Faction.IsPlayer && !giver.Faction.HostileTo(Faction.OfPlayer)) giver.Faction.TryAffectGoodwillWith(Faction.OfPlayer, 2, false, false);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a visitor's people and a god", e);
            }
            Tell.FromGod(NewsKind.Land, map,
                "CC_GodW_Gift".Translate(giver.LabelShort.Named("PAWN"), (giver.Faction?.Name ?? "").Named("FACTION"), label.Named("THING"), NameOf(c).Named("GOD")).Resolve().CapitalizeFirst(),
                new LookTargets(god), MessageTypeDefOf.PositiveEvent);
        }

        // ================= 8. What it wants =================

        /// <summary>
        /// Once it has been here a while, it wants something (twice a stay at most), shown by where it stands and said by
        /// someone who sees it; done, a blessing on those near and its temper warmer; left too long, its temper turns and, at the
        /// harm budget's rate and once a stay, it breaks a thing, wilts a strip of field or frightens someone near it.
        /// </summary>
        private static void Wants(HediffComp_GodAvatar c, Pawn p, God god, string domain, int now)
        {
            var s = c.walk;
            var map = p.Map;
            if (s.want == WalkWant.None)
            {
                if (god == null || s.wants >= GodWalkMath.WantsAStay || now - s.since < GodWalkMath.WantAfterHours * GenDate.TicksPerHour) return;
                if (now - s.wantSince < GodWalkMath.WantAfterHours * GenDate.TicksPerHour) return;
                Choose(c, p, god, domain, now);
                return;
            }
            var state = GodWalkMath.Want(WantDone(s, god, map), (now - s.wantSince) / GenDate.TicksPerHour);
            if (state == GodWalkMath.WantState.Waiting)
            {
                if (!s.wantSaid) SayWant(c, p);
                return;
            }
            var want = s.want;
            var at = s.wantThing != null && s.wantThing.Spawned ? s.wantThing.Position : s.wantCell.IsValid ? s.wantCell : p.Position;
            s.want = WalkWant.None;
            s.wantThing = null;
            s.wantCell = IntVec3.Invalid;
            s.wantSince = now;
            s.honoured = false;
            if (p.CurJobDef?.defName == PlaceJob && s.placeNow == WalkPlace.Want) p.jobs.EndCurrentJob(JobCondition.Succeeded);
            if (state == GodWalkMath.WantState.Done) WantMet(c, p, god, want, at);
            else WantIgnored(c, p, god, want, at, now);
        }

        private static void Choose(HediffComp_GodAvatar c, Pawn p, God god, string domain, int now)
        {
            var s = c.walk;
            var map = p.Map;
            var place = Shrines.Of(map, god).FirstOrDefault(r => r?.thing != null && r.thing.Spawned)?.thing;
            var cold = Hearths(map).FirstOrDefault(b => b.GetComp<CompRefuelable>() is CompRefuelable r && !r.HasFuel);
            var dead = map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>()
                .FirstOrDefault(x => x.Spawned && x.InnerPawn?.RaceProps.Humanlike == true && !x.IsDessicated() && x.Position.InHorDistOf(p.Position, 50f));
            var sick = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(x => Worship.Ours(x) && x.health.HasHediffsNeedingTend());
            var broken = map.listerBuildings.allBuildingsColonist.FirstOrDefault(b => b.Spawned && b.GetComp<CompBreakdownable>()?.BrokenDown == true);
            var ripe = Ripe(map);
            var wall = map.listerBuildings.allBuildingsColonist.FirstOrDefault(b => b.Spawned && b.def.IsWall && b.def.useHitPoints && b.HitPoints < b.MaxHitPoints * 0.6f);
            var want = GodWalkMath.WantFor(domain, place != null, cold != null, dead != null, sick != null, broken != null, ripe != null, wall != null);
            s.wantSince = now;
            if (want == WalkWant.None) return;
            Thing thing;
            switch (want)
            {
                case WalkWant.Hearth: thing = cold; break;
                case WalkWant.Dead: thing = dead; break;
                case WalkWant.Sick: thing = sick; break;
                case WalkWant.Broken: thing = broken; break;
                case WalkWant.Harvest: thing = ripe; break;
                case WalkWant.Wall: thing = wall; break;
                default: thing = place; break;
            }
            if (thing == null) return;
            s.want = want;
            s.wantThing = thing;
            s.wantCell = thing.Position;
            s.wants++;
            s.wantSaid = false;
            s.honoured = false;
            // It goes there now, if it is free (its next free hour otherwise).
            if (Free(p, now)) Go(c, p, domain, now);
        }

        /// <summary>A crop in the fields ready to bring in, or null.</summary>
        private static Plant Ripe(Map map)
        {
            foreach (var z in map.zoneManager.AllZones.OfType<Zone_Growing>())
                foreach (var cell in z.cells)
                {
                    var pl = cell.GetPlant(map);
                    if (pl != null && pl.HarvestableNow && pl.LifeStage == PlantLifeStage.Mature && pl.def.plant?.Harvestable == true && pl.def == z.GetPlantDefToGrow()) return pl;
                }
            return null;
        }

        /// <summary>The want is done: the fire lit, the dead buried, the sick tended, the machine or the wall mended, the crop in, it honoured.</summary>
        private static bool WantDone(GodWalkState s, God god, Map map)
        {
            var t = s.wantThing;
            switch (s.want)
            {
                case WalkWant.Honour: return s.honoured;
                case WalkWant.Hearth: return t == null || !t.Spawned || t.TryGetComp<CompRefuelable>()?.HasFuel != false;
                case WalkWant.Dead: return t == null || !t.Spawned;
                case WalkWant.Sick: return t is Pawn x && (x.Dead || !x.health.HasHediffsNeedingTend()) || t == null;
                case WalkWant.Broken: return t == null || !t.Spawned || t.TryGetComp<CompBreakdownable>()?.BrokenDown != true;
                case WalkWant.Harvest: return t == null || !t.Spawned || t is Plant pl && pl.Growth < 0.5f;
                case WalkWant.Wall: return t == null || !t.Spawned || t.HitPoints >= t.MaxHitPoints * 0.9f;
                default: return true;
            }
        }

        /// <summary>Someone who sees where it stands says what it seems to want (once a want).</summary>
        private static void SayWant(HediffComp_GodAvatar c, Pawn p)
        {
            var s = c.walk;
            var seer = GodsOnMapWords.Seer(p.Map, p.Position, 20f);
            if (seer == null || !p.Position.InHorDistOf(s.wantCell.IsValid ? s.wantCell : p.Position, GodWalkMath.AtPlaceCells + 2f)) return;
            string line = Flavor.FromPool(WantPool, seer, null, null, s.want.ToString().ToLowerInvariant());
            if (line.NullOrEmpty()) return;
            string thing = s.wantThing is Pawn x ? x.LabelShort : s.wantThing is Corpse corpse ? corpse.InnerPawn?.LabelShort ?? corpse.LabelNoCount : s.wantThing?.LabelNoCount ?? "";
            // apart: said aloud by the one who saw where it stands, to nobody in particular.
            if (!Speech.Say(seer, line.Replace("{NAME}", NameOf(c)).Replace("{THING}", thing))) return;
            s.wantSaid = true;
            Tell.FromGod(NewsKind.Land, p.Map, ("CC_GodW_Want_" + s.want).Translate(NameOf(c).Named("GOD"), thing.Named("THING")).Resolve().CapitalizeFirst(), new LookTargets(p),
                MessageTypeDefOf.NeutralEvent);
        }

        private static void WantMet(HediffComp_GodAvatar c, Pawn p, God god, WalkWant want, IntVec3 at)
        {
            var s = c.walk;
            var map = p.Map;
            s.temper = GodWalkMath.Temper(s.temper + 1);
            Gods.AddFavour(god, map, GodWalkMath.WantDone, null);
            Fx(c, god, map, p.Position, false);
            var near = map.mapPawns.FreeColonistsSpawned.Where(x => Worship.Ours(x) && x.Position.InHorDistOf(p.Position, GodWalkMath.FeltCells)).ToList();
            var blessed = GodTouchEffects.Give(near, GodTouchEffects.BlessDef(god), 4);
            if (blessed.Count == 0)
                foreach (var x in near.Take(4))
                    CouncilGameComponent.GiveThought(x, GodTouchDefOf.Rimfolk_GodTouch_Blessed, stage: 0);
            string name = NameOf(c);
            string text = ("CC_GodW_WantMet_" + want).Translate(name.Named("GOD")).Resolve().CapitalizeFirst();
            Tell.FromGod(NewsKind.Land, map, text, new LookTargets(p), MessageTypeDefOf.PositiveEvent);
            GodsOnMapWords.Saw(god, map, at, GodActKind.Blessing, GodsOnMapWords.Seer(map, p.Position, 30f), "CC_GodW_Saw_WantMet_" + want, name.Named("GOD"));
        }

        private static void WantIgnored(HediffComp_GodAvatar c, Pawn p, God god, WalkWant want, IntVec3 at, int now)
        {
            var s = c.walk;
            var map = p.Map;
            s.temper = GodWalkMath.Temper(s.temper - 1);
            Gods.AddFavour(god, map, GodWalkMath.WantIgnored, null);
            string name = NameOf(c);
            Tell.FromGod(NewsKind.Land, map, ("CC_GodW_WantIgnored_" + want).Translate(name.Named("GOD")).Resolve().CapitalizeFirst(), new LookTargets(p), MessageTypeDefOf.NegativeEvent);
            GodsOnMapWords.Saw(god, map, at, GodActKind.Wrath, GodsOnMapWords.Seer(map, p.Position, 30f), "CC_GodW_Saw_WantIgnored_" + want, name.Named("GOD"));
            // Its anger is an act (Gods/GodIntentions.cs): it waits out another god's quiet stretch, and once done starts its own.
            if (s.angered || GodIntentions.HeldBack(god, map) || !Harm.On || !Harm.SystemOn(HarmKinds.Dangers.system) || !Harm.Roll(HarmKinds.Dangers, GodWalkMath.AngerChance)) return;
            if (!Anger(c, p, god, now)) return;
            HarmBook.Instance?.Came(HarmKinds.Dangers, now);
            GodIntentions.Happened(god, map, GodBeat.Act, GodIntentionsMath.WalkAngerFits);
        }

        /// <summary>An angry god's one act of a stay, where it stands: a machine or a building near it breaks, a strip of field wilts, or someone near it runs in fear.</summary>
        private static bool Anger(HediffComp_GodAvatar c, Pawn p, God god, int now)
        {
            var s = c.walk;
            var map = p.Map;
            var pos = p.Position;
            var machine = map.listerBuildings.allBuildingsColonist.Where(b => b.Spawned && b.Position.InHorDistOf(pos, 14f) && b.GetComp<CompBreakdownable>() is CompBreakdownable br && !br.BrokenDown)
                .RandomElementWithFallback();
            var crops = GodTouchEffects.Crops(map, pos, 12f).Where(x => x.Growth > 0.2f).Take(GodWalkMath.WitherAtMost).ToList();
            var someone = map.mapPawns.FreeColonistsSpawned.Where(x => Worship.Ours(x) && x.Awake() && !x.Downed && !x.Drafted && !x.InMentalState && x.Position.InHorDistOf(pos, 12f)
                                                                       && Harm.May(x, HurtClass.Mild)).RandomElementWithFallback();
            var act = GodWalkMath.Anger(machine != null, crops.Count > 0, someone != null, Rand.Value);
            if (act == WalkAnger.None) return false;
            s.angered = true;
            string name = NameOf(c);
            IntVec3 at = pos;
            string what = null;
            try
            {
                switch (act)
                {
                    case WalkAnger.Break:
                        machine.GetComp<CompBreakdownable>().DoBreakdown();
                        at = machine.Position;
                        what = machine.LabelNoCount;
                        break;
                    case WalkAnger.Wither:
                        foreach (var pl in crops)
                        {
                            pl.Growth = pl.Growth * GodWalkMath.WitherKeeps;
                            pl.DirtyMapMesh(map);
                        }
                        at = crops[0].Position;
                        what = crops[0].def.label;
                        break;
                    case WalkAnger.Frighten:
                        var flee = FleeUtility.FleeJob(someone, p, 18);
                        if (flee != null) someone.jobs.StartJob(flee, JobCondition.InterruptForced);
                        var scared = DefDatabase<ThoughtDef>.GetNamedSilentFail(GodWalkAsk.AnsweredThought);
                        if (scared != null) CouncilGameComponent.GiveThought(someone, scared, stage: GodWalkMath.AnswerMood(WalkAnswer.Frightens));
                        at = someone.Position;
                        what = someone.LabelShort;
                        break;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: an angry god's act", e);
                return false;
            }
            Fx(c, god, map, at, true);
            string text = ("CC_GodW_Anger_" + act).Translate(name.Named("GOD"), what.Named("THING")).Resolve().CapitalizeFirst();
            GodPresence.Look(map, at, GodCamera.Harm);
            Tell.FromGod(NewsKind.Land, map, text, new LookTargets(at, map), MessageTypeDefOf.NegativeEvent);
            GodsOnMapWords.Saw(god, map, at, GodActKind.Wrath, GodsOnMapWords.Seer(map, at, 30f), "CC_GodW_Saw_Anger_" + act, name.Named("GOD"), what.Named("THING"));
            return true;
        }

        /// <summary>Someone knelt before it or brought it something while it stood waiting at its place: its want is met (GodWalkAsk).</summary>
        internal static void Honoured(HediffComp_GodAvatar c)
        {
            if (c?.walk != null && c.walk.want == WalkWant.Honour) c.walk.honoured = true;
        }

        // ================= Every few seconds near it =================

        /// <summary>
        /// Near it, every few seconds (the avatar's own tick): predators leave off hunting, fires steady or go out, the room
        /// warms or chills, raiders falter and some run, and the war's god steadies the colony's fighters.
        /// </summary>
        internal static void Near(HediffComp_GodAvatar c, Pawn p, int now)
        {
            if (!Walking(c, out _)) return;
            var map = p.Map;
            var pos = p.Position;
            string domain = c.look.Domain;
            var s = c.walk;
            try
            {
                float heat = GodWalkMath.Heat(domain);
                if (heat != 0f && pos.GetRoom(map) is Room room && !room.PsychologicallyOutdoors) GenTemperature.PushHeat(pos, map, heat);
                Fires(c, map, pos, domain);
                var pawns = map.mapPawns.AllPawnsSpawned;
                var steadied = GodWalkMath.Steadies(domain) ? DefDatabase<HediffDef>.GetNamedSilentFail(SteadiedHediff) : null;
                for (int i = pawns.Count - 1; i >= 0; i--)
                {
                    var x = pawns[i];
                    if (x == p || x.Dead || x.Downed || GodAvatar.Is(x)) continue;
                    float d = x.Position.DistanceTo(pos);
                    if (d > GodWalkMath.PredatorCells) continue;
                    if (x.RaceProps.Animal && x.CurJobDef == JobDefOf.PredatorHunt && !x.InMentalState)
                    {
                        x.jobs.EndCurrentJob(JobCondition.InterruptForced);
                        var rest = JobMaker.MakeJob(JobDefOf.Wait_MaintainPosture);
                        rest.expiryInterval = 900;
                        x.jobs.StartJob(rest, JobCondition.InterruptForced);
                        x.rotationTracker.FaceTarget(p);
                        continue;
                    }
                    if (steadied != null && x.Drafted && x.IsColonist && d <= GodWalkMath.SteadyCells)
                    {
                        var h = x.health.hediffSet.GetFirstHediffOfDef(steadied) ?? x.health.AddHediff(steadied);
                        h?.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
                        if (!s.steadyTold)
                        {
                            s.steadyTold = true;
                            Tell.FromGod(NewsKind.Land, map, "CC_GodW_Steadied".Translate(NameOf(c).Named("GOD")).Resolve(), new LookTargets(p), MessageTypeDefOf.PositiveEvent);
                        }
                        continue;
                    }
                    if (d <= GodWalkMath.RaiderCells && x.HostileTo(Faction.OfPlayer) && !x.InMentalState && !x.RaceProps.IsMechanoid && !x.RaceProps.IsAnomalyEntity) Raider(c, x, p, domain);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: near a walking god", e);
            }
        }

        private static void Fires(HediffComp_GodAvatar c, Map map, IntVec3 pos, string domain)
        {
            var fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
            if (fires.Count == 0) return;
            bool keep = GodWalkMath.KeepsFire(domain);
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                if (!(fires[i] is Fire f) || !f.Spawned || !f.Position.InHorDistOf(pos, GodWalkMath.FireCells)) continue;
                if (keep) f.fireSize = Mathf.Min(f.fireSize, GodWalkMath.SteadyFire);
                else
                {
                    var at = f.DrawPos;
                    f.Destroy();
                    if (map == Find.CurrentMap) FleckMaker.ThrowSmoke(at, map, 1f);
                }
            }
        }

        /// <summary>A raider near it falters for a moment, and a person among them may break and run (a few a stay).</summary>
        private static void Raider(HediffComp_GodAvatar c, Pawn x, Pawn god, string domain)
        {
            var s = c.walk;
            if (!Rand.Chance(GodWalkMath.FalterChance(domain))) return;
            try
            {
                x.stances?.stunner?.StunFor(Rand.Range(60, 110), god, false);
                if (!x.RaceProps.Humanlike || s.fled >= GodWalkMath.FleeAStay || !Rand.Chance(GodWalkMath.FleeChance(domain) / GodWalkMath.FalterChance(domain))) return;
                if (!x.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.PanicFlee, "CC_GodW_FledWhy".Translate(NameOf(c).Named("GOD")).Resolve(), false, false, false, null, true))
                    return;
                s.fled++;
                if (s.fledTold) return;
                s.fledTold = true;
                Tell.FromGod(NewsKind.Land, x.Map, "CC_GodW_Fled".Translate(x.LabelShort.Named("PAWN"), NameOf(c).Named("GOD")).Resolve().CapitalizeFirst(), new LookTargets(x),
                    MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a raider before a god", e);
            }
        }

        // ================= 9 and 10. Its going, and what stays =================

        /// <summary>
        /// The god is no longer one (it went, or the dev action): the place it stood longest becomes a place the colony
        /// remembers, those who were there share the memory, a wild animal that walked with it may stay with the colony, and a
        /// body that carried it and stays on the land is changed (calm, marked, named).
        /// </summary>
        internal static void Unmade(Pawn p, HediffComp_GodAvatar c)
        {
            var s = c?.walk;
            if (s == null || s.since < 0) return;
            try
            {
                var map = Find.Maps.FirstOrDefault(m => m.uniqueID == s.map);
                var god = s.god >= 0 ? Gods.ById(s.god) : GodOf(c);
                string name = NameOf(c);
                if (map != null && Homes.IsHome(map) && god != null && !p.Dead)
                {
                    if (GodWalkMath.StoodLong(s.bestHours) && s.best.IsValid && s.best.InBounds(map))
                    {
                        int days = Math.Max(1, s.bestHours / 24);
                        string lasted = s.bestHours < 24 ? "CC_GodW_Hours".Translate(s.bestHours.Named("N")).Resolve()
                            : days == 1 ? "CC_GodW_ADay".Translate().Resolve() : "CC_GodW_Days".Translate(days.Named("N")).Resolve();
                        string words = ("CC_GodW_Mark_" + s.bestPlace).Translate(name.Named("GOD"), lasted.Named("LONG")).Resolve();
                        GodMarks.Note(god, map, s.best, words, PresenceKind.Blessing, true);
                        GodMarks.Witnessed(map, s.best, "CC_GodW_Memory".Translate(name.Named("GOD")).Resolve(), WereNear(map));
                    }
                    Stays(c, map, god, name);
                }
                if (p.Spawned && !p.Dead) Carried(p, name);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: a walking god gone", e);
            }
            c.walk = new GodWalkState();
        }

        /// <summary>Those of the colony who were near it lately or went to it (their feeling of it, or its answer, still with them).</summary>
        private static IEnumerable<Pawn> WereNear(Map map)
        {
            var near = DefDatabase<ThoughtDef>.GetNamedSilentFail(NearThought);
            var answered = DefDatabase<ThoughtDef>.GetNamedSilentFail(GodWalkAsk.AnsweredThought);
            return map.mapPawns.FreeColonistsSpawned.Where(x => x.needs?.mood?.thoughts?.memories is MemoryThoughtHandler m
                                                                && (near != null && m.GetFirstMemoryOfDef(near) != null || answered != null && m.GetFirstMemoryOfDef(answered) != null)).ToList();
        }

        /// <summary>A wild animal that walked with it a day or more may stay with the colony when it goes, marked and named.</summary>
        private static void Stays(HediffComp_GodAvatar c, Map map, God god, string name)
        {
            var s = c.walk;
            var a = s.train;
            if (a == null || a.Dead || !a.Spawned || a.Map != map || a.Faction != null || s.trainSince < 0) return;
            float hours = (Now - s.trainSince) / (float)GenDate.TicksPerHour;
            if (!GodWalkMath.WildStays(hours, c.look.Domain, Rand.Value)) return;
            try
            {
                a.SetFaction(Faction.OfPlayer);
                Carried(a, name);
                Tell.Letter(NewsKind.Land, Importance.Important, map, "CC_GodW_Stayed_Title".Translate(a.def.label.Named("KIND")).Resolve().CapitalizeFirst(),
                    "CC_GodW_Stayed_Text".Translate(a.LabelShort.Named("PAWN"), a.def.label.Named("KIND"), name.Named("GOD")).Resolve(), LetterDefOf.PositiveEvent, new LookTargets(a));
                GodsOnMapWords.Saw(god, map, a.Position, GodActKind.Blessing, GodsOnMapWords.Seer(map, a.Position, 30f), "CC_GodW_Saw_Stayed", a.def.label.Named("KIND"), name.Named("GOD"));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods: an animal that stayed after a god", e);
            }
        }

        /// <summary>A body that walked with or carried a god, staying on: marked (its hediff, with the god's name), calm, and an animal named.</summary>
        internal static void Carried(Pawn p, string godName)
        {
            var def = DefDatabase<HediffDef>.GetNamedSilentFail(CarriedHediff);
            if (p?.health == null || def == null || p.health.hediffSet.HasHediff(def)) return;
            var h = p.health.AddHediff(def);
            var comp = (h as HediffWithComps)?.TryGetComp<HediffComp_GodCarried>();
            if (comp != null) comp.godName = godName;
            if (p.RaceProps.Animal && p.Name == null)
            {
                try
                {
                    p.Name = PawnBioAndNameGenerator.GeneratePawnName(p, NameStyle.Full);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("gods: naming an animal that walked with a god", e);
                }
            }
        }
    }

    /// <summary>The mark a god's walking left on a body (Rimfolk_GodCarried): the god's name beside it, as the colony knew it.</summary>
    public class HediffComp_GodCarried : HediffComp
    {
        public string godName;

        public override string CompLabelInBracketsExtra => godName.NullOrEmpty() ? null : godName;

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref godName, "godName");
        }
    }

    public class HediffCompProperties_GodCarried : HediffCompProperties
    {
        public HediffCompProperties_GodCarried()
        {
            compClass = typeof(HediffComp_GodCarried);
        }
    }

    /// <summary>
    /// A walking god at one of its places (GodWalk.Go): walking there, then standing a few hours, facing what it stands by;
    /// its Doing line says what it does there (GodWalk.Doing).
    /// </summary>
    public class JobDriver_GodAtPlace : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() => GodWalk.Doing(pawn, job);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.Downed || !GodAvatar.Shown(pawn));
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var stay = ToilMaker.MakeToil("GodAtPlace");
            stay.initAction = () => pawn.pather?.StopDead();
            stay.tickIntervalAction = delta =>
            {
                var t = job.targetB;
                if (t.HasThing && t.Thing.Spawned && pawn.IsHashIntervalTick(120, delta)) pawn.rotationTracker.FaceTarget(t.Thing);
            };
            stay.defaultCompleteMode = ToilCompleteMode.Delay;
            stay.defaultDuration = Math.Max(600, job.count);
            stay.handlingFacing = true;
            yield return stay;
        }
    }

    /// <summary>A visitor walks over to a walking god and lays something from their pack before it (GodWalk.Guests, Given).</summary>
    public class JobDriver_GiftBeforeGod : JobDriver
    {
        private Pawn God => job.targetA.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() => "CC_GodW_Job_Gift".Translate((GodWalk.NameOf(GodAvatar.Of(God)) ?? "").Named("GOD")).Resolve();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => God == null || !God.Spawned || !GodAvatar.Shown(God));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var lay = ToilMaker.MakeToil("LayGift");
            lay.initAction = () =>
            {
                var god = God;
                var inv = pawn.inventory?.innerContainer;
                var pick = inv?.Where(GodWalk.Giftable).OrderBy(t => t.MarketValue * t.stackCount).FirstOrDefault();
                if (god == null || pick == null) return;
                int n = Math.Max(1, Math.Min(pick.stackCount, Mathf.CeilToInt(25f / Mathf.Max(0.5f, pick.MarketValue))));
                if (!inv.TryDrop(pick, pawn.Position, pawn.Map, ThingPlaceMode.Near, n, out var dropped) || dropped == null) return;
                pawn.rotationTracker.FaceTarget(god);
                GodWalk.Given(pawn, god, dropped);
            };
            lay.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return lay;
            var bow = ToilMaker.MakeToil("BowToGod");
            bow.tickIntervalAction = delta =>
            {
                if (God != null) pawn.rotationTracker.FaceTarget(God);
                if (pawn.IsHashIntervalTick(100, delta) && pawn.Map == Find.CurrentMap) GodFx.Prayer(pawn, GodAvatar.Of(God)?.ColorA ?? new Color(1f, 0.9f, 0.6f));
            };
            bow.defaultCompleteMode = ToilCompleteMode.Delay;
            bow.defaultDuration = 300;
            bow.handlingFacing = true;
            yield return bow;
        }
    }
}
