using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// A piece of making planned at one of a camp's benches, or a meal at their fire: the game's own recipe, the stacks of
    /// their goods it takes, the unfinished piece taken up again, the meals made from their provisions when no raw food is left.
    /// </summary>
    public sealed class CampMakePlan
    {
        public RecipeDef recipe;
        public Thing bench;
        public IntVec3 stand;
        public List<(Thing thing, int count)> use = new List<(Thing, int)>();
        public ThingDef stuff;
        public bool cooking;
        public int fromStores;
        public UnfinishedThing going;
    }

    // Making and cooking the game's way (CampWorkdayMath): the game's own recipes at their benches and their fire, the
    // ingredients carried from their goods, the game's work for the piece and its effects, an unfinished piece left at the
    // bench between stints, and what is made by the game's own making (GenRecipe), theirs: to their store or their trader's
    // stock; the meals at their fire for each to take and eat.
    public partial class Camp
    {
        [Unsaved] private Dictionary<int, CampMakePlan> pendingMakes;

        private static FieldInfo recipeField;
        private static bool recipeLooked;

        /// <summary>An unfinished piece is told its recipe the way the game's own bill does it (its private field: there is no other way without a bill).</summary>
        internal static bool CanMakeUnfinished
        {
            get
            {
                if (!recipeLooked)
                {
                    recipeLooked = true;
                    try
                    {
                        recipeField = AccessTools.Field(typeof(UnfinishedThing), "recipeInt");
                    }
                    catch (Exception e)
                    {
                        CouncilLog.WarnOnce("camp making: no recipe on unfinished things: " + e.Message);
                    }
                }
                return recipeField != null;
            }
        }

        internal static void SetRecipe(UnfinishedThing uft, RecipeDef r)
        {
            if (CanMakeUnfinished) recipeField.SetValue(uft, r);
        }

        /// <summary>The plan for a making or cooking job, handed to its driver as it starts.</summary>
        internal CampMakePlan TakePlan(Job job)
        {
            if (job == null || pendingMakes == null || !pendingMakes.TryGetValue(job.loadID, out var plan)) return null;
            pendingMakes.Remove(job.loadID);
            return plan;
        }

        private Job StartMaking(CampMakePlan plan)
        {
            var job = JobMaker.MakeJob(CampDayDefOf.Rimfolk_CampCraft, plan.stand, LocalTargetInfo.Invalid, plan.bench != null ? new LocalTargetInfo(plan.bench) : new LocalTargetInfo(FireCell));
            if (plan.use.Count > 0)
            {
                job.targetQueueB = plan.use.Select(u => new LocalTargetInfo(u.thing)).ToList();
                job.countQueue = plan.use.Select(u => u.count).ToList();
            }
            pendingMakes ??= new Dictionary<int, CampMakePlan>();
            if (pendingMakes.Count > 30) pendingMakes.Clear();
            pendingMakes[job.loadID] = plan;
            return job;
        }

        /// <summary>A meal of any kind: food for people, not a drug or a drink.</summary>
        internal static bool IsMealDef(ThingDef d) =>
            d?.ingestible != null && d.IsNutritionGivingIngestible && !d.IsDrug && !d.IsCorpse && d.ingestible.HumanEdible && d.ingestible.preferability >= FoodPreferability.MealAwful;

        /// <summary>Meals cooked at their camp, lying for them to take (not their trader's wares).</summary>
        private IEnumerable<Thing> MealsAtCamp() => Goods().Where(t => IsMealDef(t.def) && !IsProp(t) && !IsWare(t));

        /// <summary>Someone of theirs has it in hand or is bringing it to a bench.</summary>
        private bool InUse(Thing t) => Here.Any(o => o.CurJob != null && (o.CurJob.targetA.Thing == t || o.CurJob.targetB.Thing == t
                                                                             || (o.CurJob.targetQueueB != null && o.CurJob.targetQueueB.Any(q => q.Thing == t))))
                                       || Here.Any(o => (o.jobs?.curDriver as JobDriver_CampMake)?.Holds(t) == true);

        /// <summary>Where one works at a bench: its place to stand where it has one, else a free cell beside it; by the fire, a seat at it.</summary>
        private IntVec3 StandAt(Thing bench, Pawn p)
        {
            if (bench == null) return CampWork.SitCell(this, p);
            if (bench == Fire) return CampWork.SitCell(this, p);
            if (bench.def.hasInteractionCell)
            {
                var c = bench.InteractionCell;
                if (c.InBounds(map) && c.Standable(map) && (c.GetFirstPawn(map) == null || c.GetFirstPawn(map) == p)) return c;
            }
            foreach (var c in GenAdj.CellsAdjacent8Way(bench))
                if (c.InBounds(map) && c.Standable(map) && c.GetEdifice(map) == null && (c.GetFirstPawn(map) == null || c.GetFirstPawn(map) == p)
                    && !Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Cell == c)) return c;
            return IntVec3.Invalid;
        }

        // ---------------- At their benches ----------------

        /// <summary>Things they made lying at their camp unsold (worn, wielded or set down), against the stock they keep (CampWorkdayMath.MadeCap).</summary>
        private int MadeLying() =>
            Goods().Count(t => !IsProp(t) && !IsWare(t) && !(t is UnfinishedThing) && (t.def.IsApparel || t.def.IsWeapon || t is MinifiedThing || t.TryGetComp<CompArt>() != null || t.TryGetComp<CompQuality>() != null));

        /// <summary>An unfinished piece of theirs lying at this bench, to take up again.</summary>
        private UnfinishedThing UnfinishedAt(Thing bench) =>
            bench == null ? null : Goods().OfType<UnfinishedThing>().FirstOrDefault(u => u.Recipe != null && bench.def.AllRecipes.Contains(u.Recipe) && u.Position.InHorDistOf(bench.Position, 3.5f) && !InUse(u));

        private bool MakeDue()
        {
            var spots = CraftSpots();
            if (spots.Count == 0 || MadeLying() >= CampWorkdayMath.MadeCap(Hands) || !Here.Any(p => SkillFor(p, CampLabour.Craft) >= 0)) return false;
            return spots.Any(s => UnfinishedAt(s) != null || MakePlan(s, null) != null);
        }

        /// <summary>
        /// A piece of making for this camper at a bench of theirs nobody else is at: an unfinished piece there taken up again
        /// first, else something of their age the bench makes that they have the materials for, worth a modest price.
        /// </summary>
        private Job MakeJob(Pawn p)
        {
            if (SkillFor(p, CampLabour.Craft) < 0 || MadeLying() >= CampWorkdayMath.MadeCap(Hands)) return null;
            foreach (var spot in CraftSpots())
            {
                if (Here.Any(o => o != p && (o.jobs?.curDriver as JobDriver_CampMake) is JobDriver_CampMake d && !d.cooking && o.CurJob.targetC.Thing == spot)) continue;
                var stand = StandAt(spot, p);
                if (!stand.IsValid || !p.CanReach(stand, PathEndMode.OnCell, Danger.Some)) continue;
                var going = UnfinishedAt(spot);
                if (going != null && p.CanReserve(going))
                {
                    if (going.Recipe.PawnSatisfiesSkillRequirements(p)) return StartMaking(new CampMakePlan { recipe = going.Recipe, bench = spot, stand = stand, going = going });
                    continue;
                }
                var plan = MakePlan(spot, p);
                if (plan == null) continue;
                plan.stand = stand;
                return StartMaking(plan);
            }
            return null;
        }

        /// <summary>
        /// Something to make at one of their benches from what's in their store: a recipe the bench knows, of their people's
        /// age, that <paramref name="p"/> has the skill for, not food, medicine or a drug, worth a modest price (more at a
        /// workshop of their trade, for sale: CampWorkdayMath.ValueCap), its work done in a stint or left unfinished at the
        /// bench between stints; stone blocks dressed from a chunk of the rock they mined. Null when they have nothing to make it of.
        /// </summary>
        private CampMakePlan MakePlan(Building spot, Pawn p)
        {
            if (spot == null) return null;
            var goods = Goods().Where(t => !IsProp(t) && !IsWare(t) && !(t is Corpse) && !(t is UnfinishedThing) && !IsMealDef(t.def) && !InUse(t)).ToList();
            if (goods.Count == 0) return null;
            int tech = (int)Peoples.TechOf(faction, TechLevel.Neolithic);
            float cap = CampWorkdayMath.ValueCap(IsWorkshop(spot));
            foreach (var r in spot.def.AllRecipes.InRandomOrder())
            {
                if (r == null || r.ingredients.NullOrEmpty() || r.IsSurgery) continue;
                if (p != null && !r.PawnSatisfiesSkillRequirements(p)) continue;
                if (r.researchPrerequisite != null && !CampBuildMath.Within((int)r.researchPrerequisite.techLevel, tech)) continue;
                if (r.researchPrerequisites != null && r.researchPrerequisites.Any(x => x != null && !CampBuildMath.Within((int)x.techLevel, tech))) continue;
                // What it makes: its one product, or (stone blocks from a chunk) what the one ingredient is dressed into.
                bool dressed = r.products.NullOrEmpty() && r.specialProducts != null && r.specialProducts.Contains(SpecialProductType.Butchery) && r.ingredients.Count == 1;
                if (!dressed && (r.products == null || r.products.Count != 1)) continue;
                var product = dressed ? null : r.products[0].thingDef;
                if (!dressed && (product == null || product.category != ThingCategory.Item || product.IsIngestible || product.IsMedicine || product.IsDrug
                                 || !CampWorkdayMath.OfTheirAge((int)product.techLevel, tech))) continue;
                float work;
                try
                {
                    work = r.WorkAmountTotal(null);
                }
                catch
                {
                    continue;
                }
                if (!(r.UsesUnfinishedThing && CanMakeUnfinished) && !CampWorkdayMath.OneStint(work, 1f)) continue;
                var plan = new CampMakePlan { recipe = r, bench = spot };
                if (!Ingredients(r, goods, plan, product)) continue;
                if (!dressed && product.MadeFromStuff && plan.stuff == null) continue;
                var made = dressed ? plan.use[0].thing.def.butcherProducts : r.products;
                if (made.NullOrEmpty() || made.Any(m => m?.thingDef == null || m.thingDef.category != ThingCategory.Item)) continue;
                float value = dressed ? made.Sum(m => m.thingDef.BaseMarketValue * m.count) : product.GetStatValueAbstract(StatDefOf.MarketValue, plan.stuff) * Mathf.Max(1, r.products[0].count);
                if (value > cap) continue;
                return plan;
            }
            return null;
        }

        /// <summary>
        /// One stack of their goods for each of a recipe's ingredients, as the game counts it (by nutrition for food, by value
        /// for wood, leather and cloth), within the recipe's own filters; the material the piece is made of noted.
        /// </summary>
        private static bool Ingredients(RecipeDef r, List<Thing> goods, CampMakePlan plan, ThingDef product)
        {
            foreach (var ing in r.ingredients)
            {
                Thing have = null;
                int count = 0;
                foreach (var t in goods.Where(t => ing.filter.Allows(t) && (r.fixedIngredientFilter == null || r.fixedIngredientFilter.Allows(t))
                                                   && (r.defaultIngredientFilter == null || r.defaultIngredientFilter.Allows(t)) && !plan.use.Any(u => u.thing == t))
                             .OrderByDescending(t => t.stackCount))
                {
                    int n = ing.CountRequiredOfFor(t.def, r);
                    if (n <= 0 || n > t.stackCount) continue;
                    have = t;
                    count = n;
                    break;
                }
                if (have == null) return false;
                plan.use.Add((have, count));
                if (product != null && plan.stuff == null && product.MadeFromStuff && have.def.IsStuff && GenStuff.AllowedStuffsFor(product).Contains(have.def)) plan.stuff = have.def;
            }
            return true;
        }

        /// <summary>
        /// What was made: theirs, set down at the bench for their store, or to their trader's stock when it was made at a
        /// workshop of their trade with the trader at hand; the meals cooked set down at the fire for them to take.
        /// </summary>
        internal void Made(Pawn p, JobDriver_CampMake d, List<Thing> products, Thing bench)
        {
            if (map == null || products == null) return;
            var at = bench != null && bench.Spawned ? bench.Position : p.Position;
            if (d.cooking)
            {
                provisions = Mathf.Max(0, provisions - d.fromStores);
                foreach (var meal in products)
                {
                    int n = meal.stackCount;
                    if (GenPlace.TryPlaceThing(meal, at, map, ThingPlaceMode.Near, out var put) && put != null)
                    {
                        Own(put);
                        mealsLying += n;
                    }
                }
                SayLine(p, "cook", 0.15f);
                return;
            }
            bool forTrade = IsWorkshop(bench as Building) && trader != null && trader.inventory != null && Here.Contains(trader) && trader.Position.InHorDistOf(p.Position, 25f);
            foreach (var made in products)
            {
                if (forTrade && trader.inventory.innerContainer.TryAdd(made)) continue;
                if (GenPlace.TryPlaceThing(made, at, map, ThingPlaceMode.Near, out var put) && put != null) Own(put);
            }
            dayCrafts++;
            thingsMade++;
            SayLine(p, "craft", 0.5f);
        }

        /// <summary>Their unfinished pieces taken apart as they pack up: the materials back among their goods, to go in their packs.</summary>
        internal void PutAwayUnfinished()
        {
            if (map == null) return;
            foreach (var u in Goods().OfType<UnfinishedThing>().ToList())
            {
                var pos = u.Position;
                var back = (u.ingredients ?? new List<Thing>()).ToList();
                u.ingredients?.Clear();
                u.Destroy();
                foreach (var t in back)
                    if (!t.Destroyed && GenPlace.TryPlaceThing(t, pos, map, ThingPlaceMode.Near, out var put) && put != null) Own(put);
            }
        }

        // ---------------- Supper ----------------

        /// <summary>
        /// A meal's cooking at their hearth or their fire: the game's own recipe there (a bulk one when many are wanted), from
        /// their raw food (their kills' meat, what they gathered, the milk, the garden's harvest), else from their provisions;
        /// none once there are two meals for each of them. One cook at a time.
        /// </summary>
        internal Job CookJob(Pawn p)
        {
            if (p == null || p.WorkTagIsDisabled(WorkTags.Cooking)) return null;
            int people = Here.Count(x => !x.DevelopmentalStage.Baby());
            int want = CampWorkdayMath.MealsWanted(people, Here.Sum(MealsOf), MealsAtCamp().Sum(t => t.stackCount));
            if (want <= 0)
            {
                lastCookDay = GenDate.DaysPassed;
                return null;
            }
            if (Here.Any(o => o != p && (o.jobs?.curDriver as JobDriver_CampMake)?.cooking == true)) return null;
            Thing at = Standing("hearth") ?? (Thing)Fire;
            if (at == null) return null;
            var stand = StandAt(at, p);
            if (!stand.IsValid || !p.CanReach(stand, PathEndMode.OnCell, Danger.Some)) return null;
            var plan = CookPlan(at, stand, want);
            if (plan == null)
            {
                // Nothing to cook with: supper is what they carry.
                lastCookDay = GenDate.DaysPassed;
                return null;
            }
            return StartMaking(plan);
        }

        private CampMakePlan CookPlan(Thing at, IntVec3 stand, int want)
        {
            int tech = (int)Peoples.TechOf(faction, TechLevel.Neolithic);
            var simple = DefDatabase<RecipeDef>.GetNamedSilentFail("CookMealSimple");
            var recipes = (at.def.AllRecipes ?? new List<RecipeDef>()).Where(r => r?.ProducedThingDef != null && IsMealDef(r.ProducedThingDef) && !r.products.NullOrEmpty()
                                                                                && (r.researchPrerequisite == null || CampBuildMath.Within((int)r.researchPrerequisite.techLevel, tech))).ToList();
            // A fire the game doesn't cook at (a mod's fire pit): the simple meal, cooked over it all the same.
            if (recipes.Count == 0 && simple != null) recipes.Add(simple);
            var goods = Goods().Where(t => IsRawFood(t) && !IsProp(t) && !IsWare(t) && !InUse(t)).ToList();
            foreach (var r in recipes.OrderBy(r => want >= 4 ? -r.products[0].count : r.products[0].count).ThenBy(r => r.workAmount))
            {
                var plan = new CampMakePlan { recipe = r, bench = at, stand = stand, cooking = true };
                if (goods.Count > 0 && Ingredients(r, goods, plan, null)) return plan;
            }
            var plain = recipes.Contains(simple) ? simple : recipes.OrderBy(r => r.products[0].count).FirstOrDefault();
            if (provisions > 0 && plain != null)
                return new CampMakePlan { recipe = plain, bench = at, stand = stand, cooking = true, fromStores = Mathf.Min(provisions, Mathf.Max(1, plain.products[0].count)) };
            return null;
        }

        /// <summary>A meal cooked at their camp taken for a hungry camper, the nearest first.</summary>
        internal Job TakeMealJob(Pawn p)
        {
            var meal = MealsAtCamp().Where(t => p.CanReach(t, PathEndMode.Touch, Danger.Some)
                                                && Here.Count(o => o != p && o.CurJobDef == CampWorkdayDefOf.Rimfolk_CampTakeMeal && o.CurJob.targetA.Thing == t) < t.stackCount)
                .OrderBy(t => t.Position.DistanceToSquared(p.Position)).FirstOrDefault();
            if (meal == null)
            {
                mealsLying = 0;
                return null;
            }
            return JobMaker.MakeJob(CampWorkdayDefOf.Rimfolk_CampTakeMeal, meal);
        }

        /// <summary>One meal from the stack into their pack, to eat at their table.</summary>
        internal void TookMeal(Pawn p, Thing meal)
        {
            if (p?.inventory == null || meal == null || meal.Destroyed || !meal.Spawned) return;
            var one = meal.SplitOff(1);
            if (!p.inventory.innerContainer.Contains(one)) p.inventory.TryAddItemNotForSale(one);
            mealsLying = Mathf.Max(0, mealsLying - 1);
        }
    }

    /// <summary>
    /// A camper's making at a bench of theirs, or cooking at their fire (Camp.MakeJob, Camp.CookJob): the game's recipe, its
    /// ingredients carried from their goods to the bench, the game's work for the piece at the maker's speed and the bench's,
    /// its effect and sound, the skill learned as the game teaches it; a long piece left unfinished at the bench after a stint
    /// and taken up again; done, the game's own making of the products (quality, art, a meal's ingredients), theirs.
    /// </summary>
    public class JobDriver_CampMake : JobDriver
    {
        public RecipeDef recipe;
        public ThingDef stuff;
        public bool cooking;
        public int fromStores;
        public float workLeft = -1f, workTotal = 1f;
        public UnfinishedThing going;
        private List<Thing> placed = new List<Thing>();
        private int stintEnds = -1;

        private Camp Camp => CampTracker.CampOf(pawn);

        private Thing Bench => job.targetC.Thing;

        /// <summary>This maker has it in hand or set down for their piece.</summary>
        public bool Holds(Thing t) => t != null && (t == going || placed.Contains(t));

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref recipe, "recipe");
            Scribe_Defs.Look(ref stuff, "stuff");
            Scribe_Values.Look(ref cooking, "cooking");
            Scribe_Values.Look(ref fromStores, "fromStores");
            Scribe_Values.Look(ref workLeft, "workLeft", -1f);
            Scribe_Values.Look(ref workTotal, "workTotal", 1f);
            Scribe_Values.Look(ref stintEnds, "stintEnds", -1);
            Scribe_References.Look(ref going, "going");
            Scribe_Collections.Look(ref placed, "placed", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                placed ??= new List<Thing>();
                placed.RemoveAll(t => t == null);
            }
        }

        public override string GetReport()
        {
            var made = recipe?.ProducedThingDef;
            if (made == null) return base.GetReport();
            return (cooking ? "CC_CampMake_Cooking" : "CC_CampMake_Making").Translate(made.label);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (recipe == null)
            {
                var plan = Camp?.TakePlan(job);
                if (plan == null) return false;
                recipe = plan.recipe;
                stuff = plan.stuff;
                cooking = plan.cooking;
                fromStores = plan.fromStores;
                going = plan.going;
            }
            if (going != null && !pawn.Reserve(going, job, 1, -1, null, errorOnFailed)) return false;
            var queue = job.GetTargetQueue(TargetIndex.B);
            foreach (var t in queue)
                if (t.HasThing && !pawn.Reserve(t, job, 1, -1, null, errorOnFailed)) return false;
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => recipe == null || Camp == null || Camp.packingFor != null && !cooking);
            if (job.targetC.HasThing) this.FailOnDespawnedOrNull(TargetIndex.C);
            var goWork = Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            // Each ingredient carried from their goods to the bench.
            yield return Toils_Jump.JumpIf(goWork, () => job.GetTargetQueue(TargetIndex.B).NullOrEmpty());
            var extract = Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B);
            yield return extract;
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B, false, true);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            yield return Toils_General.Do(SetDown);
            yield return Toils_Jump.JumpIfHaveTargetInQueue(TargetIndex.B, extract);
            yield return goWork;
            var ind = job.targetC.IsValid ? TargetIndex.C : TargetIndex.A;
            var work = ToilMaker.MakeToil("CampMake");
            work.initAction = () =>
            {
                if (workLeft < 0f) Begin();
                stintEnds = Find.TickManager.TicksGame + Mathf.RoundToInt(CampWorkdayMath.MakeStint * GenDate.TicksPerHour);
            };
            work.tickIntervalAction = delta =>
            {
                if (job.targetC.IsValid) pawn.rotationTracker.FaceTarget(job.targetC);
                workLeft -= Speed() * delta;
                if (going != null) going.workLeft = Mathf.Max(0f, workLeft);
                if (recipe.workSkill != null) pawn.skills?.Learn(recipe.workSkill, 0.1f * recipe.workSkillLearnFactor * delta);
                if (workLeft <= 0f) ReadyForNextToil();
                else if (Find.TickManager.TicksGame >= stintEnds) EndJobWith(JobCondition.Succeeded);
            };
            work.defaultCompleteMode = ToilCompleteMode.Never;
            work.handlingFacing = true;
            work.activeSkill = () => recipe?.workSkill;
            work.WithEffect(() => recipe?.effectWorking, ind);
            work.PlaySustainerOrSound(() => recipe?.soundWorking);
            work.WithProgressBar(ind, () => workTotal <= 0f ? 0f : 1f - Mathf.Clamp01(workLeft / workTotal));
            yield return work;
            yield return Toils_General.Do(Finish);
        }

        private float Speed()
        {
            float s = recipe.workSpeedStat == null ? 1f : pawn.GetStatValue(recipe.workSpeedStat);
            if (recipe.workTableSpeedStat != null && Bench is Building_WorkTable table) s *= table.GetStatValue(recipe.workTableSpeedStat);
            return Mathf.Max(0.1f, s);
        }

        /// <summary>What they carried set down by the bench, theirs and kept for the piece.</summary>
        private void SetDown()
        {
            if (pawn.carryTracker?.CarriedThing == null) return;
            if (!pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out var put) || put == null) return;
            Camp?.Own(put);
            if (!placed.Contains(put)) placed.Add(put);
            pawn.Reserve(put, job, 1, -1, null, false);
        }

        private Thing Dominant(List<Thing> ings) =>
            (stuff != null ? ings.FirstOrDefault(t => t.def == stuff) : null) ?? ings.OrderByDescending(t => t.stackCount).FirstOrDefault();

        /// <summary>The work begun: the game's work for the piece counted; for a piece the game makes unfinished, the ingredients go into it, at the bench.</summary>
        private void Begin()
        {
            if (going != null)
            {
                workTotal = Mathf.Max(1f, recipe.WorkAmountTotal(going));
                workLeft = going.workLeft > 0f ? going.workLeft : workTotal;
                return;
            }
            var ings = placed.Where(t => t != null && t.Spawned && !t.Destroyed).ToList();
            var dominant = Dominant(ings);
            if (recipe.UsesUnfinishedThing && Camp.CanMakeUnfinished && ings.Count > 0)
            {
                var ufDef = recipe.unfinishedThingDef;
                ThingDef ufStuff = null;
                if (ufDef.MadeFromStuff) ufStuff = dominant != null && dominant.def.IsStuff && GenStuff.AllowedStuffsFor(ufDef).Contains(dominant.def) ? dominant.def : GenStuff.DefaultStuffFor(ufDef);
                var uft = (UnfinishedThing)ThingMaker.MakeThing(ufDef, ufStuff);
                uft.Creator = pawn;
                Camp.SetRecipe(uft, recipe);
                uft.ingredients = new List<Thing>();
                foreach (var t in ings)
                {
                    if (t.Spawned) t.DeSpawn();
                    uft.ingredients.Add(t);
                }
                workTotal = workLeft = Mathf.Max(1f, recipe.WorkAmountTotal(uft));
                uft.workLeft = workLeft;
                if (dominant != null) uft.SetColor(dominant.DrawColor, false);
                if (GenPlace.TryPlaceThing(uft, Bench?.Position ?? pawn.Position, Map, ThingPlaceMode.Near, out var put) && put is UnfinishedThing u)
                {
                    going = u;
                    Camp?.Own(u);
                    pawn.Reserve(u, job, 1, -1, null, false);
                    placed.Clear();
                    return;
                }
                // No room for it at the bench: the materials back where they lay, and the piece left for another time.
                foreach (var t in uft.ingredients)
                    if (!t.Destroyed && GenPlace.TryPlaceThing(t, pawn.Position, Map, ThingPlaceMode.Near, out var back) && back != null) Camp?.Own(back);
                uft.ingredients.Clear();
                if (!uft.Destroyed) uft.Destroy();
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            workTotal = workLeft = Mathf.Max(1f, recipe.WorkAmountTotal(null));
        }

        /// <summary>The piece done: the game's own making of the products from what went into it, the ingredients used up, the products theirs.</summary>
        private void Finish()
        {
            var bench = Bench;
            var ings = going != null ? (going.ingredients ?? new List<Thing>()).ToList() : placed.Where(t => t != null && !t.Destroyed).ToList();
            var dominant = Dominant(ings);
            List<Thing> products;
            try
            {
                products = GenRecipe.MakeRecipeProducts(recipe, pawn, ings, dominant, bench as IBillGiver).ToList();
            }
            catch (Exception e)
            {
                CouncilLog.WarnOnce("camp making (" + recipe.defName + ") made the plain way: " + e.Message);
                products = new List<Thing>();
                if (!recipe.products.NullOrEmpty())
                {
                    var def = recipe.products[0].thingDef;
                    var made = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff ?? GenStuff.DefaultStuffFor(def) : null);
                    made.stackCount = Mathf.Max(1, Mathf.Min(recipe.products[0].count, def.stackLimit));
                    products.Add(made);
                }
            }
            foreach (var t in ings)
                if (!t.Destroyed) t.Destroy();
            if (going != null && !going.Destroyed)
            {
                going.ingredients?.Clear();
                going.Destroy();
            }
            going = null;
            placed.Clear();
            Camp?.Made(pawn, this, products, bench);
        }
    }
}
