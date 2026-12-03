using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    [DefOf]
    public static class CampWorkdayDefOf
    {
        public static JobDef Rimfolk_CampMilkBeast;
        public static JobDef Rimfolk_CampShearBeast;
        public static JobDef Rimfolk_CampTrainBeast;
        public static JobDef Rimfolk_CampTendGarden;
        public static JobDef Rimfolk_CampTakeMeal;

        static CampWorkdayDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(CampWorkdayDefOf));
        }
    }

    // A camp's working day (CampWorkdayMath): the land's share spread over the stay, and once it is used up the rest of the
    // day at their benches (CampMake.cs), with their beasts, in a small garden on a long stay and keeping the camp, each by
    // the game's own jobs where they work for people not of the colony.
    public partial class Camp
    {
        /// <summary>Their garden's cells and its crop, and the day it was last tended (CampWorkdayMath.GardenFits).</summary>
        public List<IntVec3> garden = new List<IntVec3>();
        public ThingDef gardenCrop;
        public int gardenTended = -1;
        /// <summary>The materials they brought for their making are laid in their store (once, when the camp stands).</summary>
        public bool workStockLaid;

        /// <summary>Work besides the land's open now (their benches, beasts, garden, the camp's keeping), looked at each hour.</summary>
        [Unsaved] private bool moreWork;
        /// <summary>Meals lying cooked at the camp, counted each hour and as they are cooked and taken.</summary>
        [Unsaved] private int mealsLying;
        [Unsaved] private int nextGardenLook = -1;
        /// <summary>The day each beast of theirs was last trained (a session a day, as the colony's handlers do).</summary>
        [Unsaved] private Dictionary<int, int> trainedOn;

        private void ExposeWorkday()
        {
            Scribe_Collections.Look(ref garden, "garden", LookMode.Value);
            Scribe_Defs.Look(ref gardenCrop, "gardenCrop");
            Scribe_Values.Look(ref gardenTended, "gardenTended", -1);
            Scribe_Values.Look(ref workStockLaid, "workStockLaid");
            if (Scribe.mode == LoadSaveMode.PostLoadInit) garden ??= new List<IntVec3>();
        }

        /// <summary>Meals lying cooked at their camp, for the hungry to take (CampWork.JobFor).</summary>
        public int MealsLying => mealsLying;

        /// <summary>The days left of their stay by their plan.</summary>
        private float DaysLeft => untilTick == int.MaxValue || holding ? 30f : Mathf.Max(0f, (untilTick - Now) / (float)GenDate.TicksPerDay);

        // ---------------- The land's share ----------------

        /// <summary>What a land work has to take near the camp now: grown trees they may fell, beasts that are fair game, cells of plain rock, wild plants ripe.</summary>
        private int StandingNow(CampLabour w)
        {
            if (map == null) return 0;
            int n = 0;
            switch (w)
            {
                case CampLabour.Chop:
                    foreach (var t in GenRadial.RadialDistinctThingsAround(center, map, CampSite.WorkRadius, true))
                        if (t is Plant p && Fellable(p)) n++;
                    return n;
                case CampLabour.Gather:
                    foreach (var t in GenRadial.RadialDistinctThingsAround(center, map, CampSite.WorkRadius, true))
                        if (t is Plant p && p.def.plant != null && !p.def.plant.IsTree && !p.sown && p.HarvestableNow && p.def.plant.harvestedThingDef is ThingDef y
                            && (y.IsNutritionGivingIngestible || y.IsMedicine) && MayWork(p.Position)) n++;
                    return n;
                case CampLabour.Hunt:
                {
                    var by = Here.FirstOrDefault();
                    foreach (var a in map.mapPawns.AllPawnsSpawned)
                        if (a.Faction == null && a.RaceProps != null && a.RaceProps.Animal && MayWork(a.Position) && GamePrey.Fits(a, by)) n++;
                    return n;
                }
                case CampLabour.Mine:
                    foreach (var c in GenRadial.RadialCellsAround(center, CampSite.WorkRadius, false))
                    {
                        if (!c.InBounds(map)) continue;
                        var rock = c.GetFirstMineable(map);
                        if (rock != null && CampTake.PlainRock(rock.def) && MayWork(c)) n++;
                    }
                    return n;
                default:
                    return 0;
            }
        }

        /// <summary>What they have taken of a land work over the stay.</summary>
        private int TakenSoFar(CampLabour w) =>
            w == CampLabour.Chop ? treesFelled : w == CampLabour.Hunt ? animalsHunted : w == CampLabour.Mine ? rockMined : w == CampLabour.Gather ? plantsGathered : 0;

        /// <summary>Today's share of a land work (CampWorkdayMath.LandShare), counted once each morning.</summary>
        private int ShareToday(CampLabour w)
        {
            try
            {
                return CampWorkdayMath.LandShare(w, StandingNow(w), TakenSoFar(w), DaysHere, DaysLeft);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp land share " + w, e);
                return 0;
            }
        }

        /// <summary>Their wood: logs among their goods.</summary>
        private int WoodHave() => Goods().Where(t => t.def == ThingDefOf.WoodLog).Sum(t => t.stackCount);

        /// <summary>Trees more to fell today for the wood they keep by them (CampWorkdayMath.WoodWanted).</summary>
        private int WoodTrees()
        {
            int fuel = Buildings().Count(b => b.TryGetComp<CompRefuelable>() is CompRefuelable r && r.Props.fuelFilter != null && r.Props.fuelFilter.Allows(ThingDefOf.WoodLog));
            bool woodpile = plans.Any(p => p.role == "woodpile" && !p.dropped);
            int wanted = CampWorkdayMath.WoodWanted(fuel, woodpile, CraftSpots().Count > 0);
            return CampWorkdayMath.WoodTrees(WoodHave(), wanted, 25);
        }

        /// <summary>How many of them may fell at once: one, or half their hands for woodcutters.</summary>
        public int Fellers => Calls(CampLabour.Chop) ? Mathf.Max(1, Hands / 2) : 1;

        // ---------------- Each hour ----------------

        /// <summary>The working day's hour: the garden laid out on a long stay, the materials laid in, what work is open beyond the land's.</summary>
        private void WorkdayHour()
        {
            if (map == null || phase != CampPhase.Living)
            {
                moreWork = false;
                return;
            }
            try
            {
                if (!workStockLaid) LayWorkStock();
                PlanGarden();
                mealsLying = MealsAtCamp().Sum(t => t.stackCount);
                moreWork = packingFor == null && (KeepDue() || HerdDue() || GardenDue() || MakeDue());
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp workday hour", e);
                moreWork = false;
            }
        }

        // ---------------- Their beasts ----------------

        private bool Usable(Pawn a) => a != null && a.Spawned && !a.Dead && !a.Downed && a.Map == map && a.Awake() && GroupOf(a)?.follow != true;

        /// <summary>A milk sale to the colony under way: their beasts' milk is kept for it (CampMilk.cs).</summary>
        private bool MilkSaleOn => carries != null && carries.Any(c => c.help == MilkSale);

        /// <summary>The next thing a beast of theirs can learn (the game's own trainables, in its order), or null.</summary>
        private static TrainableDef TrainNext(Pawn a)
        {
            var t = a?.training;
            if (t == null) return null;
            foreach (var td in TrainableUtility.TrainableDefsInListOrder)
                if (td != null && !t.HasLearned(td) && t.CanAssignToTrain(td).Accepted) return td;
            return null;
        }

        private bool TrainDueFor(Pawn a)
        {
            trainedOn ??= new Dictionary<int, int>();
            return CampWorkdayMath.TrainDue(trainedOn.TryGetValue(a.thingIDNumber, out var d) ? d : -1, GenDate.DaysPassed);
        }

        private bool HerdDue() =>
            CampWorkdayMath.HerdOpen(MilkSaleOn ? 0 : herd.Count(a => Usable(a) && Gatherable(a) != null), herd.Count(a => Usable(a) && TrainDueFor(a) && TrainNext(a) != null));

        /// <summary>
        /// Their beasts seen to: one full of milk or wool milked or shorn by the game's own jobs (what it gives is theirs), else
        /// one with something left to learn trained a while (the game's own training, a session a day).
        /// </summary>
        private Job HerdJob(Pawn p)
        {
            if (SkillFor(p, CampLabour.Herd) < 0) return null;
            bool Free(Pawn a) => !Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Thing == a) && p.CanReserveAndReach(a, PathEndMode.Touch, Danger.Some);
            if (!MilkSaleOn)
            {
                var full = herd.Where(a => Usable(a) && Gatherable(a) != null && Free(a)).OrderBy(a => a.Position.DistanceToSquared(p.Position)).FirstOrDefault();
                if (full != null) return JobMaker.MakeJob(Gatherable(full) is CompShearable ? CampWorkdayDefOf.Rimfolk_CampShearBeast : CampWorkdayDefOf.Rimfolk_CampMilkBeast, full);
            }
            var pupil = herd.Where(a => Usable(a) && TrainDueFor(a) && TrainNext(a) != null && Free(a)).OrderBy(a => a.Position.DistanceToSquared(p.Position)).FirstOrDefault();
            return pupil == null ? null : JobMaker.MakeJob(CampWorkdayDefOf.Rimfolk_CampTrainBeast, pupil);
        }

        /// <summary>What a beast gave at the milking or the shearing (lying by the one who did it): theirs, for their store.</summary>
        internal void GatheredFrom(Pawn p, Pawn beast, ThingDef what)
        {
            if (p == null || what == null || map == null || !p.Spawned) return;
            foreach (var t in GenRadial.RadialDistinctThingsAround(p.Position, map, 2.9f, true))
                if (t.def == what && !Owns(t) && !t.IsForbidden(Faction.OfPlayer) && !StoreUtility.IsInAnyStorage(t)) Own(t);
            SayLine(p, what.IsIngestible ? "milk" : "shear", 0.3f);
        }

        /// <summary>
        /// A session of training done: the game's own chance (the trainer's train-animal chance, less for a wild beast), the
        /// game's attempt shown between them, and a step learned when it takes.
        /// </summary>
        public void Trained(Pawn p, Pawn beast)
        {
            if (p == null || beast?.training == null || beast.Dead) return;
            trainedOn ??= new Dictionary<int, int>();
            trainedOn[beast.thingIDNumber] = GenDate.DaysPassed;
            var td = TrainNext(beast);
            if (td == null) return;
            // together: the training job (Rimfolk_CampTrainBeast) brought the trainer to the beast's side and held it there.
            try
            {
                p.interactions?.TryInteractWith(beast, InteractionDefOf.TrainAttempt);
            }
            catch (Exception e)
            {
                CouncilLog.WarnOnce("camp training attempt: " + e.Message);
            }
            bool bonded = beast.relations != null && beast.relations.DirectRelationExists(PawnRelationDefOf.Bond, p);
            float chance = CampWorkdayMath.TrainChance(p.GetStatValue(StatDefOf.TrainAnimalChance), beast.GetStatValue(StatDefOf.Wildness), bonded);
            p.skills?.Learn(SkillDefOf.Animals, 200f);
            if (!Rand.Chance(chance)) return;
            beast.training.Train(td, p);
            SayLine(p, "train", 0.4f);
        }

        // ---------------- The garden ----------------

        /// <summary>Crops their people know (the game's and the mods' own, by the research their age knows): sown in the ground, food for people, quick first.</summary>
        private static IEnumerable<ThingDef> GardenCrops(int tech) =>
            DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.plant != null && !d.plant.IsTree && d.plant.Sowable && d.plant.growDays > 0f
                                                                   && d.plant.harvestedThingDef is ThingDef y && y.IsNutritionGivingIngestible && y.ingestible != null
                                                                   && y.ingestible.HumanEdible && !y.IsDrug && d.plant.sowTags != null && d.plant.sowTags.Contains("Ground")
                                                                   && d.plant.sowMinSkill <= 6
                                                                   && (d.plant.sowResearchPrerequisites == null
                                                                       || d.plant.sowResearchPrerequisites.All(r => r != null && CampBuildMath.Within((int)r.techLevel, tech))));

        /// <summary>
        /// A small garden laid out on a stay long enough for a crop to ripen (CampWorkdayMath.GardenFits): a patch of good
        /// ground near the camp, clear of the colony's zones and home, and the quickest crop of their age that fits the soil
        /// and the season.
        /// </summary>
        private void PlanGarden()
        {
            if (garden.Count > 0 || packingFor != null || Hostile || Now < nextGardenLook) return;
            nextGardenLook = Now + GenDate.TicksPerDay / 2;
            float left = DaysLeft;
            if (PlannedDays < CampWorkdayMath.GardenFrom || left < 3f || Hands == 0 || !Here.Any(p => SkillFor(p, CampLabour.Garden) >= 0)) return;
            var cells = GardenGround(CampWorkdayMath.GardenCells(Hands));
            if (cells.Count < 4) return;
            float fertility = cells.Average(c => map.fertilityGrid.FertilityAt(c));
            int tech = (int)Peoples.TechOf(faction, TechLevel.Neolithic);
            var crop = GardenCrops(tech).Where(d => CampWorkdayMath.GardenFits(d.plant.growDays, fertility, left) && PlantUtility.GrowthSeasonNow(cells[0], map, d)
                                              && cells.All(c => d.CanEverPlantAt(c, map, true)))
                .OrderBy(d => d.plant.growDays).ThenBy(d => d.defName).FirstOrDefault();
            if (crop == null) return;
            garden = cells;
            gardenCrop = crop;
        }

        /// <summary>A patch of good ground for their garden, the cells side by side: near the camp but out of its core, theirs to work, no zone or home of the colony's, nothing built or lying there.</summary>
        private List<IntVec3> GardenGround(int count)
        {
            var taken = new HashSet<IntVec3>(plans.Where(p => p.def != null).SelectMany(p => p.Rect.ExpandedBy(1).Cells));
            bool Ok(IntVec3 c)
            {
                if (!c.InBounds(map) || taken.Contains(c) || c.InHorDistOf(center, CampSite.CoreRadius + 1) || !c.InHorDistOf(center, CampSite.WorkRadius * 0.6f)) return false;
                if (!MayWork(c) || c.Roofed(map) || c.GetEdifice(map) != null || map.zoneManager.ZoneAt(c) != null || (map.areaManager.Home?[c] ?? false)) return false;
                if (map.fertilityGrid.FertilityAt(c) < 0.7f || c.GetThingList(map).Any(t => t.def.category == ThingCategory.Item || t.def.category == ThingCategory.Building || t is Pawn)) return false;
                var plant = c.GetPlant(map);
                return plant == null || (!plant.def.plant.IsTree && !plant.sown && plant.def.plant.harvestedThingDef == null);
            }
            foreach (var seed in GenRadial.RadialCellsAround(center, CampSite.WorkRadius * 0.6f, false).Where(Ok).Take(40))
            {
                var patch = new List<IntVec3> { seed };
                var seen = new HashSet<IntVec3> { seed };
                for (int i = 0; i < patch.Count && patch.Count < count; i++)
                    foreach (var d in GenAdj.CardinalDirections)
                    {
                        var c = patch[i] + d;
                        if (patch.Count >= count || !seen.Add(c) || !Ok(c)) continue;
                        patch.Add(c);
                    }
                if (patch.Count >= count) return patch;
            }
            return new List<IntVec3>();
        }

        private bool GardenDue()
        {
            if (garden.Count == 0 || gardenCrop == null) return false;
            foreach (var c in garden)
            {
                var plant = c.GetPlant(map);
                if (plant != null && plant.def == gardenCrop && plant.HarvestableNow) return true;
                if (SowNow() && (plant == null || plant.def != gardenCrop)) return true;
            }
            return gardenTended != GenDate.DaysPassed && garden.Any(c => c.GetPlant(map)?.def == gardenCrop);
        }

        /// <summary>Still time to sow: the crop ripens before they go, in its season.</summary>
        private bool SowNow() =>
            gardenCrop != null && garden.Count > 0 && CampWorkdayMath.GardenFits(gardenCrop.plant.growDays, map.fertilityGrid.FertilityAt(garden[0]), DaysLeft)
            && PlantUtility.GrowthSeasonNow(garden[0], map, gardenCrop);

        /// <summary>A ripe plant of their garden harvested (what it gives is theirs to carry in), the patch cleared and sown, or a while among the plants once a day.</summary>
        private Job GardenJob(Pawn p)
        {
            if (garden.Count == 0 || gardenCrop == null || SkillFor(p, CampLabour.Garden) < 0) return null;
            bool Free(IntVec3 c) => !Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Cell == c);
            var reap = GardenReapJob(p);
            if (reap != null) return reap;
            if (SowNow())
                foreach (var c in garden)
                {
                    if (!Free(c) || !p.CanReach(c, PathEndMode.Touch, Danger.Some)) continue;
                    var plant = c.GetPlant(map);
                    if (plant != null && plant.def != gardenCrop)
                    {
                        if (plant.def.plant.IsTree || plant.sown || !p.CanReserve(plant)) continue;
                        return JobMaker.MakeJob(JobDefOf.CutPlant, plant);
                    }
                    if (plant != null || !gardenCrop.CanNowPlantAt(c, map) || !p.CanReserve(c)) continue;
                    var sow = JobMaker.MakeJob(JobDefOf.Sow, c);
                    sow.plantDefToSow = gardenCrop;
                    SayLine(p, "sow", 0.15f);
                    return sow;
                }
            if (gardenTended != GenDate.DaysPassed)
            {
                var growing = garden.Where(c => c.GetPlant(map)?.def == gardenCrop && Free(c) && p.CanReach(c, PathEndMode.OnCell, Danger.Some)).ToList();
                if (growing.Count > 0)
                {
                    gardenTended = GenDate.DaysPassed;
                    var at = growing.RandomElement();
                    var next = growing.Count > 1 ? growing.Where(c => c != at).OrderBy(c => c.DistanceToSquared(at)).First() : at;
                    return JobMaker.MakeJob(CampWorkdayDefOf.Rimfolk_CampTendGarden, at, next);
                }
            }
            return null;
        }

        /// <summary>A ripe plant of their garden harvested by the game's own job (also as they pack up); what it gives is theirs to carry in.</summary>
        public Job GardenReapJob(Pawn p)
        {
            if (garden.Count == 0 || gardenCrop == null || p == null || SkillFor(p, CampLabour.Garden) < 0) return null;
            foreach (var c in garden)
            {
                var plant = c.GetPlant(map);
                if (plant == null || plant.def != gardenCrop || !plant.HarvestableNow || Here.Any(o => o != p && o.CurJob?.targetA.Thing == plant)
                    || !p.CanReserveAndReach(plant, PathEndMode.Touch, Danger.Some)) continue;
                Worked(c);
                SayLine(p, "reap", 0.25f);
                return JobMaker.MakeJob(JobDefOf.Harvest, plant);
            }
            return null;
        }

        /// <summary>The garden tended a while: weeds pulled, the soil turned.</summary>
        public void GardenTended(Pawn p) => p?.skills?.Learn(SkillDefOf.Plants, 150f);

        // ---------------- Keeping the camp ----------------

        /// <summary>Their wood that will do for this fire or torch, the nearest first.</summary>
        private Thing FuelFor(CompRefuelable fuel, Pawn p, List<Thing> goods)
        {
            if (fuel?.Props?.fuelFilter == null) return null;
            return goods.Where(t => fuel.Props.fuelFilter.Allows(t) && !IsProp(t) && !IsWare(t) && !Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetB.Thing == t)
                                    && (p == null || p.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)))
                .OrderBy(t => p == null ? 0 : t.Position.DistanceToSquared(p.Position)).FirstOrDefault();
        }

        private bool KeepDue()
        {
            var goods = Goods();
            foreach (var b in Buildings())
            {
                var fuel = b.TryGetComp<CompRefuelable>();
                if (fuel != null && CampWorkdayMath.RefuelDue(fuel.FuelPercentOfMax, FuelFor(fuel, null, goods) != null)) return true;
            }
            return Buildings().Any(x => x.def.useHitPoints && x.HitPoints < x.MaxHitPoints * CampDayMath.MendBelow);
        }

        /// <summary>
        /// The camp kept: a fire or torch of theirs below half its fuel refuelled with their wood by the game's own refuelling,
        /// else the filth on their ground swept.
        /// </summary>
        private Job KeepJob(Pawn p)
        {
            var goods = Goods();
            foreach (var b in Buildings().OrderBy(x => x.Position.DistanceToSquared(p.Position)))
            {
                var fuel = b.TryGetComp<CompRefuelable>();
                if (fuel == null || fuel.FuelPercentOfMax >= CampWorkdayMath.RefuelBelow || Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Thing == b)) continue;
                if (!p.CanReserveAndReach(b, PathEndMode.Touch, Danger.Some)) continue;
                var wood = FuelFor(fuel, p, goods);
                if (wood == null) continue;
                var job = JobMaker.MakeJob(JobDefOf.Refuel, b, wood);
                // Not the colony's to toggle: they refuel their own fire whatever its setting.
                job.playerForced = true;
                SayLine(p, "refuel", 0.1f);
                return job;
            }
            return CleanJob(p);
        }

        // ---------------- Their games ----------------

        /// <summary>Where one plays at their game: its place to stand where it has one (the thrower's line at the pin), else a seat or a free cell beside it.</summary>
        internal IntVec3 GameCell(Building b, Pawn p)
        {
            bool Free(IntVec3 c) => c.InBounds(map) && c.Standable(map) && (c.GetFirstPawn(map) == null || c.GetFirstPawn(map) == p)
                                    && !Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Cell == c) && p.CanReach(c, PathEndMode.OnCell, Danger.Some);
            if (b == null || map == null) return IntVec3.Invalid;
            if (b.def.hasInteractionCell) return Free(b.InteractionCell) ? b.InteractionCell : IntVec3.Invalid;
            var cells = GenAdj.CellsAdjacentCardinal(b).Where(Free).ToList();
            if (cells.Count == 0) return IntVec3.Invalid;
            var seats = cells.Where(c => c.GetEdifice(map)?.def.building?.isSittable == true).ToList();
            return seats.Count > 0 ? seats.RandomElement() : cells.RandomElement();
        }

        // ---------------- The materials for their making ----------------

        /// <summary>
        /// The materials they brought for their making, laid in their store once the camp stands: wood, and their age's cloth
        /// or leather (steel for a smith, an industrial or spacer people), by their hands and the days they mean to stay
        /// (CampWorkdayMath.WorkStock). Theirs; what is left goes back in their packs when they go.
        /// </summary>
        private void LayWorkStock()
        {
            workStockLaid = true;
            if (!stash.IsValid || kind == null) return;
            int hands = Hands;
            float days = Mathf.Min(PlannedDays, 10f);
            int tech = (int)Peoples.TechOf(faction, TechLevel.Neolithic);
            var lay = new List<(ThingDef def, int count)> { (ThingDefOf.WoodLog, CampWorkdayMath.WoodStock(hands, days)) };
            int stock = CampWorkdayMath.WorkStock(hands, days);
            ThingDef Named(params string[] names) => names.Select(n => DefDatabase<ThingDef>.GetNamedSilentFail(n)).FirstOrDefault(d => d != null && d.category == ThingCategory.Item);
            var main = tech <= (int)TechLevel.Neolithic ? Named("Leather_Plain") : tech >= (int)TechLevel.Spacer ? Named("Synthread", "Cloth") : Named("Cloth", "Leather_Plain");
            if (main != null) lay.Add((main, stock));
            if (CampSiteGrowMath.Workshops(kind.Trade).Contains("forge") || tech >= (int)TechLevel.Industrial)
            {
                var steel = Named("Steel");
                if (steel != null && tech >= (int)TechLevel.Medieval) lay.Add((steel, stock / 2));
            }
            foreach (var (def, count) in lay)
            {
                int left = count;
                while (left > 0)
                {
                    var t = ThingMaker.MakeThing(def);
                    t.stackCount = Mathf.Min(left, def.stackLimit);
                    left -= t.stackCount;
                    if (!GenPlace.TryPlaceThing(t, stash, map, ThingPlaceMode.Near, out var put, null, AtStash) || put == null) break;
                    Own(put);
                }
            }
        }
    }

    /// <summary>A beast of a camp's milked by the game's own milking; what it gives is the camp's (CampWorkday.cs).</summary>
    public class JobDriver_CampMilk : JobDriver_Milk
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(c => CampWorkday.Gathered(pawn, job.targetA.Thing as Pawn, (job.targetA.Thing as Pawn)?.TryGetComp<CompMilkable>()?.Props?.milkDef));
            foreach (var t in base.MakeNewToils()) yield return t;
        }
    }

    /// <summary>A beast of a camp's shorn by the game's own shearing; the wool is the camp's (CampWorkday.cs).</summary>
    public class JobDriver_CampShear : JobDriver_Shear
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(c => CampWorkday.Gathered(pawn, job.targetA.Thing as Pawn, (job.targetA.Thing as Pawn)?.TryGetComp<CompShearable>()?.Props?.woolDef));
            foreach (var t in base.MakeNewToils()) yield return t;
        }
    }

    public static class CampWorkday
    {
        public static void Gathered(Pawn p, Pawn beast, ThingDef what)
        {
            try
            {
                CampTracker.CampOf(p)?.GatheredFrom(p, beast, what);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp milked or shorn", e);
            }
        }
    }
}
