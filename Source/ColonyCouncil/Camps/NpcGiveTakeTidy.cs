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
    /// Less clutter and a fair mark (NPC mind 4, C points 9 and 10): what of theirs has gone bad is carried to their fire and
    /// burned there (the orderly burn rotting food, rotting kills and old bones; the careless only a kill rotting by the
    /// fire); on their last day what their packs can't hold is given to the colony (food always, anything from a camp warm
    /// to it), offered to it for silver, or left lying, and they say which; and a people who care for trees (their faith,
    /// one who cares for the land, a people who leave no trace, now and then a tribe) plant saplings where they cut before
    /// they go.
    /// </summary>
    public partial class Camp
    {
        // ---------------- What has gone bad, to their fire ----------------

        private static int RotStageOf(Thing t)
        {
            var rot = t is ThingWithComps c ? c.GetComp<CompRottable>() : null;
            return rot == null ? 0 : (int)rot.Stage;
        }

        /// <summary>Something of theirs that goes on their fire: food or a beast's body gone bad, never one of their own dead, never their wares.</summary>
        private bool Burnable(Thing t)
        {
            if (t == null || !t.Spawned || IsWare(t) || IsProp(t)) return false;
            bool corpse = t is Corpse;
            if (corpse && ((Corpse)t).InnerPawn?.RaceProps?.Animal != true) return false;
            if (!corpse && !t.def.IsNutritionGivingIngestible) return false;
            return NpcGiveTakeMath.Burns(RotStageOf(t), corpse, Tidy);
        }

        /// <summary>Something gone bad carried beside their fire, then put on it: one of them at it at a time, a few things a day.</summary>
        private Job BurnJob(Pawn p)
        {
            if (burnsToday >= NpcGiveTakeMath.BurnsADay || p.WorkTagIsDisabled(WorkTags.Hauling)) return null;
            var fire = Fire;
            if (fire == null || !Burning(fire)) return null;
            if (Here.Any(o => o != p && ServingOf(o) == CampNeed.Burn)) return null;
            var at = FireCell;
            foreach (var t in Goods().Where(Burnable).OrderBy(x => x.Position.DistanceToSquared(at)))
            {
                if (!p.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)) continue;
                if (t.Position.InHorDistOf(at, 2.9f))
                {
                    NpcGiveTake.Say(p, "burn", NpcGiveTakeMath.SaysChance);
                    return JobMaker.MakeJob(NpcGiveTakeDefOf.Rimfolk_CampBurn, t, at);
                }
                if (!CellFinder.TryFindRandomCellNear(at, map, 2, c => c != at && c.Standable(map) && c.GetFirstItem(map) == null && c.GetEdifice(map) == null
                                                                    && p.CanReserve(c) && p.CanReach(c, PathEndMode.OnCell, Danger.Some), out var cell))
                    return null;
                var job = JobMaker.MakeJob(JobDefOf.HaulToCell, t, cell);
                job.count = t.stackCount;
                job.haulMode = HaulMode.ToCellNonStorage;
                job.haulOpportunisticDuplicates = false;
                return job;
            }
            return null;
        }

        /// <summary>It goes on the fire: gone, with smoke and embers going up from the fire (Quiet Wonders', the game's smoke without it).</summary>
        private void BurnDone(Pawn p, Thing t)
        {
            if (t == null || t.Destroyed || !t.Spawned || p == null || !p.Position.InHorDistOf(t.Position, 3f)) return;
            string label = t.LabelShort;
            Disown(t);
            t.Destroy(DestroyMode.Vanish);
            burnsToday++;
            var fire = Fire;
            var at = fire != null && fire.Spawned ? fire.DrawPos : FireCell.ToVector3Shifted();
            if (!QWSweep.Burn(map, at, 1f, 3)) FleckMaker.ThrowSmoke(at, map, 1.2f);
            if (Told(GtTold.Burn)) return;
            SetTold(GtTold.Burn);
            Note(Text("CC_GiveTake_Burned", p, null, 0, label), MessageTypeDefOf.NeutralEvent, Importance.Flavor, p);
        }

        // ---------------- What they can't carry (C, point 10) ----------------

        /// <summary>
        /// Their last day in their own time: what their packs (and their pack animals') can't hold when they go, by the order
        /// they pack in (food and medicine first, then the most worth for its weight): food given to the colony, other things
        /// offered for sale when worth it and the colony has the silver, else given by a camp warm to the colony, else left;
        /// each said in a message.
        /// </summary>
        private void Surplus()
        {
            if (surplusDone || untilTick == int.MaxValue || DaysLeft > NpcGiveTakeMath.SurplusFromDaysLeft) return;
            surplusDone = true;
            var bearers = Bearers(false);
            if (bearers.Count == 0) return;
            float room = bearers.Sum(b => Mathf.Max(0f, MassUtility.FreeSpace(b)));
            float ValuePerKilo(Thing t)
            {
                float m = t.GetStatValue(StatDefOf.Mass);
                return m > 0.001f ? t.MarketValue / m : 999f;
            }
            var goods = Goods().Where(t => !Burnable(t)).OrderByDescending(x => CampDayMath.TakeFirst(x.def.IsNutritionGivingIngestible && !(x is Corpse), x.def.IsMedicine, ValuePerKilo(x))).ToList();
            if (goods.Count == 0) return;
            var left = NpcGiveTakeMath.Uncarried(goods.Select(t => Mathf.Max(0f, t.GetStatValue(StatDefOf.Mass))).ToArray(), goods.Select(t => t.stackCount).ToArray(), room);
            var food = new List<Thing>();
            var rest = new List<Thing>();
            for (int i = 0; i < goods.Count; i++)
            {
                if (left[i] <= 0) continue;
                var t = goods[i];
                var part = t;
                if (left[i] < t.stackCount)
                {
                    var cell = t.Position;
                    part = t.SplitOff(left[i]);
                    if (!GenPlace.TryPlaceThing(part, cell, map, ThingPlaceMode.Near, out var put) || put == null) continue;
                    part = put;
                    Own(part);
                }
                if (t.def.IsNutritionGivingIngestible && !(t is Corpse)) food.Add(part);
                else rest.Add(part);
            }
            var say = Up().FirstOrDefault(p => p == leader) ?? Up().FirstOrDefault();
            if (food.Count > 0)
            {
                Give(food);
                Note(Text("CC_GiveTake_GiftFood", say, null, food.Sum(t => t.stackCount), Words(food)), MessageTypeDefOf.PositiveEvent, Importance.Notable, food[0]);
                NpcGiveTake.Say(say, "gift", 0.6f);
            }
            if (rest.Count == 0) return;
            float worth = rest.Sum(t => t.MarketValue * t.stackCount);
            int price = NpcGiveTakeMath.SalePrice(worth);
            bool warm = tension < 15f || (warmth?.Values.Sum() ?? 0) >= 3;
            var fate = NpcGiveTakeMath.FateOf(false, worth, CampAnswers.Silver(map) >= price && ColonyCouncil.Tell.CanAsk, warm);
            switch (fate)
            {
                case SurplusFate.Sell:
                    salePrice = price;
                    saleWords = Words(rest);
                    saleIds = rest.Select(t => t.thingIDNumber).ToList();
                    OfferSale(say);
                    break;
                case SurplusFate.Gift:
                    Give(rest);
                    Note(Text("CC_GiveTake_Gift", say, null, rest.Sum(t => t.stackCount), Words(rest)), MessageTypeDefOf.PositiveEvent, Importance.Notable, rest[0]);
                    NpcGiveTake.Say(say, "gift", 0.6f);
                    break;
                default:
                    Note(Text("CC_GiveTake_Leave", say, null, rest.Sum(t => t.stackCount), Words(rest)), MessageTypeDefOf.NeutralEvent, Importance.Flavor, rest[0]);
                    break;
            }
        }

        /// <summary>The colony's now: no longer theirs, free to take.</summary>
        private void Give(List<Thing> things)
        {
            foreach (var t in things)
            {
                if (t == null || t.Destroyed) continue;
                Disown(t);
                if (t.Spawned) t.SetForbidden(false, false);
            }
            gifts++;
        }

        /// <summary>A few things by name ("12 berries, a bow and 30 cloth").</summary>
        private static string Words(List<Thing> things) =>
            TextUtil.JoinAnd(things.Where(t => t != null).GroupBy(t => t.def).Take(4).Select(g => GenLabel.ThingLabel(g.Key, g.First().Stuff, g.Sum(t => t.stackCount))).ToList());

        /// <summary>The goods offered for sale, still theirs and lying at the camp.</summary>
        internal List<Thing> SaleGoods()
        {
            if (map == null || saleIds.NullOrEmpty()) return new List<Thing>();
            var ids = new HashSet<int>(saleIds);
            return Goods().Where(t => ids.Contains(t.thingIDNumber)).ToList();
        }

        /// <summary>The sale made: the goods the colony's to fetch, the silver carried over (NpcGiveTakeAsks.cs).</summary>
        internal void Sold()
        {
            Give(SaleGoods());
            saleIds.Clear();
        }

        // ---------------- Saplings before they go (C, point 9) ----------------

        private static readonly List<string> TreeMemes = new List<string> { "TreeConnection", "NaturePrimacy" };
        private static readonly string[] TreePrecepts = { "Trees_Desired", "TreeCutting_Disapproved", "TreeCutting_Horrible", "TreeCutting_Prohibited" };

        /// <summary>Their people's faith holds trees dear: a tree-connected or nature-first faith, or one that wants trees or frowns on cutting them.</summary>
        private bool TreeWays()
        {
            if (CampWords.HasMeme(faction, TreeMemes)) return true;
            if (!ModsConfig.IdeologyActive) return false;
            try
            {
                var ideo = faction?.ideos?.PrimaryIdeo;
                if (ideo == null) return false;
                foreach (var name in TreePrecepts)
                {
                    var def = DefDatabase<PreceptDef>.GetNamedSilentFail(name);
                    if (def != null && ideo.HasPrecept(def)) return true;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp tree ways", e);
            }
            return false;
        }

        /// <summary>
        /// Their last day: whether they plant saplings where they cut before they go (NpcGiveTakeMath.PlantChance, by their
        /// ways), and how many (one for two trees felled, as many as there are spots, six at most); said once.
        /// </summary>
        private void DecideSaplings()
        {
            if (saplingsDecided || untilTick == int.MaxValue || DaysLeft > NpcGiveTakeMath.PlantFromDaysLeft) return;
            saplingsDecided = true;
            bool tribal = Peoples.TechOf(faction, TechLevel.Medieval) <= TechLevel.Neolithic;
            float chance = NpcGiveTakeMath.PlantChance(TreeWays(), Here.Any(NpcGiveTake.Ecologist), kind.leaves == CampLeaves.NoTrace, tribal, treesFelled);
            if (!Rand.Chance(chance) || TreeToPlant() == null) return;
            saplingsWanted = NpcGiveTakeMath.Saplings(treesFelled, SaplingSpots(null).Count);
            if (saplingsWanted <= 0) return;
            var say = Up().FirstOrDefault();
            NpcGiveTake.Say(say, "sapling", 1f);
            if (Told(GtTold.Saplings)) return;
            SetTold(GtTold.Saplings);
            Note(Text("CC_GiveTake_Saplings", say), MessageTypeDefOf.NeutralEvent, Importance.Flavor, say);
        }

        [Unsaved] private ThingDef gtTree;

        /// <summary>The tree they plant: the commonest wild tree round their camp that grows here, else one the land grows.</summary>
        private ThingDef TreeToPlant()
        {
            if (gtTree != null) return gtTree;
            var counts = new Dictionary<ThingDef, int>();
            foreach (var t in GenRadial.RadialDistinctThingsAround(center, map, CampSite.WorkRadius, true))
                if (t is Plant tree && tree.def.plant != null && tree.def.plant.IsTree && !tree.sown && tree.def.plant.treeCategory != TreeCategory.Super
                    && tree.def.plant.harvestedThingDef == ThingDefOf.WoodLog && LandPlants.WildHere(map, tree.def))
                    counts[tree.def] = counts.TryGetValue(tree.def, out int n) ? n + 1 : 1;
            gtTree = counts.Count > 0 ? counts.OrderByDescending(kv => kv.Value).First().Key : LandPlants.Pick(map, LandPlants.Tree);
            return gtTree;
        }

        /// <summary>Where a sapling may go: a stump within their reach first, else a spot where they felled a tree lately; free, open to the sky, the tree able to grow there.</summary>
        private List<IntVec3> SaplingSpots(Pawn p)
        {
            var list = new List<IntVec3>();
            var tree = TreeToPlant();
            if (tree == null || map == null) return list;
            bool Free(IntVec3 c) =>
                c.InBounds(map) && !c.Fogged(map) && !c.Roofed(map) && MayWork(c) && !list.Contains(c) && !(c.GetPlant(map) is Plant pl && pl.def.plant.IsTree)
                && Here.All(o => o == p || o.CurJob == null || o.CurJobDef != NpcGiveTakeDefOf.Rimfolk_CampSapling || o.CurJob.targetA.Cell != c)
                && (p == null || p.CanReach(c, PathEndMode.Touch, Danger.Some));
            foreach (var def in StumpDefs)
                foreach (var s in map.listerThings.ThingsOfDef(def))
                    if (s.Position.InHorDistOf(center, CampSite.WorkRadius) && Free(s.Position)) list.Add(s.Position);
            foreach (var c in felled)
                if (c.GetEdifice(map) == null && c.Standable(map) && Free(c) && tree.CanEverPlantAt(c, map, true, true))
                    list.Add(c);
            return list;
        }

        /// <summary>A sapling set where they cut, two of them at it at most, while their stay has hours left.</summary>
        private Job SaplingJob(Pawn p)
        {
            if (saplingsPlanted >= saplingsWanted || p.WorkTypeIsDisabled(WorkTypeDefOf.Growing)) return null;
            if (Here.Count(o => o != p && ServingOf(o) == CampNeed.Sapling) >= 2) return null;
            var spots = SaplingSpots(p);
            if (spots.Count == 0) return null;
            var spot = spots.OrderBy(c => c.DistanceToSquared(p.Position)).First();
            NpcGiveTake.Say(p, "planting", NpcGiveTakeMath.SaysChance);
            return JobMaker.MakeJob(NpcGiveTakeDefOf.Rimfolk_CampSapling, spot);
        }

        /// <summary>The sapling in the ground: the stump or grass cleared, the young tree of the land's own kind set, earth turned.</summary>
        private void SaplingDone(Pawn p, IntVec3 c)
        {
            var tree = TreeToPlant();
            if (tree == null || p == null || !c.InBounds(map) || !p.Position.InHorDistOf(c, 2f)) return;
            foreach (var t in c.GetThingList(map).ToList())
                if (StumpDefs.Contains(t.def) || t is Plant pl && !pl.def.plant.IsTree) t.Destroy(DestroyMode.Vanish);
            if (c.GetPlant(map) != null || !tree.CanEverPlantAt(c, map, true, true)) return;
            try
            {
                var plant = (Plant)ThingMaker.MakeThing(tree);
                plant.Growth = NpcGiveTakeMath.SaplingGrowth;
                GenSpawn.Spawn(plant, c, map);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp sapling", e);
                return;
            }
            saplingsPlanted++;
            if (!QWSweep.Soil(map, c, 0.8f, 2)) FleckMaker.ThrowDustPuff(c, map, 0.8f);
            if (saplingsPlanted == saplingsWanted)
                Note(Text("CC_GiveTake_Planted", p, null, saplingsPlanted, tree.label), MessageTypeDefOf.PositiveEvent, Importance.Notable, p);
        }
    }
}
