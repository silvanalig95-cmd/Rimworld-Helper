using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>How long a camp job takes, and whether it's a sociable one (people chat while doing it).</summary>
    public class CampJobExtension : DefModExtension
    {
        public int ticks = 1000;
        public bool social;
        /// <summary>Shows the work as mending (the building's own repair effect).</summary>
        public bool repairEffect;
        /// <summary>With someone as the target: the work ends if they walk off farther than this (0: never).</summary>
        public float stayNear;
        /// <summary>The game's effect while the work is done (chaff for gathering, dirt for digging), at the errand's place if it has one, else at the target.</summary>
        public EffecterDef effecter;
        /// <summary>The same by name, for an effect only a DLC brings (Odyssey's fishing): none when it isn't there.</summary>
        public string effecterNamed;

        public EffecterDef Effecter => effecter ?? (effecterNamed.NullOrEmpty() ? null : DefDatabase<EffecterDef>.GetNamedSilentFail(effecterNamed));
        /// <summary>An animal as the target stands still for the work (milking, shearing), as the game's own gathering has it.</summary>
        public bool holdTarget;
        /// <summary>The work shows its progress in a bar, as the game's own milking and shearing do.</summary>
        public bool progress;
        /// <summary>The work takes each of them their own while (NpcRhythm.pace): a slow eater lingers over a meal.</summary>
        public bool paced;
    }

    /// <summary>
    /// The camp duty's job giver: what one of them does next (CampWork.JobFor). Their needs and turns first, by their own
    /// rhythm (Camps/NpcRhythmMath.cs): a meal at their own mealtimes, the last walk before they go (a healer's round, a
    /// gift for the colony's gate), their turn at the night's watch, their own night's sleep; then for the grown-ups their
    /// part in the packing up, an errand into the colony, something to bring over for the colony (herbs gathered at dawn, a
    /// beast's milk, a gift, goods it bought), a colonist lying hurt outdoors nearby tended; then what they choose for
    /// themselves among what is open to them, held a while (CampRhythm.cs): building, chores, the day's work, cooking and
    /// dressing kills, their animals, the market, the fire, a talk or a game with one of their own, a story for the
    /// children, prayer, practice with a weapon, mending, a pastime, a walk round the camp, a rest; children play and
    /// listen. Only their own goods are ever used, and nothing is taken from inside or near the colony's home area.
    /// </summary>
    public class JobGiver_CampLife : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            var camp = CampTracker.CampOf(pawn);
            // Only the camp's own people: an animal sold to their trader joins the group too, and just stays near.
            if (camp == null || !camp.Settled || pawn.Map != camp.map || !camp.Has(pawn) || !pawn.RaceProps.Humanlike) return null;
            try
            {
                return CampWork.JobFor(camp, pawn);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp job", e);
                return null;
            }
        }
    }

    public static partial class CampWork
    {
        private static readonly Dictionary<int, int> nextSearch = new Dictionary<int, int>();
        private static Game searchGame;

        /// <summary>
        /// Not to look again for a camp's prey or trees before this tick. Camp ids start over in every game, so what
        /// another game (or an earlier load of this one) noted is let go.
        /// </summary>
        private static bool Searched(int key)
        {
            if (searchGame != Current.Game)
            {
                searchGame = Current.Game;
                nextSearch.Clear();
            }
            return nextSearch.TryGetValue(key, out int next) && Now < next && next - Now <= GenDate.TicksPerHour * 3;
        }

        private static int Now => Find.TickManager.TicksGame;

        /// <summary>Jobs given to each pawn this tick: a job that fails at once mustn't be handed out again and again.</summary>
        private static readonly Dictionary<int, (int tick, int count)> given = new Dictionary<int, (int, int)>();

        public static Job JobFor(Camp camp, Pawn pawn)
        {
            if (pawn.Downed || pawn.InMentalState || pawn.needs == null) return null;
            // A child of theirs lost out on the land, and found again (CampLost.cs).
            if (camp.IsLost(pawn))
            {
                var lost = camp.LostJob(pawn);
                if (lost != null) return lost;
            }
            int now = Now;
            if (given.TryGetValue(pawn.thingIDNumber, out var g) && g.tick == now)
            {
                if (g.count >= 3) return null;
                given[pawn.thingIDNumber] = (now, g.count + 1);
            }
            else given[pawn.thingIDNumber] = (now, 1);
            if (given.Count > 200) given.Clear();
            // What need they are at is chosen afresh with each job (CampMind.cs).
            camp.Serve(pawn, CampNeed.None);
            var map = pawn.Map;
            int hour = GenLocalDate.HourOfDay(map);
            // Their own day (NpcRhythmMath, CampRhythm.cs): each gets up, eats and turns in by their own rhythm and needs (an
            // early riser, a night owl, a big appetite), not the whole camp on the same hour.
            var rhythm = NpcRhythms.Of(pawn);
            float clock = NpcRhythms.Clock(map);
            var part = NpcRhythmMath.PartOf(clock, rhythm);
            int own = (int)NpcRhythmMath.OwnHour(clock, rhythm);
            var food = pawn.needs.food;
            var rest = pawn.needs.rest;
            // A meal they carry, else one cooked at their fire taken first (CampMake.cs).
            if (food != null && food.CurLevelPercentage < NpcRhythmMath.MealBelow(part, rhythm) && (Camp.MealsOf(pawn) > 0 || camp.MealsLying > 0))
            {
                var meal = Eat(camp, pawn, part);
                if (meal != null) return camp.Doing(pawn, CampDoing.Eat, meal);
            }
            // Hungry with no meal of their own or at their fire: one bought from the colony, at its market or from its shopping
            // area, by day (NPC mind 3, NpcShop).
            if (food != null && food.CurLevelPercentage < NpcRhythmMath.MealBelow(part, rhythm) && part != CampHour.Night && Camp.MealsOf(pawn) == 0 && camp.MealsLying == 0)
            {
                var buy = NpcShop.CampMealJob(camp, pawn);
                if (buy != null) return camp.Doing(pawn, CampDoing.Eat, buy);
            }
            // The last walk before they go comes before anything but hunger and exhaustion (CampLook.cs).
            if (pawn == camp.walker && camp.WalkActive && (rest == null || rest.CurLevelPercentage > 0.1f))
            {
                var walk = camp.WalkJob(pawn);
                if (walk != null) return walk;
            }
            bool adult = !pawn.DevelopmentalStage.Juvenile();
            // The night's own work of a land kind: the watch at the monolith, a bed in the colony out of the storm (CampKindsLand.cs).
            if (adult)
            {
                var nightWork = camp.LandNightJob(pawn, hour);
                if (nightWork != null) return nightWork;
            }
            // Their turn at the night's watch over the camp, the turns going round (NpcRhythmMath.OnWatch), before their own sleep.
            if (adult && (rest == null || rest.CurLevelPercentage > NpcRhythmMath.WatchRestFloor) && camp.OnWatchNow(pawn, hour))
            {
                var watch = camp.WatchJob(pawn);
                if (watch != null) return camp.Doing(pawn, CampDoing.Watch, watch);
            }
            if (rest != null && NpcRhythmMath.Sleeps(part, rest.CurLevelPercentage))
            {
                // Setting up with their bed not built yet: they finish it first and sleep in it, unless worn out (NpcRhythmMath.BedFirst).
                if (NpcRhythmMath.BedFirst(camp.phase == CampPhase.Building, true, !adult, rest.CurLevelPercentage) && camp.BedFor(pawn) == null)
                {
                    var bedWork = BedWork(camp, pawn);
                    if (bedWork != null) return camp.Doing(pawn, CampDoing.Build, bedWork);
                }
                return camp.Doing(pawn, CampDoing.Sleep, Sleep(camp, pawn));
            }
            if (adult)
            {
                // Packing up in their last hours: bedrolls, tents and furniture uninstalled and carried (CampPack.cs); the orderly
                // tidy their ground before they set off (CampClean.cs). Each joins at their own pace, the one keeping the
                // children last (Camp.JoinsPacking).
                if (camp.packingFor != null && camp.JoinsPacking(pawn))
                {
                    // Their garden's ripe crop comes in before the rest is packed (CampWorkday.cs).
                    var reap = camp.GardenReapJob(pawn);
                    if (reap != null) return reap;
                    var pack = camp.PackJob(pawn);
                    if (pack != null) return pack;
                    if (camp.ToTidy())
                    {
                        var tidy = camp.CleanJob(pawn, true);
                        if (tidy != null) return tidy;
                    }
                }
                // One of their own hurt: their healer sees to them first (CampMind.cs).
                var ownTend = TendOwnJob(camp, pawn);
                if (ownTend != null) return camp.Doing(pawn, CampDoing.Chores, ownTend);
                // Hurt, with no healer of their own: to their bed, asking for the colony's doctor, paid in silver (CampDoctor.cs).
                var askDoctor = CampDoctor.AskJob(camp, pawn);
                if (askDoctor != null) return camp.Doing(pawn, CampDoing.Rest, askDoctor);
                // An errand into the colony an ask or a request sent them on (CampRequests.cs).
                var errand = camp.ErrandJob(pawn);
                if (errand != null) return errand;
                // Something to bring over for the colony: gathered, milked, from the stock or bought (CampCarry.cs).
                var carry = camp.CarryJob(pawn);
                if (carry != null) return carry;
                var tend = Tend(camp, pawn);
                if (tend != null) return tend;
            }
            // A baby is carried and kept by the grown-ups; it chooses nothing.
            if (pawn.DevelopmentalStage.Baby()) return null;
            // Just at their spot: each takes it in a moment before setting to, over a spread of minutes, not on one tick.
            if (camp.TakingItIn(pawn)) return null;
            // Their goods put away before anything they'd choose for themselves, once their camp stands (CampDayMath.PutsAwayFirst):
            // what lies loose into their stores, what has no room and they brought back in a pack, and a store going up for
            // goods with no room built first, by two of them at most.
            if (CampDayMath.PutsAwayFirst(adult, part == CampHour.Night, camp.phase == CampPhase.Living, camp.packingFor != null))
            {
                var away = camp.PutAwayJob(pawn);
                if (away != null) return camp.Serve(pawn, CampNeed.Store, camp.Doing(pawn, CampDoing.Chores, away));
                if (camp.StoreGoingUp && camp.Here.Count(o => o != pawn && camp.DoingOf(o) == CampDoing.Build) < 2)
                {
                    var store = Build(camp, pawn);
                    // Goods with no room on a shelf: the store going up is a need (NpcGiveTake.cs, CampNeed.Room).
                    if (store != null) return camp.Serve(pawn, CampNeed.Room, camp.Doing(pawn, CampDoing.Build, store));
                }
            }
            // What the camp is short of, for those best placed: food work while their food runs short (CampMind.cs).
            var needJob = FoodNeedJob(camp, pawn, part);
            if (needJob != null) return needJob;
            // The one of them off on their own: a look at a place on the land, a wild animal to tame (CampTrips.cs).
            var trip = camp.TripJob(pawn, part);
            if (trip != null) return trip;
            // Give and take: the colony's harvest they offered to help with, something gone bad to their fire, firewood, saplings (NpcGiveTake.cs).
            var giveTake = camp.GiveTakeJob(pawn, part);
            if (giveTake != null) return giveTake;
            // Then what they choose for themselves among what is open to them, held a while (CampRhythm.cs).
            return camp.Chosen(pawn, own, part);
        }

        // ---------------- Needs ----------------

        /// <summary>
        /// A meal: at their table where they have one (a seat facing it), else by the fire; one cooked at their fire taken
        /// first when they carry none. Now and then by day at a free seat at the colony's table near them, more often with no
        /// table of their own (NPC mind 3, point 11).
        /// </summary>
        private static Job Eat(Camp camp, Pawn pawn, CampHour part)
        {
            if (Camp.MealsOf(pawn) == 0) return camp.TakeMealJob(pawn);
            var at = camp.SeatAtTable(pawn);
            if (NpcMind.On && part != CampHour.Night && camp.phase == CampPhase.Living && !camp.Hostile && CampDefOf.Council_CampEatColony != null
                && Rand.Chance(NpcShopMath.ColonyTableChance(at.HasValue)))
            {
                var colony = IdleHours.ColonySeat(pawn, NpcShopMath.ColonyReach);
                if (colony.HasValue) return JobMaker.MakeJob(CampDefOf.Council_CampEatColony, colony.Value.seat, colony.Value.table);
            }
            if (at.HasValue) return JobMaker.MakeJob(CampDefOf.Council_CampEat, at.Value.seat, at.Value.table);
            return JobMaker.MakeJob(CampDefOf.Council_CampEat, SitCell(camp, pawn), camp.FireCell);
        }

        private static Job Sleep(Camp camp, Pawn pawn)
        {
            // Their own bed: the one they hold, else a free one they claim (a bed each, CampSite.Layout).
            var bed = camp.BedFor(pawn);
            if (bed != null && pawn.CanReserveAndReach(bed, PathEndMode.OnCell, Danger.Some, bed.SleepingSlotsCount, 0)) return JobMaker.MakeJob(JobDefOf.LayDown, bed);
            var map = pawn.Map;
            if (!CellFinder.TryFindRandomCellNear(camp.FireCell, map, 4, c => c.Standable(map) && c != camp.FireCell && c.GetFirstPawn(map) == null && c.GetEdifice(map) == null && !c.Roofed(map), out var cell))
                cell = pawn.Position;
            return JobMaker.MakeJob(JobDefOf.LayDown, cell);
        }

        /// <summary>A colonist lying hurt out in the open near the camp: their healer goes to them.</summary>
        private static Job Tend(Camp camp, Pawn pawn)
        {
            var med = pawn.skills?.GetSkill(SkillDefOf.Medicine);
            if (med == null || med.TotallyDisabled || med.Level < 4 || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)) return null;
            var map = pawn.Map;
            var home = map.areaManager.Home;
            foreach (var c in map.mapPawns.FreeColonistsSpawned)
            {
                if (!c.Downed || c.InBed() || !c.health.HasHediffsNeedingTend() || c.Position.Roofed(map) || (home != null && home[c.Position])) continue;
                if (!c.Position.InHorDistOf(camp.center, CampSite.WorkRadius + 6f)) continue;
                if (camp.Here.Any(p => p != pawn && p.CurJobDef == CampDefOf.Council_CampTend && p.CurJob.targetA.Thing == c)) continue;
                if (!pawn.CanReach(c, PathEndMode.Touch, Danger.Some)) continue;
                return JobMaker.MakeJob(CampDefOf.Council_CampTend, c);
            }
            return null;
        }

        // ---------------- Building ----------------

        /// <summary>
        /// Building their camp and what they add to it: ground a plan waits on cleared first; then, nearest first, a frame
        /// with all its materials finished, their own materials carried to a blueprint or frame, whatever is in the way
        /// cleared (BuildStep); and when their pieces are short of something the land gives, it gathered (CampGather.cs).
        /// </summary>
        private static Job Build(Camp camp, Pawn pawn)
        {
            if (CanBuild(pawn) || !pawn.WorkTagIsDisabled(WorkTags.Hauling))
            {
                // Ground a plan waits on: plain rock mined, a tree felled first, as a player's builders would.
                foreach (var plan in camp.plans.Where(x => x.waiting && !x.placed && !x.dropped).OrderBy(x => x.cell.DistanceToSquared(pawn.Position)))
                {
                    var block = camp.Blocking(plan);
                    if (block == null || camp.Here.Any(o => o != pawn && o.CurJob?.targetA.Thing == block) || !pawn.CanReserveAndReach(block, PathEndMode.Touch, Danger.Some)) continue;
                    if (block.def.mineable && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Mining))
                    {
                        camp.Worked(block.Position);
                        var mine = JobMaker.MakeJob(JobDefOf.Mine, block);
                        mine.ignoreDesignations = true;
                        return mine;
                    }
                    if (block is Plant tree && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting))
                    {
                        camp.Worked(tree.Position);
                        camp.treesFelled++;
                        return JobMaker.MakeJob(JobDefOf.CutPlant, tree);
                    }
                }
                var goods = camp.BuildGoods();
                foreach (var t in camp.Unfinished().OrderBy(t => t.Position.DistanceToSquared(pawn.Position)))
                {
                    var job = BuildStep(camp, pawn, t, goods, out _);
                    if (job != null) return job;
                }
            }
            // Short of something the land gives: a tree felled, rock mined, stone dressed (CampGather.cs).
            return camp.GatherForBuildJob(pawn);
        }

        /// <summary>
        /// Their beds before they sleep (NpcRhythmMath.BedFirst): the camp's unbuilt beds and tents that are beds, nearest first,
        /// each a step of building (BuildStep: their materials carried to it, the frame set down, built). Null when none is
        /// left or none can be worked on now (nothing to build it with), and they sleep.
        /// </summary>
        private static Job BedWork(Camp camp, Pawn pawn)
        {
            if (!CanBuild(pawn) && pawn.WorkTagIsDisabled(WorkTags.Hauling)) return null;
            var beds = camp.Unfinished().Where(IsBedWork).ToList();
            if (beds.Count == 0) return null;
            var goods = camp.BuildGoods();
            foreach (var t in beds.OrderBy(t => t.Position.DistanceToSquared(pawn.Position)))
            {
                var job = BuildStep(camp, pawn, t, goods, out _);
                if (job != null) return job;
            }
            return null;
        }

        /// <summary>A blueprint or frame of a bed (a bedroll, a bed, a tent that is a bed).</summary>
        public static bool IsBedWork(Thing t) => t?.def?.entityDefToBuild is ThingDef d && d.IsBed;

        /// <summary>Construction is open to this camper (their story and health allow it).</summary>
        public static bool CanBuild(Pawn pawn) => pawn != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction);

        /// <summary>This camper has the skill a building asks of its builder (construction, and art for a sculpted piece).</summary>
        public static bool Skilled(Pawn pawn, BuildableDef def)
        {
            if (def == null) return true;
            int Level(SkillDef s) => pawn.skills?.GetSkill(s) is SkillRecord r && !r.TotallyDisabled ? r.Level : 0;
            return (def.constructionSkillPrerequisite <= 0 || Level(SkillDefOf.Construction) >= def.constructionSkillPrerequisite)
                   && (def.artisticSkillPrerequisite <= 0 || Level(SkillDefOf.Artistic) >= def.artisticSkillPrerequisite);
        }

        /// <summary>
        /// What this camper does for one blueprint or frame of theirs now, or null with the reason (for the dev report too):
        /// a frame with all its materials finished by their own construction job (JobDriver_CampBuild); a blueprint of
        /// nothing set down as a frame; their own materials carried to it; bushes and trees in the way felled and their
        /// own goods moved aside. Anything else in the way (the colony's things, a plant someone marked or sowed) is left
        /// be: the piece waits.
        /// </summary>
        public static Job BuildStep(Camp camp, Pawn pawn, Thing t, List<Thing> goods, out string why)
        {
            why = null;
            if (t == null || t.Destroyed)
            {
                why = "gone";
                return null;
            }
            // One of them at a frame at a time, by their own count rather than the game's reservations: nothing of the colony's
            // or of another mod's that reserves or refuses a stranger's frame keeps them from their own (CampGather.cs).
            if (t is Frame && camp.Here.Any(o => o != pawn && o.CurJob != null && o.CurJob.def == CampGatherDefOf.Rimfolk_CampBuild && o.CurJob.targetA.Thing == t))
            {
                why = "another of them is building it";
                return null;
            }
            if (!pawn.CanReach(t, PathEndMode.Touch, Danger.Some))
            {
                why = "no way to it";
                return null;
            }
            var block = GenConstruct.FirstBlockingThing(t, pawn);
            if (block != null)
            {
                if (!Clearable(camp, block))
                {
                    why = "in the way: " + block.LabelShort;
                    return null;
                }
                var clear = GenConstruct.HandleBlockingThingJob(t, pawn);
                if (clear == null)
                {
                    why = "can't clear " + block.LabelShort;
                    return null;
                }
                // A tree felled or rock mined to clear the ground: what it leaves is theirs (their logs, their stone).
                if (clear.def == JobDefOf.CutPlant || clear.def == JobDefOf.Mine) camp.Worked(block.Position);
                if (clear.def == JobDefOf.CutPlant && block is Plant p && p.def.plant.IsTree) camp.treesFelled++;
                return clear;
            }
            var builds = t.def.entityDefToBuild;
            if (t is Frame f && f.IsCompleted())
            {
                if (!CanBuild(pawn)) why = "doesn't build";
                else if (!Skilled(pawn, builds)) why = "lacks the skill";
                else return JobMaker.MakeJob(CampGatherDefOf.Rimfolk_CampBuild, f);
                return null;
            }
            var cost = t is Frame frame ? frame.TotalMaterialCost() : (t as Blueprint_Build)?.TotalMaterialCost();
            if (t is Blueprint_Build bp && cost.NullOrEmpty())
            {
                if (CanBuild(pawn)) return JobMaker.MakeJob(JobDefOf.PlaceNoCostFrame, bp);
                why = "doesn't build";
                return null;
            }
            if (cost == null)
            {
                why = "not theirs to build";
                return null;
            }
            var job = Deliver(camp, pawn, t, cost, goods);
            if (job == null) why = pawn.WorkTagIsDisabled(WorkTags.Hauling) ? "doesn't carry" : "nothing of theirs to bring";
            return job;
        }

        /// <summary>What they may clear off a building spot (CampTake): wild plants nobody has sown or marked, chunks and cheap things nobody owns, their own goods, plain rock.</summary>
        private static bool Clearable(Camp camp, Thing t)
        {
            if (t.def.category == ThingCategory.Plant) return !(t is Plant p && p.sown) && t.Spawned && t.Map.designationManager.DesignationOn(t) == null && CampTake.May(t, camp);
            if (t.def.category == ThingCategory.Item) return camp.Owns(t) || CampTake.May(t, camp);
            return t.def.mineable && CampTake.PlainRock(t.def) && CampTake.May(t, camp);
        }

        /// <summary>
        /// Their own materials to a blueprint or frame: their goods, or what their own work left lying (the logs of a tree
        /// they felled for it, carried straight over), never anyone else's; less what is already on its way to it.
        /// </summary>
        private static Job Deliver(Camp camp, Pawn pawn, Thing target, List<ThingDefCountClass> cost, List<Thing> goods)
        {
            if (pawn.WorkTagIsDisabled(WorkTags.Hauling)) return null;
            foreach (var need in cost)
            {
                if (need?.thingDef == null) continue;
                int n = target is Frame f ? f.ThingCountNeededWithEnroute(need.thingDef, pawn)
                    : ((IConstructible)target).ThingCountNeeded(need.thingDef) - (target is IHaulEnroute e ? pawn.Map.enrouteManager.GetEnroute(e, need.thingDef, pawn) : 0);
                if (n <= 0) continue;
                var res = goods.Where(g => g.def == need.thingDef && g.Spawned && !g.Destroyed && pawn.CanReserveAndReach(g, PathEndMode.ClosestTouch, Danger.Some))
                    .OrderBy(g => g.Position.DistanceToSquared(pawn.Position)).FirstOrDefault();
                if (res == null) continue;
                camp.Own(res);
                var job = JobMaker.MakeJob(JobDefOf.HaulToContainer, res, target);
                job.count = Mathf.Min(n, res.stackCount);
                job.haulMode = HaulMode.ToContainer;
                return job;
            }
            return null;
        }

        // ---------------- Fetching ----------------

        /// <summary>Their kills, carried back to be dressed at their butchering spot (or by the fire), and the wood from the trees they felled, to the stash.</summary>
        private static Job Fetch(Camp camp, Pawn pawn)
        {
            if (pawn.WorkTagIsDisabled(WorkTags.Hauling)) return null;
            var map = pawn.Map;
            var home = map.areaManager.Home;
            var killSpot = camp.KillSpot;
            foreach (var k in camp.kills)
            {
                var corpse = k?.Corpse;
                if (corpse == null || !corpse.Spawned || corpse.Position.InHorDistOf(killSpot, 2.5f)) continue;
                // Carried off into the colony's stockpiles or home since: not theirs to fetch back.
                if (InColony(corpse, home)) continue;
                if (!pawn.CanReserveAndReach(corpse, PathEndMode.ClosestTouch, Danger.Some)) continue;
                return HaulTo(camp, pawn, corpse, killSpot);
            }
            foreach (var cell in camp.felled)
            {
                if (!cell.InBounds(map)) continue;
                foreach (var t in GenRadial.RadialDistinctThingsAround(cell, map, 2.5f, true))
                {
                    // What their felling, mining or gathering left lying there: the game drops what a stranger cuts or
                    // digs forbidden to the colony, so what the colony can use (its own, cut nearby) is never taken, nor
                    // anything in its stockpiles.
                    if (t.def.category != ThingCategory.Item || !t.def.EverHaulable || camp.Owns(t) || !t.IsForbidden(Faction.OfPlayer) || InColony(t, home)) continue;
                    bool wood = t.def == ThingDefOf.WoodLog || (t.def.stuffProps?.categories?.Contains(StuffCategoryDefOf.Woody) ?? false);
                    bool gathered = t.def.IsNutritionGivingIngestible || t.def.IsMedicine;
                    if (!wood && !gathered && !CampTake.StoneChunk(t.def)) continue;
                    if (!pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
                    var job = HaulToStash(camp, pawn, t);
                    // A word as they carry it in, by what it is: their [carry] lines for wood, stone or what they gathered.
                    if (job != null) camp.SayMoment(pawn, "carry", 0.2f, wood ? "wood" : gathered ? "gathered" : "stone");
                    return job;
                }
            }
            // Their own goods lying away from where they belong (dropped, refunded), unless the colony has carried them
            // off: bodies by the butchering spot, the rest at the stash. What they put out has its own place (porters move it).
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
            {
                if (!camp.Owns(t) || !t.Spawned || camp.IsProp(t) || camp.IsWare(t) || camp.InOwnStore(t) || InColony(camp, t) || !t.Position.InHorDistOf(camp.center, camp.FetchRadius)) continue;
                var to = t is Corpse ? killSpot : camp.stash;
                if (t.Position.InHorDistOf(to, 3.5f)) continue;
                if (!pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
                return HaulToStash(camp, pawn, t, to);
            }
            return null;
        }

        /// <summary>In the colony's stockpiles or home area (only for a spawned thing); their own stores are not the colony's.</summary>
        private static bool InColony(Thing t, Area home) => StoreUtility.IsInAnyStorage(t) || (home != null && home[t.Position]);

        private static bool InColony(Camp camp, Thing t) => camp.InColonyStore(t);

        /// <summary>
        /// One of their things (made theirs now) carried to the stash: into one of their stores where one takes it and has
        /// room (their shelf, a basket, a firewood rack: CampStore.cs), else set down on the ground beside it; a body to
        /// <paramref name="to"/> (the butcher's spot).
        /// </summary>
        internal static Job HaulToStash(Camp camp, Pawn pawn, Thing t, IntVec3? to = null)
        {
            if (!(t is Corpse))
            {
                camp.Own(t);
                var stow = camp.StowJobFor(pawn, t);
                if (stow != null) return stow;
            }
            return HaulTo(camp, pawn, t, to ?? camp.stash);
        }

        /// <summary>One of their things (made theirs now) carried to a free spot near <paramref name="to"/>.</summary>
        private static Job HaulTo(Camp camp, Pawn pawn, Thing t, IntVec3 to)
        {
            var map = pawn.Map;
            // A free spot there that nobody else is bound for: a taken one fails the job (with an error) at once.
            if (!CellFinder.TryFindRandomCellNear(to, map, 2, c => c.Standable(map) && c.GetFirstItem(map) == null && c.GetEdifice(map) == null
                                                              && pawn.CanReserve(c) && pawn.CanReach(c, PathEndMode.OnCell, Danger.Some), out var cell))
                return null;
            camp.Own(t);
            var job = JobMaker.MakeJob(JobDefOf.HaulToCell, t, cell);
            job.count = t.stackCount;
            job.haulMode = HaulMode.ToCellNonStorage;
            return job;
        }

        // ---------------- Their doings (CampRhythm.cs) ----------------

        /// <summary>
        /// The job for one of the doings they may choose (NpcRhythmMath), or null when there's none of it for them now.
        /// <paramref name="hour"/> is the hour as they live it (NpcRhythmMath.OwnHour).
        /// </summary>
        internal static Job JobOf(Camp camp, Pawn pawn, CampDoing d, int hour, CamperFacts f)
        {
            switch (d)
            {
                case CampDoing.Rest: return camp.RestJob(pawn);
                // Building their camp and what they add to it, and gathering what it needs (CampGather.cs): as they set up, at
                // any waking hour; once it stands, in their working hours.
                case CampDoing.Build: return CampGatherMath.BuildHour(hour, camp.phase == CampPhase.Building) && camp.BuildWork() ? Build(camp, pawn) : null;
                case CampDoing.Chores: return Chores(camp, pawn);
                case CampDoing.Labour: return camp.phase == CampPhase.Living ? Labour(camp, pawn) : null;
                case CampDoing.Cook: return Kitchen(camp, pawn, hour);
                case CampDoing.Animals: return camp.AnimalJob(pawn);
                // One of them walks over to buy what the camp needs at the colony's market stalls (CampMarket.cs).
                case CampDoing.Market: return camp.MarketJob(pawn);
                case CampDoing.Fire: return FireJob(camp, pawn);
                case CampDoing.Talk: return camp.TalkJob(pawn);
                case CampDoing.Game: return camp.GameJob(pawn);
                case CampDoing.Stories: return camp.StoriesJob(pawn);
                case CampDoing.Listen: return camp.ListenJob(pawn);
                case CampDoing.Pray: return camp.PrayJob(pawn);
                case CampDoing.Practise: return camp.PractiseJob(pawn);
                case CampDoing.Mend: return camp.MendOwnJob(pawn);
                case CampDoing.Pastime: return camp.PastimeJob(pawn);
                case CampDoing.Walk: return camp.WalkRoundJob(pawn);
                case CampDoing.Play: return camp.PlayJob(pawn);
                default: return null;
            }
        }

        /// <summary>A seat by their fire, facing it.</summary>
        internal static Job FireJob(Camp camp, Pawn pawn) => JobMaker.MakeJob(CampDefOf.Council_CampSit, SitCell(camp, pawn), camp.FireCell);

        /// <summary>
        /// The camp's chores: their kills fetched to the butchering spot and the wood of their felling to the stash, the fire
        /// built up, what they brought to build with back in a pack, their goods put away in their own storage, a porter's
        /// load, a piece of their camp mended, the filth on their ground cleaned (the orderly often, the careless seldom).
        /// None at all: not looked for again for an hour.
        /// </summary>
        private static Job Chores(Camp camp, Pawn pawn)
        {
            var job = Fetch(camp, pawn);
            if (job != null) return job;
            job = camp.TendFireJob(pawn);
            if (job != null) return job;
            // What they brought to build with and didn't use, back in a pack once the camp stands (CampStore.cs).
            job = camp.RepackJob(pawn);
            if (job != null) return job;
            // Their goods lying loose carried into their own storage: the shelf, a basket, a firewood rack, their store tent (CampStore.cs).
            job = camp.StowJob(pawn);
            if (job != null) return job;
            // Porters: a load carried between the beasts and the fire, and back (CampKindDef.campGoods carryTo).
            job = Carry(camp, pawn);
            if (job != null) return job;
            // A piece of their camp worn down, mended (CampDay.cs).
            job = camp.LabourJob(pawn, CampLabour.Mend);
            if (job != null) return job;
            if (Rand.Chance(CampDayMath.CleanChance(camp.Tidy)))
            {
                job = camp.CleanJob(pawn);
                if (job != null) return job;
            }
            camp.NoChores();
            return null;
        }

        /// <summary>
        /// Supper cooked at the fire by their best cook at their supper hour (another of them only once it's late and nobody
        /// is at it), meal by meal by the game's recipes, and a kill of theirs dressed (by day too, with a butchering spot of their own).
        /// </summary>
        private static Job Kitchen(Camp camp, Pawn pawn, int hour)
        {
            if (hour >= 17 || camp.ButchersByDay)
            {
                var dress = Butcher(camp, pawn);
                if (dress != null) return dress;
            }
            // Supper: the game's own meal recipes at their hearth or fire, from their raw food or provisions, two meals each
            // set down for them to take (CampMake.cs); the best cook, another once it's late.
            if (camp.lastCookDay != GenDate.DaysPassed && GenLocalDate.HourOfDay(camp.map) >= 16 && (pawn == Cook(camp) || hour >= 19))
                return camp.CookJob(pawn);
            return null;
        }

        /// <summary>A kill of theirs lying at the camp, dressed where it lies (at their butchering spot, where they bring them).</summary>
        private static Job Butcher(Camp camp, Pawn pawn)
        {
            if (pawn.WorkTagIsDisabled(WorkTags.ManualSkilled) || Busy(camp, CampDefOf.Council_CampButcher)) return null;
            var corpse = camp.KillsAtCamp().FirstOrDefault(c => !RottableUtility.IsDessicated(c) && pawn.CanReserveAndReach(c, PathEndMode.Touch, Danger.Some));
            return corpse != null ? JobMaker.MakeJob(CampDefOf.Council_CampButcher, corpse) : null;
        }

        private static Pawn Cook(Camp camp) =>
            camp.Here.Where(p => !p.DevelopmentalStage.Juvenile() && !p.WorkTagIsDisabled(WorkTags.Cooking))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0).FirstOrDefault();

        private static bool Busy(Camp camp, JobDef def) => camp.Here.Any(p => p.CurJobDef == def);

        /// <summary>
        /// The day's work, when they take it up: mending one of the colony's buildings as a gift (their smith), their
        /// trader's stall, their own work on the land (their kind's), the hunt, the felling, then the rest of the day's work
        /// by their kind's callings and what they're good at, and their kind's own task. Null once the day's work is done.
        /// </summary>
        private static Job Labour(Camp camp, Pawn pawn)
        {
            var kind = camp.kind;
            // Mending one of the colony's buildings as a gift: their smith walks over and does it (CampLook.cs).
            if (camp.RepairPending && !Busy(camp, CampDefOf.Council_CampRepair) && pawn == camp.Smith())
            {
                var mend = camp.RepairJob(pawn);
                if (mend != null) return mend;
            }
            // Their trader keeps to the stall, where the colony can find them.
            if (pawn == camp.trader && kind.task != null) return Task(camp, pawn);
            // Their own work on the land: fishing, stripping the ruins, reaping, mending the hull, watching (CampKindsLand.cs).
            var landWork = camp.LandJob(pawn);
            if (landWork != null) return landWork;
            if (camp.dayHunts < camp.huntsToday && camp.prey.Count == 0 && CanHunt(pawn))
            {
                var animal = Prey(camp, pawn);
                if (animal != null)
                {
                    camp.prey.Add(animal);
                    var job = JobMaker.MakeJob(JobDefOf.Hunt, animal);
                    job.ignoreDesignations = true;
                    job.killIncappedTarget = true;
                    return job;
                }
            }
            // Woodcutters fell side by side, half their hands at once; anyone else one tree at a time.
            if (camp.dayChops + camp.trees.Count < camp.chopsToday && camp.trees.Count < camp.Fellers && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting))
            {
                var tree = Tree(camp, pawn);
                if (tree != null)
                {
                    camp.trees.Add(tree);
                    camp.SayLine(pawn, "chop", 0.2f);
                    return JobMaker.MakeJob(JobDefOf.CutPlant, tree);
                }
            }
            // The rest of the day's work, by their kind's callings and what they're good at (CampDayMath.Order): plain rock,
            // wild plants, a catch, something made at their spot (hauling and mending are their chores).
            foreach (var w in CampDayMath.Order(kind.works, x => Camp.SkillFor(pawn, x)))
            {
                // Their bench is tried with the rest of the day's work below, unless it is their calling.
                if (w == CampLabour.Haul || w == CampLabour.Mend || (w == CampLabour.Craft && !camp.Calls(w))) continue;
                var job = camp.LabourJob(pawn, w);
                if (job != null) return job;
            }
            // The land's share done: the rest of the day at their benches, with their beasts, in their garden, keeping the
            // camp, hauling, by what they're best at (CampWorkdayMath.After), before their kind's own task.
            foreach (var w in CampWorkdayMath.After(x => Camp.SkillFor(pawn, x)))
            {
                var job = camp.LabourJob(pawn, w);
                if (job != null) return job;
            }
            return kind.task != null ? Task(camp, pawn) : null;
        }

        /// <summary>
        /// A porter's load: one of the goods they put out that has two places (by the beasts, at the stall), carried from
        /// the one it's at to the other. Never more than two porters at once.
        /// </summary>
        private static Job Carry(Camp camp, Pawn pawn)
        {
            if (camp.props.Count == 0 || pawn.WorkTagIsDisabled(WorkTags.Hauling) || pawn == camp.trader) return null;
            if (camp.Here.Count(p => p != pawn && p.CurJobDef == JobDefOf.HaulToCell && camp.IsProp(p.CurJob.targetA.Thing)) >= 2) return null;
            foreach (var t in camp.props.InRandomOrder())
            {
                var g = camp.GoodsOf(t);
                if (g?.carryTo == null || t.Destroyed || !t.Spawned || !camp.Owns(t)) continue;
                var home = camp.Spot(g.at);
                var far = camp.Spot(g.carryTo);
                if (!home.IsValid || !far.IsValid || !pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
                var job = HaulTo(camp, pawn, t, CampLookMath.CarryOut(t.Position.DistanceTo(home)) ? far : home);
                if (job == null) continue;
                camp.SayMoment(pawn, "carry", 0.3f, "goods");
                return job;
            }
            return null;
        }

        /// <summary>Drovers see to the herd itself, among the beasts (their kind's task at the herd); null with no beast of theirs about.</summary>
        internal static Job HerdTask(Camp camp, Pawn pawn)
        {
            var map = pawn.Map;
            if (camp.kind?.task == null || camp.kind.taskAt != "herd") return null;
            var beast = camp.herd.Where(a => a != null && a.Spawned && !a.Dead && a.Map == map && camp.GroupOf(a)?.follow != true && pawn.CanReach(a, PathEndMode.Touch, Danger.Some)).RandomElementWithFallback();
            if (beast == null) return null;
            if (!CellFinder.TryFindRandomCellNear(beast.Position, map, 2, c => c.Standable(map) && c.GetEdifice(map) == null && c.GetFirstPawn(map) == null, out var cell)) cell = beast.Position;
            camp.SayMoment(pawn, "herd", 0.25f);
            return JobMaker.MakeJob(camp.kind.task, cell, beast);
        }

        private static Job Task(Camp camp, Pawn pawn)
        {
            var map = pawn.Map;
            IntVec3 cell;
            LocalTargetInfo face;
            // Drovers see to the herd itself, among the beasts.
            if (camp.kind.taskAt == "herd")
            {
                var herdJob = HerdTask(camp, pawn);
                if (herdJob != null) return herdJob;
            }
            // At their trade's workshop where one stands (the smith at the forge, the healer at the shelf of remedies), else where their kind works.
            var at = camp.TradeWorkshop() ?? camp.plans.FirstOrDefault(p => p.role == camp.kind.taskAt)?.Built(map, camp.faction);
            if (at != null)
            {
                face = at;
                var root = at.def.hasInteractionCell ? at.InteractionCell : at.Position;
                if (!CellFinder.TryFindRandomCellNear(root, map, 1, c => c.Standable(map) && c.GetEdifice(map) == null && c.GetFirstPawn(map) == null, out cell)) cell = root;
            }
            else
            {
                face = camp.FireCell;
                if (!CellFinder.TryFindRandomCellNear(camp.center, map, CampSite.CoreRadius + 2, c => c.Standable(map) && c.GetEdifice(map) == null && !c.Roofed(map) && !(map.areaManager.Home?[c] ?? false), out cell)) cell = pawn.Position;
            }
            return JobMaker.MakeJob(camp.kind.task, cell, face);
        }

        private static bool CanHunt(Pawn pawn) => GamePrey.CanHunt(pawn);

        /// <summary>
        /// A wild animal near the camp that is fair game (GamePrey: nobody's, no predator, nothing big or rare, none that
        /// would turn on them), well away from the colony.
        /// </summary>
        private static Pawn Prey(Camp camp, Pawn hunter)
        {
            int key = camp.id * 2;
            if (Searched(key)) return null;
            var map = hunter.Map;
            Pawn best = null;
            float bestD = float.MaxValue;
            foreach (var a in map.mapPawns.AllPawnsSpawned)
            {
                if (a.Faction != null || a.RaceProps == null || !a.RaceProps.Animal || !GamePrey.Fits(a, hunter)) continue;
                if (!camp.MayWork(a.Position)) continue;
                // Nobody of the colony (people or animals) anywhere near the line of fire.
                if (camp.ColonyInLineOfFire(hunter.Position, a.Position)) continue;
                float d = a.Position.DistanceToSquared(camp.center);
                if (d >= bestD || !hunter.CanReserveAndReach(a, PathEndMode.Touch, Danger.Some)) continue;
                best = a;
                bestD = d;
            }
            if (best == null) nextSearch[key] = Now + GenDate.TicksPerHour * 2;
            return best;
        }

        /// <summary>
        /// A grown tree near the camp that nobody planted and nobody has marked, well away from the colony (Camp.Fellable);
        /// one that gives <paramref name="wood"/> when it is named (a tree felled for their building).
        /// </summary>
        internal static Plant Tree(Camp camp, Pawn pawn, ThingDef wood = null)
        {
            int key = wood == null ? camp.id * 2 + 1 : -(camp.id * 2 + 1);
            if (Searched(key)) return null;
            var map = pawn.Map;
            Plant best = null;
            float bestD = float.MaxValue;
            foreach (var t in GenRadial.RadialDistinctThingsAround(camp.center, map, CampSite.WorkRadius, true))
            {
                if (!(t is Plant p) || (wood != null && p.def.plant?.harvestedThingDef != wood) || !camp.Fellable(p)) continue;
                if (camp.trees.Contains(p) || camp.Here.Any(o => o != pawn && o.CurJob?.targetA.Thing == p)) continue;
                float d = p.Position.DistanceToSquared(camp.center);
                if (d >= bestD) continue;
                if (!pawn.CanReserveAndReach(p, PathEndMode.Touch, Danger.Some) || !PlantUtility.PawnWillingToCutPlant_Job(p, pawn)) continue;
                best = p;
                bestD = d;
            }
            if (best == null) nextSearch[key] = Now + GenDate.TicksPerHour * 3;
            return best;
        }

        /// <summary>A free spot near the fire to sit, eat or cook at: one of their seats round the fire where one is free (CampGrow.cs).</summary>
        public static IntVec3 SitCell(Camp camp, Pawn pawn)
        {
            var map = pawn.Map;
            var fire = camp.FireCell;
            var seat = camp.FireSeat(pawn);
            if (seat.IsValid) return seat;
            if (CellFinder.TryFindRandomCellNear(fire, map, 2, c => c != fire && c.Standable(map) && c.GetEdifice(map) == null && c.GetFirstPawn(map) == null && !c.Roofed(map), out var cell))
                return cell;
            return CellFinder.RandomClosewalkCellNear(fire, map, 3);
        }

        // ---------------- When a camp job is done ----------------

        /// <summary>A camp job's work begins, where it is done (JobDriver_CampTask): what is said as it begins (CampRhythm.cs).</summary>
        public static void Begun(Pawn pawn, Job job)
        {
            var camp = CampTracker.CampOf(pawn);
            if (camp == null || job == null) return;
            try
            {
                camp.Begun(pawn, job);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp job begun " + job.def?.defName, e);
            }
        }

        public static void Done(Pawn pawn, Job job)
        {
            var camp = CampTracker.CampOf(pawn);
            if (camp == null || job == null) return;
            var def = job.def;
            try
            {
                if (def == CampDefOf.Council_CampEat || def == CampDefOf.Council_CampEatColony) EatMeal(pawn);
                else if (def == CampDefOf.Council_CampCook)
                {
                    camp.lastCookDay = GenDate.DaysPassed;
                    camp.Cooked(pawn);
                }
                else if (def == CampDefOf.Council_CampButcher) camp.Butchered(pawn, job.targetA.Thing as Corpse);
                else if (def == CampDefOf.Council_CampTend)
                {
                    var patient = job.targetA.Thing as Pawn;
                    if (patient != null && !patient.Dead && patient.health.HasHediffsNeedingTend())
                    {
                        // One of their own (CampMind.cs): tended where they were held still beside them, with their own
                        // medicine if they have any, and nothing owed.
                        if (camp.Has(patient))
                        {
                            if (patient.Spawned && patient.Map == pawn.Map && pawn.Position.InHorDistOf(patient.Position, 3f))
                                TendUtility.DoTend(pawn, patient, camp.OwnMedicine() as Medicine);
                        }
                        else
                        {
                            TendUtility.DoTend(pawn, patient, null);
                            camp.Tended(pawn, patient);
                        }
                    }
                }
                else if (def.defName == "Council_CampProspect") camp.Prospected(pawn);
                else if (def == CampDefOf.Council_CampFarewell) camp.LookedIn(pawn, job.targetA.Thing as Pawn);
                else if (def == CampDefOf.Council_CampLayGift) camp.LaidGift(pawn, job.targetA.Cell);
                else if (def == CampDefOf.Council_CampRepair) camp.Repaired(pawn, job.targetA.Thing);
                else if (def == CampDefOf.Council_CampErrand || def == CampDefOf.Council_CampErrandTo || def == CampDefOf.Council_CampErrandDig) camp.ErrandWorked(pawn, job);
                else if (def == CampDefOf.Council_CampGather) camp.Gathered(pawn, job.targetA.Thing);
                else if (def == CampDefOf.Council_CampMilk || def == CampDefOf.Council_CampShear) camp.Milked(pawn, job.targetA.Thing as Pawn);
                // Their making is its own driver now (CampMake.cs); a job of the old kind saved mid-way just ends.
                else if (def == CampDayDefOf.Rimfolk_CampCraft) { }
                else if (def == CampWorkdayDefOf.Rimfolk_CampTrainBeast) camp.Trained(pawn, job.targetA.Thing as Pawn);
                else if (def == CampWorkdayDefOf.Rimfolk_CampTendGarden) camp.GardenTended(pawn);
                else if (def == CampWorkdayDefOf.Rimfolk_CampTakeMeal) camp.TookMeal(pawn, job.targetA.Thing);
                else if (def == CampDayDefOf.Rimfolk_CampMend) camp.Mended(pawn, job.targetA.Thing);
                else if (def == CampDayDefOf.Rimfolk_CampPack) camp.Packed(pawn, job.targetA.Thing as Building);
                else if (def == CampDayDefOf.Rimfolk_CampRepack) camp.Repacked(pawn, job.targetA.Thing);
                else if (def == CampGatherDefOf.Rimfolk_CampCutStone) camp.CutStone(pawn, job.targetC.Thing);
                else if (def == CampRhythmDefOf.Rimfolk_CampTendFire) camp.FireTended(pawn, job.targetA.Thing);
                else if (def == CampTripDefOf.Rimfolk_CampExplore) camp.Explored(pawn);
                else if (def == CampTripDefOf.Rimfolk_CampTame) camp.TameTried(pawn, job.targetA.Thing as Pawn);
                else if (camp.GiveTakeDone(pawn, job)) { }
                else camp.LandJobDone(pawn, job);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp job done " + def.defName, e);
            }
        }

        private static void EatMeal(Pawn pawn)
        {
            var need = pawn.needs?.food;
            var meal = pawn.inventory?.innerContainer?.FirstOrDefault(t => Camp.IsMeal(pawn, t));
            if (need == null || meal == null) return;
            float per = meal.GetStatValue(StatDefOf.Nutrition);
            float got;
            try
            {
                got = meal.Ingested(pawn, need.NutritionWanted);
            }
            catch (Exception e)
            {
                // The game's eating balked at food from a pack (a mod's meal, say): one meal eaten, plainly, so they
                // don't sit down to eat again and again.
                CouncilLog.WarnOnce("camp meal (" + meal.def.defName + ") eaten the plain way: " + e.Message);
                got = per;
                if (!meal.Destroyed) meal.SplitOff(1).Destroy();
            }
            need.CurLevel += got;
        }
    }

    /// <summary>
    /// Colonists' own recreation, now and then: walking over to the camp to sit by their fire and talk. Never for those
    /// who resent sharing the land (greedy, jealous), nor once things are tense, nor with a camp packing up or at war.
    /// </summary>
    public class JoyGiver_VisitCamp : JoyGiver
    {
        /// <summary>A camp settled in and at peace with the colony (not packing up, not at war), on this colonist's map.</summary>
        private static Camp Open(Pawn pawn)
        {
            if (pawn?.Map == null || CampTracker.Instance == null) return null;
            // The visitors or the neighbours settled for good, whichever is nearer.
            return CampTracker.Instance.All.Where(c => c.phase == CampPhase.Living && !c.Hostile && c.map == pawn.Map)
                .OrderBy(c => c.center.DistanceToSquared(pawn.Position)).FirstOrDefault();
        }

        public override float GetChance(Pawn pawn)
        {
            var c = Open(pawn);
            if (c == null || c.tension >= 60f || !pawn.IsFreeColonist) return 0f;
            var t = pawn.story?.traits;
            if (t != null && (t.HasTrait(TraitDefOf.Greedy) || t.HasTrait(TraitDefOf.Jealous))) return 0f;
            return base.GetChance(pawn);
        }

        public override Job TryGiveJob(Pawn pawn)
        {
            var c = Open(pawn);
            // The visit's ticking feeds recreation: never for someone without that need (it would fail every tick).
            if (c == null || !pawn.IsFreeColonist || pawn.Drafted || pawn.DevelopmentalStage.Baby() || pawn.needs?.joy == null) return null;
            if (!pawn.Position.InHorDistOf(c.center, 90f) || MapFacts.ThreatOn(pawn.Map)) return null;
            var map = pawn.Map;
            var fire = c.FireCell;
            if (!CellFinder.TryFindRandomCellNear(fire, map, 3, x => x != fire && x.Standable(map) && x.GetEdifice(map) == null && !x.Roofed(map) && x.GetFirstPawn(map) == null
                                                                  && pawn.CanReach(x, PathEndMode.OnCell, Danger.Some), out var cell)) return null;
            return JobMaker.MakeJob(def.jobDef, cell, fire);
        }
    }

    /// <summary>A colonist's visit to the camp: a chat with whoever is about, then sitting by their fire a while.</summary>
    public class JobDriver_VisitCamp : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // Over the moment they pack up or their people turn on the colony: nobody sits on at a fire that's now an enemy's.
            this.FailOn(() => CampTracker.Instance?.CampAt(job.targetB.Cell, pawn.Map) is Camp c ? c.phase != CampPhase.Living || c.Hostile || c.map != pawn.Map : true);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var visit = ToilMaker.MakeToil("VisitCamp");
            visit.initAction = () => CampTracker.Instance?.CampAt(job.targetB.Cell, pawn.Map)?.Visited(pawn);
            visit.defaultCompleteMode = ToilCompleteMode.Delay;
            visit.defaultDuration = Mathf.Max(600, job.def.joyDuration);
            visit.socialMode = RandomSocialMode.SuperActive;
            visit.handlingFacing = true;
            visit.tickIntervalAction = delta =>
            {
                if (job.targetB.IsValid) pawn.rotationTracker.FaceCell(job.targetB.Cell);
                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.EndJob);
            };
            yield return visit;
        }
    }

    /// <summary>
    /// A camp job: go to a spot (or to someone), spend a while there facing the fire or the work, then the job's
    /// effect (a meal eaten, supper cooked, a body butchered, a colonist tended, a find at the diggings, herbs gathered,
    /// a beast milked).
    /// </summary>
    public class JobDriver_CampTask : JobDriver
    {
        /// <summary>A look round a place on the land says which place (CampTrips.cs); the rest as the job's def has it.</summary>
        public override string GetReport()
        {
            try
            {
                var words = job != null && job.def == CampTripDefOf.Rimfolk_CampExplore ? CampTracker.CampOf(pawn)?.TripReport(pawn, job) : null;
                if (!words.NullOrEmpty()) return words;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp trip report", e);
            }
            return base.GetReport();
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // A body to butcher, a plant to gather from, a beast to milk: theirs alone while they work on it.
            var def = job.def;
            if ((def == CampDefOf.Council_CampButcher || def == CampDefOf.Council_CampGather || def == CampDefOf.Council_CampMilk || def == CampDefOf.Council_CampShear
                 || def == CampWorkdayDefOf.Rimfolk_CampTrainBeast || CampLand.Reserves(def) || NpcGiveTake.Reserves(def)) && job.targetA.HasThing)
                return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => CampTracker.CampOf(pawn) == null);
            var ext = job.def.GetModExtension<CampJobExtension>();
            if (job.targetA.HasThing)
            {
                this.FailOnDespawnedOrNull(TargetIndex.A);
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            }
            else yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var work = ToilMaker.MakeToil("CampTask");
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = Mathf.Max(60, Mathf.RoundToInt((ext?.ticks ?? 1000) * (ext != null && ext.paced ? NpcRhythms.Of(pawn).pace : 1f)));
            work.handlingFacing = true;
            work.socialMode = ext != null && ext.social ? RandomSocialMode.SuperActive : RandomSocialMode.Normal;
            work.initAction = () =>
            {
                // The beast stands for it, as for the colony's own milking; one of their own hurt stands to be tended (CampMind.cs).
                // Never woken for it: one asleep lies still.
                if (ext != null && ext.holdTarget && job.targetA.Thing is Pawn beast && beast.Spawned && !beast.Downed && !beast.Dead && beast.Awake())
                    PawnUtility.ForceWait(beast, work.defaultDuration + 30, pawn);
                // A word as it begins: to the one they talk with, the story begun, now and then on the watch (CampRhythm.cs).
                CampWork.Begun(pawn, job);
            };
            work.tickAction = () =>
            {
                // An ice fisher keeps their hole open (CampWinter.cs).
                if (pawn.IsHashIntervalTick(60)) CampLand.WorkTick(pawn, job);
                var face = job.targetB.IsValid ? job.targetB : job.targetA;
                if (face.IsValid && face.Cell != pawn.Position) pawn.rotationTracker.FaceCell(face.Cell);
                // Someone they came to see who has walked off: the visit is over.
                if (ext != null && ext.stayNear > 0f && job.targetA.Thing is Pawn other && !other.Position.InHorDistOf(pawn.Position, ext.stayNear))
                    EndJobWith(JobCondition.Incompletable);
            };
            if (ext != null && ext.repairEffect) work.WithEffect(() => job.targetA.Thing?.def?.repairEffect ?? EffecterDefOf.ConstructMetal, TargetIndex.A);
            if (ext?.Effecter != null) work.WithEffect(ext.Effecter, job.targetB.IsValid ? TargetIndex.B : TargetIndex.A);
            if (ext != null && ext.progress) work.WithProgressBarToilDelay(TargetIndex.A);
            yield return work;
            yield return Toils_General.Do(() => CampWork.Done(pawn, job));
        }
    }
}
