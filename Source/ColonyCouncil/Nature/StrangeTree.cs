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
    /// B2, a tree not of this land (docs/design/living-land-newcomers.md). About once in five years where it can (never in the
    /// colony's first year on the land nor within two years of the last; three times as likely for two months after newcomers came
    /// or an extreme of the climate passed), a tree from far away takes root out on the land, 15 to 50 cells from the colony: one of
    /// every tree in the player's game that doesn't grow wild here (NewcomerLands.PickTree: the lands' wild trees, the nearer
    /// lands' most, and the orchards' and landmarks' trees no land grows wild), more than half grown when it is found. It is the
    /// game's or the mods' own tree with its own look: Rimfolk adds no tree of its own.
    ///
    /// It is found when one of the colony comes within sight of it (12 cells; after ten days, 40; after a month, whoever is out):
    /// a letter, the finder's word, the chronicle, and a believer who holds Hollin may take it for her doing (else someone says
    /// what "some say" it means). Then the council is asked (Rimfolk_StrangeTree_Council): tend it (the best grower walks out,
    /// clears the ground round it and waters it; its kind may then spread from it), take its seeds (the best grower gathers seed
    /// from it and plants three young trees of its kind by the colony's ground), or fell it (marked to be chopped, and a work party
    /// fells it). Its kind, tended or planted, is watched like a newcomer's and may take hold. The annals keep each turn.
    /// </summary>
    public static class StrangeTree
    {
        public const string Question = "Rimfolk_StrangeTree_Council";
        public const string Tend = "tend", Seeds = "seeds", Fell = "fell";

        public static JobDef TendJob => DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_StrangeTree_Tend");
        public static JobDef SeedJob => DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_StrangeTree_Seeds");

        private static int Now => Find.TickManager.TicksGame;

        /// <summary>The tree, while it stands on this map.</summary>
        public static Plant Of(Map map)
        {
            var b = NewcomerBook.Of(map);
            return b?.tree != null && b.tree.Spawned && !b.tree.Destroyed && b.tree.Map == map ? b.tree : null;
        }

        // ================= The day =================

        internal static void Day(Map map, NewcomerBook b)
        {
            int today = b.Today;
            // A tree took root after the last one ended and no longer stands (felled, burnt, or gone before a save).
            if (b.treeDef != null && b.treeDay > b.treeLast && Of(map) == null) Ended(map, b, today);
            if (Of(map) != null)
            {
                if (b.treeFound >= 0 && !b.treeAsked) Ask(map, b, today);
                return;
            }
            if (!NewcomerBook.TreesOn) return;
            int sinceFirst = (Now - map.generationTick) / GenDate.TicksPerDay;
            if (!Rand.Chance(NewcomerMath.TreeChance(sinceFirst, today - b.treeLast, today <= b.boostUntil))) return;
            Root(map, b, today);
        }

        /// <summary>A tree from far away takes root on open wild ground away from the colony, unseen; it is found later.</summary>
        internal static Plant Root(Map map, NewcomerBook b, int today)
        {
            var (def, from) = NewcomerLands.PickTree(map, b.Known());
            if (def == null) return null;
            if (!StorytellerEvents.TryOpenSpot(map, NewcomerMath.TreeMinDist, NewcomerMath.TreeMaxDist, out var c, x => NewcomerArrivals.Spot(map, def, x, true))) return null;
            var plant = NewcomerArrivals.Set(map, def, c, Rand.Range(NewcomerMath.TreeFoundGrowthMin, NewcomerMath.TreeFoundGrowthMax));
            if (plant == null) return null;
            b.tree = plant;
            b.treeDef = def.defName;
            b.treeFrom = from?.defName;
            b.treeDay = today;
            b.treeFound = -1;
            b.treeAsked = false;
            b.treeAnswer = null;
            b.work = null;
            b.worker = null;
            return plant;
        }

        /// <summary>The tree is gone (felled as the council chose, burnt, cut by hand): the record says so, once it had been found.</summary>
        private static void Ended(Map map, NewcomerBook b, int today)
        {
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(b.treeDef ?? "");
            if (b.treeFound >= 0 && def != null)
            {
                bool felled = b.treeAnswer == Fell;
                b.Note(felled ? NewcomerNoteKind.TreeFelled : NewcomerNoteKind.TreeLost, b.treeDef, NewcomerDir.None, false);
                if (!felled) Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_STree_Lost".Translate(def.label.Named("TREE")).Resolve(), LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
            }
            b.tree = null;
            b.treeLast = today;
            b.work = null;
            b.worker = null;
        }

        // ================= Found =================

        /// <summary>About once an hour: the tree found when someone comes near enough to see it, and the council's work on it given out.</summary>
        internal static void Hour(Map map, NewcomerBook b)
        {
            var tree = Of(map);
            if (tree == null)
            {
                b.work = null;
                return;
            }
            if (b.treeFound < 0)
            {
                Look(map, b, tree);
                return;
            }
            if (b.work != null) Work(map, b, tree);
        }

        private static void Look(Map map, NewcomerBook b, Plant tree)
        {
            float reach = NewcomerMath.FoundReach(b.Today - b.treeDay);
            var at = tree.Position;
            var finder = map.mapPawns.FreeColonistsSpawned.Where(NewcomerArrivals.Able)
                .Where(p => p.Position.InHorDistOf(at, reach) && (reach > NewcomerMath.FoundNear || GenSight.LineOfSight(p.Position, at, map, true)))
                .OrderBy(p => p.Position.DistanceToSquared(at)).FirstOrDefault();
            if (finder != null) Found(map, b, tree, finder);
        }

        /// <summary>
        /// Found: a letter (the tree, where it stands, where trees like it grow wild and how that land differs, as the colony's
        /// people know trees), the finder's word, the chronicle, a believer's or "some say"; then the council is asked.
        /// </summary>
        internal static void Found(Map map, NewcomerBook b, Plant tree, Pawn finder)
        {
            int today = b.Today;
            b.treeFound = today;
            var def = tree.def;
            var from = b.treeFrom != null ? DefDatabase<BiomeDef>.GetNamedSilentFail(b.treeFrom) : null;
            var way = NewcomerLands.WayOf(map, from);
            var at = tree.Position;
            string place = StorytellerEvents.Direction(map, at), a = Find.ActiveLanguageWorker.WithIndefiniteArticle(def.label);
            string text = from != null
                ? "CC_STree_Found".Translate(finder.Named("PAWN"), def.label.Named("TREE"), a.Named("ATREE"), place.Named("PLACE"), from.label.Named("LAND")).Resolve()
                : "CC_STree_FoundNowhere".Translate(finder.Named("PAWN"), def.label.Named("TREE"), a.Named("ATREE"), place.Named("PLACE")).Resolve();
            if (from != null && way != NewcomerDir.None) text += " " + ("CC_STree_Way_" + way).Translate().Resolve();
            Tell.Letter(NewsKind.Land, Importance.Notable, map, "CC_STree_FoundTitle".Translate(def.label.Named("TREE")).Resolve().CapitalizeFirst(), text, LetterDefOf.NeutralEvent,
                new LookTargets(tree));
            CouncilGameComponent.Instance?.AddChronicle(new ChronicleEntry(ChronicleKind.Note, "CC_STree_Chronicle".Translate(def.label.Named("TREE"), a.Named("ATREE"), place.Named("PLACE")).Resolve().CapitalizeFirst()));
            b.Note(NewcomerNoteKind.TreeRooted, def.defName, way, false);
            NewcomerArrivals.Say(finder, "tree:found", def.label.Named("THING"));
            if (!NewcomerGods.Said(map, "tree", NewcomerGods.Plants, at)) SomeSay(map, finder, def);
            Ask(map, b, today);
        }

        /// <summary>Someone says what "some say" a tree from far away means (one sentence; nothing claimed of any god).</summary>
        private static void SomeSay(Map map, Pawn finder, ThingDef def)
        {
            if (!Rand.Chance(0.6f)) return;
            var p = map.mapPawns.FreeColonistsSpawned.Where(NewcomerArrivals.Able).Where(x => x != finder).RandomElementWithFallback() ?? finder;
            NewcomerArrivals.Say(p, "somesay:tree", def.label.Named("THING"));
        }

        /// <summary>The council asked about the tree, once, within ten days of its finding.</summary>
        private static void Ask(Map map, NewcomerBook b, int today)
        {
            if (b.treeAsked) return;
            if (today - b.treeFound > 10 || !(ColonyCouncilMod.Settings?.enableDilemmas ?? false))
            {
                b.treeAsked = true;
                return;
            }
            var tracker = DilemmaTracker.For(map) ?? CouncilGameComponent.Instance?.dilemmas;
            tracker?.TryFire(true, d => d.defName == Question);
        }

        /// <summary>The tree the council may be asked about now: standing, found, not asked yet.</summary>
        public static Plant Askable(Map map)
        {
            var b = NewcomerBook.Of(map);
            var tree = Of(map);
            return tree != null && b.treeFound >= 0 && !b.treeAsked ? tree : null;
        }

        // ================= The council's answers =================

        /// <summary>The council chose to tend it or take its seeds: the work waits for a free hand on a daylight hour with no danger (three days at most).</summary>
        internal static void SetWork(Map map, string what, Pawn by)
        {
            var b = NewcomerBook.Of(map);
            var tree = Of(map);
            if (b == null || tree == null) return;
            b.treeAnswer = what;
            b.work = what;
            b.workSince = b.Today;
            b.worker = by;
            Work(map, b, tree);
        }

        /// <summary>The council chose to fell it: marked to be chopped (the game's mark; a work party does it).</summary>
        internal static bool SetFell(Map map)
        {
            var b = NewcomerBook.Of(map);
            var tree = Of(map);
            if (b == null || tree == null) return false;
            b.treeAnswer = Fell;
            b.work = null;
            FieldBlight.Mark(map, tree, DesignationDefOf.HarvestPlant);
            return true;
        }

        private static bool Hand(Pawn p) => NewcomerArrivals.Able(p) && !p.DevelopmentalStage.Juvenile() && !p.WorkTypeIsDisabled(WorkTypeDefOf.Growing);

        private static void Work(Map map, NewcomerBook b, Plant tree)
        {
            var job = b.work == Tend ? TendJob : b.work == Seeds ? SeedJob : null;
            if (job == null)
            {
                b.work = null;
                return;
            }
            if (b.Today - b.workSince > NewcomerMath.WorkGiveUpDays)
            {
                b.work = null;
                Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_STree_WorkGivenUp".Translate(tree.def.label.Named("TREE")).Resolve(), new LookTargets(tree), MessageTypeDefOf.NeutralEvent);
                return;
            }
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < 6 || hour > 19 || MapFacts.DangerOf(map) != StoryDanger.None) return;
            var pawns = map.mapPawns.FreeColonistsSpawned;
            if (pawns.Any(p => p.CurJobDef == job)) return;
            var who = b.worker != null && b.worker.Map == map && Hand(b.worker) ? b.worker : pawns.Where(Hand).OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Plants)?.Level ?? 0).FirstOrDefault();
            if (who == null || !who.CanReach(tree, PathEndMode.Touch, Danger.Some)) return;
            var j = JobMaker.MakeJob(job, tree);
            if (b.work == Seeds)
            {
                var cells = SeedCells(map, tree.def);
                if (cells.Count == 0)
                {
                    b.work = null;
                    Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_STree_NoGround".Translate().Resolve(), new LookTargets(tree), MessageTypeDefOf.NeutralEvent);
                    return;
                }
                foreach (var c in cells) j.AddQueuedTarget(TargetIndex.B, c);
            }
            j.locomotionUrgency = LocomotionUrgency.Walk;
            OwnHappenings.Job(who, j);
        }

        /// <summary>
        /// Up to three cells by the colony's ground for the tree's young: 4 to 12 cells out from the home area (round the colony's
        /// people where there is none), on ground a newcomer may come up on, four cells apart.
        /// </summary>
        internal static List<IntVec3> SeedCells(Map map, ThingDef def)
        {
            var list = new List<IntVec3>();
            var home = map.areaManager.Home;
            var cells = home.ActiveCells.ToList();
            for (int i = 0; i < 120 && list.Count < NewcomerMath.SeedTrees; i++)
            {
                IntVec3 c;
                if (cells.Count == 0)
                {
                    if (!StorytellerEvents.TryOpenSpot(map, 6f, 20f, out c)) break;
                }
                else
                {
                    var h = cells.RandomElement();
                    float angle = Rand.Range(0f, 360f) * Mathf.Deg2Rad;
                    int d = Rand.RangeInclusive(NewcomerMath.SeedMinOut, NewcomerMath.SeedMaxOut);
                    c = h + new IntVec3(Mathf.RoundToInt(Mathf.Cos(angle) * d), 0, Mathf.RoundToInt(Mathf.Sin(angle) * d));
                    if (!c.InBounds(map) || NearHome(map, c, NewcomerMath.SeedMinOut - 1)) continue;
                }
                if (!NewcomerArrivals.Spot(map, def, c, true) || list.Any(o => o.InHorDistOf(c, 4f))) continue;
                list.Add(c);
            }
            return list;
        }

        private static bool NearHome(Map map, IntVec3 c, int within)
        {
            var home = map.areaManager.Home;
            foreach (var x in GenRadial.RadialCellsAround(c, within, true))
                if (x.InBounds(map) && home[x])
                    return true;
            return false;
        }

        /// <summary>
        /// The tree tended (the job done): the wild grass and brush round it cleared, a tenth more grown, the record and the news;
        /// its kind is watched like a newcomer's from now on and spreads from it.
        /// </summary>
        public static void Tended(Pawn by, Plant tree)
        {
            var map = by?.Map;
            var b = NewcomerBook.Of(map);
            if (b == null || tree == null || !tree.Spawned) return;
            foreach (var c in GenRadial.RadialCellsAround(tree.Position, NewcomerMath.TendClear, false))
                if (c.InBounds(map) && c.GetPlant(map) is Plant p && !p.sown && !p.def.plant.IsTree && LandPlants.ClassOf(p.def) >= 0)
                    p.Destroy();
            tree.Growth = Mathf.Min(1f, tree.Growth + NewcomerMath.TendGrowth);
            b.work = null;
            b.Note(NewcomerNoteKind.TreeTended, tree.def.defName, NewcomerDir.None, false);
            Watch(map, b, tree.def, 1);
            Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_STree_Tended".Translate(by.Named("PAWN"), tree.def.label.Named("TREE")).Resolve(), new LookTargets(tree),
                MessageTypeDefOf.PositiveEvent);
            NewcomerArrivals.Say(by, "tend", tree.def.label.Named("THING"));
        }

        /// <summary>A young tree of the tree's kind planted from its seed at a cell (the job's step); null when the ground won't take it now.</summary>
        public static Plant Planted(Pawn by, ThingDef def, IntVec3 c)
        {
            var map = by?.Map;
            if (map == null || def == null || !NewcomerArrivals.Spot(map, def, c, true)) return null;
            var young = NewcomerArrivals.Set(map, def, c, NewcomerMath.SeedGrowth);
            // Seed scattered round the young tree as it is planted (Quiet Wonders', where it is on).
            if (young != null) QWLand.Seeds(map, c, QWLandMath.SeedsWhereNew / 2, 0.8f);
            return young;
        }

        /// <summary>The seeds taken and planted (the job done): the record and the news; the kind watched like a newcomer's.</summary>
        public static void Seeded(Pawn by, Plant tree, int planted, IntVec3 at)
        {
            var map = by?.Map;
            var b = NewcomerBook.Of(map);
            if (b == null || tree == null) return;
            b.work = null;
            if (planted <= 0)
            {
                Tell.Minor(NewsKind.Land, Importance.Flavor, map, "CC_STree_NoGround".Translate().Resolve(), new LookTargets(tree), MessageTypeDefOf.NeutralEvent);
                return;
            }
            b.Note(NewcomerNoteKind.TreeSeeded, tree.def.defName, NewcomerDir.None, false);
            Watch(map, b, tree.def, 1 + planted);
            Tell.Message(NewsKind.Colony, Importance.Notable, map,
                "CC_STree_Seeded".Translate(by.Named("PAWN"), planted.Named("COUNT"), tree.def.label.Named("TREE"), Find.ActiveLanguageWorker.Pluralize(tree.def.label).Named("TREES"),
                    StorytellerEvents.Direction(map, at).Named("PLACE")).Resolve(), new LookTargets(at, map), MessageTypeDefOf.PositiveEvent);
            NewcomerArrivals.Say(by, "seeds", tree.def.label.Named("THING"));
        }

        /// <summary>The tree's kind watched like a newcomer's (it spreads from it and may take hold), once.</summary>
        private static void Watch(Map map, NewcomerBook b, ThingDef def, int count)
        {
            if (b.Kinds.Any(k => k.def == def.defName) || !NewcomerMath.MakeRoom(b.Kinds)) return;
            var from = b.treeFrom != null ? DefDatabase<BiomeDef>.GetNamedSilentFail(b.treeFrom) : null;
            b.Kinds.Add(new NewcomerKind { def = def.defName, tree = true, dir = NewcomerLands.WayOf(map, from), cause = "tree", day = b.Today, year = GenLocalDate.Year(map), count = count });
        }

        // ================= Dev =================

        internal static string DevRoot(Map map)
        {
            var b = NewcomerBook.Of(map);
            if (b == null) return "no newcomers' record here.";
            if (Of(map) != null) return "a tree not of this land already stands here: " + b.treeDef + " at " + b.tree.Position + ".";
            var t = Root(map, b, b.Today);
            return t == null ? "no tree fitted, or no open ground 15 to 50 cells from the colony." : t.def.defName + " took root at " + t.Position + " (from " + (b.treeFrom ?? "no land") + ").";
        }

        internal static string DevFound(Map map)
        {
            var b = NewcomerBook.Of(map);
            var tree = Of(map);
            if (b == null || tree == null) return "no tree not of this land stands here.";
            var finder = map.mapPawns.FreeColonistsSpawned.Where(NewcomerArrivals.Able).OrderBy(p => p.Position.DistanceToSquared(tree.Position)).FirstOrDefault();
            if (finder == null) return "nobody able to find it.";
            b.treeFound = -1;
            b.treeAsked = false;
            Found(map, b, tree, finder);
            return finder.LabelShort + " found it" + (b.treeAsked ? "; the council was asked." : "; the council wasn't asked (a question waits, or the council's questions are off).");
        }
    }
}
