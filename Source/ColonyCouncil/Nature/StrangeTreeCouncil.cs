using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// A council question's words for the tree not of this land (Rimfolk_StrangeTree_Council): {THING} the tree, {PLACE} where it
    /// stands ("to the north"), {LAND} the land trees like it grow wild in ("the tropical rainforest", or "no land anyone here
    /// knows"), {LANDS} which way that land differs ("warmer lands").
    /// </summary>
    public class DilemmaContextStrangeTree : DilemmaContext
    {
        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            var b = map != null ? NewcomerBook.Of(map) : null;
            var tree = map != null ? StrangeTree.Of(map) : null;
            var from = b?.treeFrom != null ? DefDatabase<BiomeDef>.GetNamedSilentFail(b.treeFrom) : null;
            args.Add((tree != null ? StorytellerEvents.Direction(map, tree.Position) : "").Named("PLACE"));
            args.Add((from?.label ?? "CC_STree_NoLand".Translate().Resolve()).Named("LAND"));
            args.Add(NewcomerArrivals.Lands(map != null ? NewcomerLands.WayOf(map, from) : NewcomerDir.None).Named("LANDS"));
        }
    }

    /// <summary>
    /// A tree from far away has been found on the land (Nature/StrangeTree.cs): what the colony does with it. A is the colony's best
    /// grower, B another of the colony. Tags: "warm", "cold", "wet", "dry" by the land it grows wild in (none for a land like this
    /// one), "nowhere" for a tree no land grows wild, "fruit" for one that bears food.
    /// </summary>
    public class DilemmaWorker_StrangeTree : DilemmaWorker
    {
        public override bool CanHappenNow(Map map) => base.CanHappenNow(map) && StrangeTree.Askable(map) != null;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var tree = StrangeTree.Askable(map);
            var pawns = map.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger()).ToList();
            if (tree == null || pawns.Count < def.minColonists) return false;
            var a = pawns.Where(p => def.roleA.Allows(p, null) && !p.WorkTypeIsDisabled(WorkTypeDefOf.Growing))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Plants)?.Level ?? 0).FirstOrDefault();
            if (a == null) return false;
            var b = pawns.Where(p => p != a && (def.roleB?.Allows(p, a) ?? true)).RandomElementWithFallback();
            if (b == null) return false;
            ctx = new DilemmaContextStrangeTree { def = def, map = map, a = a, b = b, thing = tree.def, count = 1 };
            NewcomerBook.Of(map).treeAsked = true;
            return true;
        }

        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            var map = ctx?.map;
            var book = map != null ? NewcomerBook.Of(map) : null;
            if (book == null) return;
            var from = book.treeFrom != null ? DefDatabase<BiomeDef>.GetNamedSilentFail(book.treeFrom) : null;
            if (from == null) tags.Add("nowhere");
            else
            {
                var way = NewcomerLands.WayOf(map, from);
                if (way != NewcomerDir.None) tags.Add(NewcomerArrivals.Tag(way));
            }
            if (ctx.thing?.plant?.harvestedThingDef?.ingestible != null) tags.Add("fruit");
        }
    }

    /// <summary>Tend it: the best grower walks out, clears the ground round it and waters it (JobDriver_StrangeTreeTend). Can't be chosen once the tree is gone.</summary>
    public class DilemmaEffect_StrangeTreeTend : DilemmaEffect
    {
        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && StrangeTree.Of(ctx.map) == null ? "CC_STree_Gone".Translate().ToString() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var tree = ctx?.map != null ? StrangeTree.Of(ctx.map) : null;
            if (tree == null) return;
            sheet.Play("CC_Impact_STreeTend".Translate((ctx.a?.LabelShort ?? "?").Named("PAWN"), tree.def.label.Named("TREE")).Resolve(), "CC_Impact_STreeTendBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (ctx?.map == null) return;
            try
            {
                StrangeTree.SetWork(ctx.map, StrangeTree.Tend, ctx.a);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: the tree tended", e);
            }
        }
    }

    /// <summary>
    /// Take its seeds: the best grower gathers seed from it and plants three young trees of its kind by the colony's ground
    /// (JobDriver_StrangeTreeSeeds). Can't be chosen once it is gone, while it is too young to bear seed, or with no ground for them.
    /// </summary>
    public class DilemmaEffect_StrangeTreeSeeds : DilemmaEffect
    {
        public override string Unavailable(DilemmaContext ctx)
        {
            var tree = ctx?.map != null ? StrangeTree.Of(ctx.map) : null;
            if (ctx?.map == null) return null;
            if (tree == null) return "CC_STree_Gone".Translate().ToString();
            if (tree.Growth < NewcomerMath.SeedFrom) return "CC_STree_TooYoung".Translate().ToString();
            if (StrangeTree.SeedCells(ctx.map, tree.def).Count == 0) return "CC_STree_NoGround".Translate().ToString();
            return null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var tree = ctx?.map != null ? StrangeTree.Of(ctx.map) : null;
            if (tree == null) return;
            sheet.Play("CC_Impact_STreeSeeds".Translate((ctx.a?.LabelShort ?? "?").Named("PAWN"), NewcomerMath.SeedTrees.Named("COUNT"), Find.ActiveLanguageWorker.Pluralize(tree.def.label).Named("TREES")).Resolve(),
                "CC_Impact_STreeSeedsBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (ctx?.map == null) return;
            try
            {
                StrangeTree.SetWork(ctx.map, StrangeTree.Seeds, ctx.a);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: the tree's seeds", e);
            }
        }
    }

    /// <summary>Fell it: marked to be chopped for its wood (the game's mark; a work party in the same answer does the work). Can't be chosen once it is gone.</summary>
    public class DilemmaEffect_StrangeTreeFell : DilemmaEffect
    {
        public override bool ChanceEach => false;

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && StrangeTree.Of(ctx.map) == null ? "CC_STree_Gone".Translate().ToString() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var tree = ctx?.map != null ? StrangeTree.Of(ctx.map) : null;
            if (tree == null) return;
            sheet.Play("CC_Impact_STreeFell".Translate(tree.def.label.Named("TREE")).Resolve(), "CC_Impact_STreeFellBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            if (map == null) return;
            try
            {
                var tree = StrangeTree.Of(map);
                if (tree == null || !StrangeTree.SetFell(map)) return;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_STree_FellMarked".Translate(tree.def.label.Named("TREE")).Resolve(), new LookTargets(tree), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("newcomers: the tree felled", e);
            }
        }
    }

    /// <summary>The council's tending of the tree: walk to it, clear the ground round it and water it (a while, with a bar), then it is done (StrangeTree.Tended).</summary>
    public class JobDriver_StrangeTreeTend : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var work = ToilMaker.MakeToil("StrangeTreeTend");
            work.tickIntervalAction = delta =>
            {
                var at = job.targetA.Thing?.Position ?? pawn.Position;
                pawn.rotationTracker.FaceCell(at);
                // Water poured at its foot (Quiet Wonders', where it is on); the game's dust of the ground cleared otherwise.
                if (pawn.IsHashIntervalTick(300, delta) && !QWLand.Watering(pawn.Map, at)) FleckMaker.ThrowDustPuff(at.ToVector3Shifted(), pawn.Map, 0.6f);
            };
            work.defaultCompleteMode = ToilCompleteMode.Delay;
            work.defaultDuration = NewcomerMath.TendTicks;
            work.WithProgressBarToilDelay(TargetIndex.A);
            work.handlingFacing = true;
            yield return work;
            var done = ToilMaker.MakeToil("StrangeTreeTendDone");
            done.initAction = () => StrangeTree.Tended(pawn, job.targetA.Thing as Plant);
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
        }
    }

    /// <summary>
    /// The council's taking of the tree's seeds: walk to it and gather seed (a while, with a bar), then to each cell chosen by the
    /// colony's ground and plant a young tree of its kind there (a short while each); then it is done (StrangeTree.Seeded).
    /// </summary>
    public class JobDriver_StrangeTreeSeeds : JobDriver
    {
        private int planted;
        private IntVec3 lastCell = IntVec3.Invalid;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref planted, "planted");
            Scribe_Values.Look(ref lastCell, "lastCell", IntVec3.Invalid);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            var def = job.targetA.Thing?.def;
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var gather = ToilMaker.MakeToil("StrangeTreeGather");
            gather.tickIntervalAction = delta => pawn.rotationTracker.FaceCell(job.targetA.Thing?.Position ?? pawn.Position);
            gather.defaultCompleteMode = ToilCompleteMode.Delay;
            gather.defaultDuration = NewcomerMath.GatherTicks;
            gather.WithProgressBarToilDelay(TargetIndex.A);
            gather.handlingFacing = true;
            yield return gather;
            var next = Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B);
            yield return next;
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.Touch);
            var plant = ToilMaker.MakeToil("StrangeTreePlant");
            plant.tickIntervalAction = delta => pawn.rotationTracker.FaceCell(job.targetB.Cell);
            plant.defaultCompleteMode = ToilCompleteMode.Delay;
            plant.defaultDuration = NewcomerMath.PlantTicks;
            plant.WithProgressBarToilDelay(TargetIndex.B);
            plant.handlingFacing = true;
            yield return plant;
            var set = ToilMaker.MakeToil("StrangeTreeSet");
            set.initAction = () =>
            {
                if (!job.targetB.IsValid || StrangeTree.Planted(pawn, def, job.targetB.Cell) == null) return;
                planted++;
                lastCell = job.targetB.Cell;
            };
            set.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return set;
            yield return Toils_Jump.JumpIfHaveTargetInQueue(TargetIndex.B, next);
            var done = ToilMaker.MakeToil("StrangeTreeSeedsDone");
            done.initAction = () => StrangeTree.Seeded(pawn, job.targetA.Thing as Plant, planted, lastCell.IsValid ? lastCell : pawn.Position);
            done.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return done;
        }
    }
}
