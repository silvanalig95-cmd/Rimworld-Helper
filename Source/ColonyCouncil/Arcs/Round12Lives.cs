using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    // Content round 12, the colonists' own lives (docs/content-round-12-lives.md; the player's word of 2 December 2026, "do
    // another large content expansion & review & improvement"). The gaps the second review of the lives counted
    // (docs/review-lives-2.md): fighting up close, the hunt, mining, cooking, art's shared memory, the lands, the seasons, the
    // old and the teens. Five personal stories' workers, six wishes' workers, a life goal's worker, three ambitions' goals and
    // one effect. Each pays off in the game itself (rock and ore dug out, a mentorship, meat and food that keeps, a blade in
    // hand, a supper cooked, a piece of art, stone worth carving, a seat by the water, a hunt, weapons in store), with no mood
    // or a small one. What a story or a wish needs to remember it keeps in the fields they already save. The one hurt is the
    // bouts' (Harm/DrillBouts.cs, through the shared budget) and the hunts' (HuntsBite, through the play-out engine); nothing
    // reads kin. The rules without game types are in Round12LivesMath.cs.

    /// <summary>Helpers the round's stories, wishes, goals and effects share.</summary>
    public static class R12LLives
    {
        private static WorkTypeDef art;

        public static WorkTypeDef Art => art ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Art");

        // ---------------- Ages and seasons ----------------

        public static float Age(Pawn p) => p?.ageTracker == null ? 0f : Flavor.HumanAge(p);

        public static bool Old(Pawn p) => p?.RaceProps != null && p.RaceProps.Humanlike && R12LMath.Old(Age(p));

        private static bool TeenStage(LifeStageDef d)
        {
            string n = d?.defName ?? "";
            return n.IndexOf("teen", StringComparison.OrdinalIgnoreCase) >= 0 && n.IndexOf("preteen", StringComparison.OrdinalIgnoreCase) < 0;
        }

        /// <summary>A teen by the game's own stages (its teenage stage; under eighteen for a race without one), never a child.</summary>
        public static bool Teen(Pawn p)
        {
            if (p?.ageTracker == null || p.RaceProps == null || !p.RaceProps.Humanlike) return false;
            bool raceHas = p.RaceProps.lifeStageAges != null && p.RaceProps.lifeStageAges.Any(a => TeenStage(a?.def));
            return R12LMath.Teen(p.DevelopmentalStage.Adult(), TeenStage(p.ageTracker.CurLifeStage), raceHas, Age(p));
        }

        /// <summary>Land with no seasons (the game's endless summer or endless winter).</summary>
        public static bool NoSeasons(Map map)
        {
            if (map == null) return false;
            var s = GenLocalDate.Season(map);
            return s == Season.PermanentSummer || s == Season.PermanentWinter;
        }

        public static bool Summer(Map map) => map != null && GenLocalDate.Season(map) == Season.Summer;

        public static bool CanFight(Pawn p) => p != null && !p.WorkTagIsDisabled(WorkTags.Violent) && !(ArcUtil.Skill(p, SkillDefOf.Melee)?.TotallyDisabled ?? true);

        /// <summary>Already the one an open wish is about: one at a time, so nobody is asked of by everyone at once.</summary>
        public static bool AskedAbout(Pawn o) => CouncilGameComponent.Instance?.OpenWishes.Any(w => w.other == o) ?? false;

        /// <summary>The lands of the map as line tags ("land:jungle"), for the stories' lines told by the land.</summary>
        public static IEnumerable<string> LandTags(Map map)
        {
            if (map == null) yield break;
            foreach (var l in Lands.Of(map)) yield return "land:" + l;
        }

        /// <summary>The thought by name, softly.</summary>
        public static ThoughtDef Thought(string name) => DefDatabase<ThoughtDef>.GetNamedSilentFail(name);

        public static void Message(Map map, string text, LookTargets look, NewsKind kind = NewsKind.Colony) =>
            Tell.Message(kind, Importance.Notable, map, text, look, MessageTypeDefOf.NeutralEvent);

        // ---------------- Rock ----------------

        /// <summary>The land's rock and ore (any mod's), never a collapsed roof or a building of the colony's.</summary>
        public static bool Rock(ThingDef d) => d?.building != null && d.mineable && (d.building.isNaturalRock || d.building.isResourceRock);

        public static bool Ore(ThingDef d) => d?.building != null && d.building.isResourceRock && d.mineable;

        /// <summary>Rock that is the wall of a room of the colony's (a home in the hill): never dug into.</summary>
        private static bool WallOfARoom(IntVec3 c, Map map)
        {
            for (int i = 0; i < 8; i++)
            {
                var n = c + GenAdj.AdjacentCells[i];
                if (!n.InBounds(map)) continue;
                var e = n.GetEdifice(map);
                if (e != null && e.def.mineable) continue;
                var room = n.GetRoom(map);
                if (room != null && !room.PsychologicallyOutdoors) return true;
            }
            return false;
        }

        private static bool Diggable(IntVec3 c, Map map) =>
            c.InBounds(map) && !c.Fogged(map) && Rock(c.GetEdifice(map)?.def) && map.designationManager.DesignationAt(c, DesignationDefOf.Mine) == null && !WallOfARoom(c, map);

        /// <summary>Rock with open ground beside it, out in the open: a face someone can stand at.</summary>
        private static bool Exposed(IntVec3 c, Map map)
        {
            foreach (var n in GenAdj.CellsAdjacentCardinal(c, Rot4.North, IntVec2.One))
            {
                if (!n.InBounds(map) || !n.Standable(map) || n.Fogged(map)) continue;
                var room = n.GetRoom(map);
                if (room == null || room.PsychologicallyOutdoors) return true;
            }
            return false;
        }

        private static readonly R4LGameCache<int, (int tick, string rock, List<IntVec3> cells)> faceOf = new R4LGameCache<int, (int, string, List<IntVec3>)>();

        /// <summary>
        /// The rock face nearest the colony's middle (ore first): a dozen cells of the land's rock or ore, growing in from one
        /// with open ground beside it, never a wall of a room of the colony's, none marked yet, within reach. Kept an hour.
        /// </summary>
        public static List<IntVec3> Face(Map map, Pawn p, out ThingDef rock)
        {
            rock = null;
            if (map == null || p == null) return new List<IntVec3>();
            int now = Find.TickManager.TicksGame;
            var cache = faceOf.Now;
            if (cache.TryGetValue(map.uniqueID, out var kept) && now - kept.tick < GenDate.TicksPerHour && kept.cells.All(c => Diggable(c, map)))
            {
                rock = DefDatabase<ThingDef>.GetNamedSilentFail(kept.rock ?? "");
                if (rock != null && kept.cells.Count >= R12LMath.FaceMinCells) return kept.cells.ToList();
            }
            var center = TemplatePlanner.ColonyCenter(map);
            var starts = new List<(IntVec3 c, float score)>();
            foreach (var c in GenRadial.RadialCellsAround(center, R12LMath.FaceReach, true))
            {
                if (!Diggable(c, map) || !Exposed(c, map)) continue;
                starts.Add((c, R12LMath.FaceScore(Ore(c.GetEdifice(map).def), c.DistanceTo(center))));
                if (starts.Count >= 300) break;
            }
            var cells = new List<IntVec3>();
            int tried = 0;
            foreach (var (start, _) in starts.OrderByDescending(s => s.score))
            {
                if (++tried > 6) break;
                if (!p.CanReach(start, PathEndMode.Touch, Danger.Some)) continue;
                cells = new List<IntVec3> { start };
                var seen = new HashSet<IntVec3> { start };
                for (int i = 0; i < cells.Count && cells.Count < R12LMath.FaceCells; i++)
                    foreach (var n in GenAdj.CellsAdjacentCardinal(cells[i], Rot4.North, IntVec2.One))
                    {
                        if (cells.Count >= R12LMath.FaceCells || !seen.Add(n) || !Diggable(n, map)) continue;
                        cells.Add(n);
                    }
                if (cells.Count >= R12LMath.FaceMinCells)
                {
                    rock = start.GetEdifice(map).def;
                    break;
                }
                cells.Clear();
            }
            cache[map.uniqueID] = (now, rock?.defName, cells.ToList());
            return cells;
        }

        /// <summary>The cells marked for the game's own mining (those not marked yet); how many.</summary>
        public static int MarkMining(Map map, IEnumerable<IntVec3> cells)
        {
            int marked = 0;
            var dm = map.designationManager;
            foreach (var c in cells)
            {
                if (!c.InBounds(map) || !Rock(c.GetEdifice(map)?.def) || c.Fogged(map)) continue;
                if (dm.DesignationAt(c, DesignationDefOf.Mine) == null) dm.AddDesignation(new Designation(c, DesignationDefOf.Mine));
                marked++;
            }
            return marked;
        }

        public static List<IntVec3> Cells(string encoded) => LifeNewMath.Decode(encoded).Select(c => new IntVec3(c.x, 0, c.z)).ToList();

        public static string Encode(IEnumerable<IntVec3> cells) => LifeNewMath.Encode(cells.Select(c => (c.x, c.z)));

        // ---------------- Stone worth carving ----------------

        /// <summary>What a rock or ore yields as stuff for a piece: the ore itself (jade, gold, silver), else the blocks its chunks are cut into.</summary>
        public static ThingDef MinedStuff(ThingDef rock)
        {
            var mt = rock?.building?.mineableThing;
            if (mt == null) return null;
            if (mt.IsStuff) return mt;
            return mt.butcherProducts?.FirstOrDefault(b => b?.thingDef != null && b.thingDef.IsStuff)?.thingDef;
        }

        /// <summary>Stuff a sculpture is made of (stone or metal) that makes a piece more beautiful than plain rock.</summary>
        public static bool Fine(ThingDef stuff)
        {
            if (stuff?.stuffProps == null) return false;
            var cats = stuff.stuffProps.categories;
            bool carvable = cats != null && (cats.Contains(StuffCategoryDefOf.Stony) || cats.Contains(StuffCategoryDefOf.Metallic));
            float beauty = stuff.stuffProps.statFactors?.GetStatFactorFromList(StatDefOf.Beauty) ?? 1f;
            return R12LMath.FineStuff(true, carvable, beauty);
        }

        /// <summary>A vein of stone or ore worth carving near the colony: one kind's cells together, four to ten, none marked, within reach.</summary>
        public static List<IntVec3> FineVein(Map map, Pawn p, out ThingDef rock)
        {
            rock = null;
            var cells = new List<IntVec3>();
            if (map == null || p == null) return cells;
            var center = TemplatePlanner.ColonyCenter(map);
            var tried = new HashSet<IntVec3>();
            int looked = 0;
            foreach (var c in GenRadial.RadialCellsAround(center, R12LMath.FineReach, true))
            {
                if (tried.Contains(c) || !Diggable(c, map)) continue;
                var d = c.GetEdifice(map).def;
                if (!Fine(MinedStuff(d))) continue;
                var list = new List<IntVec3> { c };
                var seen = new HashSet<IntVec3> { c };
                for (int i = 0; i < list.Count && list.Count < R12LMath.FineMaxCells; i++)
                    foreach (var n in GenAdj.CellsAdjacentCardinal(list[i], Rot4.North, IntVec2.One))
                    {
                        if (list.Count >= R12LMath.FineMaxCells || !seen.Add(n) || !Diggable(n, map) || n.GetEdifice(map).def != d) continue;
                        list.Add(n);
                    }
                tried.UnionWith(list);
                if (list.Count < R12LMath.FineMinCells) continue;
                if (++looked > 5) break;
                if (!list.Any(x => Exposed(x, map)) || !p.CanReach(c, PathEndMode.Touch, Danger.Some)) continue;
                rock = d;
                return list;
            }
            return cells;
        }

        // ---------------- Food ----------------

        public static IEnumerable<Building_WorkTable> Stoves(Map map) =>
            map == null ? Enumerable.Empty<Building_WorkTable>()
                : map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(b => b.Spawned && Avail.IsWorkstationFor(b.def, SkillDefOf.Cooking));

        private static bool TakesMeat(RecipeDef r)
        {
            try
            {
                return r.ingredients != null && r.ingredients.Any(i => i?.filter != null && i.filter.AllowedThingDefs.Any(d => d.IsMeat));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// The recipe at one of the colony's cooking benches for food that keeps, made with meat: the game's pemmican, a mod's
        /// preserved or smoked meat; the longest keeping first (R12LMath.KeepsScore). Null for none the colony can make now.
        /// </summary>
        public static RecipeDef KeepingRecipe(Map map, out Building_WorkTable bench)
        {
            bench = null;
            RecipeDef best = null;
            float bestScore = 0f;
            foreach (var b in Stoves(map))
                foreach (var r in b.def.AllRecipes)
                {
                    var food = r?.ProducedThingDef;
                    if (food?.ingestible == null || !r.AvailableNow) continue;
                    float days = food.GetCompProperties<CompProperties_Rottable>()?.daysToRotStart ?? 9999f;
                    float score = R12LMath.KeepsScore(food.ingestible.HumanEdible, food.IsDrug, TakesMeat(r), days, food.BaseMarketValue);
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = r;
                    bench = b;
                }
            return best;
        }

        /// <summary>The plainest meal recipe at the colony's cooking benches someone can cook (one meal a time, not in bulk), or null.</summary>
        public static RecipeDef PlainMeal(Map map, Pawn cook, out Building_WorkTable bench)
        {
            bench = null;
            RecipeDef best = null;
            float bestScore = float.MinValue;
            foreach (var b in Stoves(map))
                foreach (var r in b.def.AllRecipes)
                {
                    var meal = r?.ProducedThingDef;
                    if (meal?.ingestible == null || !meal.ingestible.IsMeal || !meal.ingestible.HumanEdible || meal.IsDrug || !r.AvailableNow) continue;
                    if (cook != null && !r.PawnSatisfiesSkillRequirements(cook)) continue;
                    int made = r.products?.FirstOrDefault()?.count ?? 1;
                    float score = (meal.ingestible.preferability == FoodPreferability.MealSimple ? 100f : 0f) - (made > 1 ? 50f : 0f) - meal.BaseMarketValue;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = r;
                    bench = b;
                }
            return best;
        }

        /// <summary>How much of something the colony has, in store or lying about.</summary>
        public static int Have(Map map, ThingDef d)
        {
            if (map == null || d == null) return 0;
            try
            {
                return map.listerThings.ThingsOfDef(d).Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer)).Sum(t => t.stackCount);
            }
            catch
            {
                return map.resourceCounter.GetCount(d);
            }
        }

        /// <summary>A bill for the recipe, first on the bench, for one person when given (the recipe's own ingredient settings kept).</summary>
        public static Bill_Production Bill(Building_WorkTable bench, RecipeDef recipe, int count, Pawn only, ThingDef stuff = null)
        {
            if (bench == null || recipe == null || !(recipe.MakeNewBill() is Bill_Production bill)) return null;
            bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
            bill.repeatCount = Math.Max(1, count);
            if (only != null && recipe.PawnSatisfiesSkillRequirements(only)) bill.SetPawnRestriction(only);
            if (stuff != null)
            {
                // The one stuff, with the recipe's own fresh and rotten settings kept.
                bill.ingredientFilter.SetDisallowAll(null, DefDatabase<SpecialThingFilterDef>.AllDefsListForReading);
                bill.ingredientFilter.SetAllow(stuff, true);
            }
            VarietyThree.First(bench, bill);
            return bill;
        }

        // ---------------- Game ----------------

        /// <summary>
        /// Game for the hunt near the colony: safe game by the play-outs' own rule (never a predator, nothing big or likely to
        /// turn, nobody's), of a size worth it; the land's own kinds first, the most meat first. Never a Pokémon.
        /// </summary>
        public static Pawn Game(Map map)
        {
            if (map == null) return null;
            var center = TemplatePlanner.ColonyCenter(map);
            var own = new HashSet<PawnKindDef>(BiomeAnimals.Of(map.Biome));
            var dm = map.designationManager;
            return map.mapPawns.AllPawnsSpawned.ToList()
                .Where(a => PlayHunt.Safe(a, map) && !PokeWorldLink.IsPokemon(a) && dm.DesignationOn(a) == null
                            && R12LMath.Game(a.RaceProps.predator, a.RaceProps.baseBodySize, 0f, a.Position.DistanceTo(center)))
                .OrderByDescending(a => own.Contains(a.kindDef) ? 1 : 0).ThenByDescending(a => a.GetStatValue(StatDefOf.MeatAmount)).FirstOrDefault();
        }

        public static float ColonyKills(Map map) => map == null ? 0f : map.mapPawns.FreeColonists.Sum(p => p.records?.GetValue(RecordDefOf.KillsAnimals) ?? 0f);

        // ---------------- Blades ----------------

        public static bool Unarmed(Pawn p) => p?.equipment != null && p.equipment.Primary == null;

        /// <summary>The melee weapons lying spare in the colony's stores (not forbidden, nobody's, in a stockpile or on a shelf).</summary>
        public static IEnumerable<Thing> SpareBlades(Map map)
        {
            if (map == null) yield break;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon))
            {
                if (t == null || !t.Spawned || !t.def.IsMeleeWeapon || t.IsForbidden(Faction.OfPlayer) || !t.IsInAnyStorage()) continue;
                if (t.TryGetComp<CompBladelinkWeapon>() != null) continue;
                yield return t;
            }
        }

        /// <summary>The best spare blade in the stores the pupil may take up (the game's own rule), or null.</summary>
        public static Thing BladeFor(Map map, Pawn pupil) =>
            SpareBlades(map).Select(t => (t, score: R12LMath.BladeScore(EquipmentUtility.CanEquip(t, pupil), true, t.MarketValue)))
                .Where(x => x.score > 0f).OrderByDescending(x => x.score).Select(x => x.t).FirstOrDefault();

        /// <summary>
        /// The cheapest melee weapon one of the colony's benches makes now (of the game's or a mod's, its stuff in store), or null.
        /// </summary>
        public static RecipeDef BladeRecipe(Map map, out Building_WorkTable bench, out ThingDef stuff)
        {
            bench = null;
            stuff = null;
            RecipeDef best = null;
            float bestCost = float.MaxValue;
            if (map == null) return null;
            foreach (var b in map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().Where(b => b.Spawned))
                foreach (var r in b.def.AllRecipes)
                {
                    var w = r?.ProducedThingDef;
                    if (w == null || !w.IsMeleeWeapon || !r.AvailableNow || w.HasComp(typeof(CompBladelinkWeapon))) continue;
                    ThingDef s = null;
                    if (w.MadeFromStuff)
                    {
                        int need = Math.Max(1, w.costStuffCount);
                        s = map.resourceCounter.AllCountedAmounts.Where(kv => kv.Value >= need * R12LMath.BladesMax && kv.Key.IsStuff && r.fixedIngredientFilter != null
                                                                              && r.fixedIngredientFilter.Allows(kv.Key))
                            .OrderBy(kv => kv.Key.BaseMarketValue).Select(kv => kv.Key).FirstOrDefault();
                        if (s == null) continue;
                    }
                    else if (w.CostList != null && !w.CostList.All(c => c?.thingDef != null && map.resourceCounter.GetCount(c.thingDef) >= c.count * R12LMath.BladesMax)) continue;
                    float cost = w.BaseMarketValue + (s?.BaseMarketValue ?? 0f) * w.costStuffCount;
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    best = r;
                    bench = b;
                    stuff = s;
                }
            return best;
        }

        // ---------------- Art ----------------

        /// <summary>The smallest piece of art the artist can make at one of the colony's benches, in a stuff in store (the cheapest).</summary>
        public static RecipeDef SmallArt(Map map, Pawn artist, out Building_WorkTable bench, out ThingDef stuff)
        {
            bench = null;
            stuff = null;
            if (map == null || artist == null) return null;
            var counted = map.resourceCounter.AllCountedAmounts;
            foreach (var b in ArtBenches.Of(map))
                foreach (var r in b.def.AllRecipes.Where(ArtBenches.IsArt).OrderBy(ArtBenches.Cost))
                {
                    int cost = ArtBenches.Cost(r);
                    if (cost <= 0 || !r.PawnSatisfiesSkillRequirements(artist)) continue;
                    var have = counted.Where(kv => kv.Value >= cost && ArtBenches.Takes(r, kv.Key)).OrderBy(kv => kv.Key.BaseMarketValue).Select(kv => kv.Key).FirstOrDefault();
                    if (have == null) continue;
                    bench = b;
                    stuff = have;
                    return r;
                }
            return null;
        }

        public static int Newest(Map map) => map == null ? -1 : map.listerThings.AllThings.Select(t => t.thingIDNumber).DefaultIfEmpty(-1).Max();

        /// <summary>A piece of art made by them (their name on it), set up or packed.</summary>
        public static bool MadeBy(Thing t, Pawn p)
        {
            var inner = (t as MinifiedThing)?.InnerThing ?? t;
            var comp = inner?.TryGetComp<CompArt>();
            if (comp == null || !comp.Active || p?.Name == null) return false;
            string author = ColoredText.StripTags(comp.AuthorName.RawText ?? "");
            return !author.NullOrEmpty() && author.Contains(p.Name.ToStringShort);
        }

        public static Thing PieceSince(Map map, Pawn by, int since)
        {
            if (map == null || by == null || since < 0) return null;
            return map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing))
                .FirstOrDefault(t => ((t as MinifiedThing)?.InnerThing ?? t).thingIDNumber > since && ((t as MinifiedThing)?.InnerThing?.def ?? t.def).IsArt && MadeBy(t, by));
        }

        // ---------------- Water ----------------

        private static bool Water(IntVec3 c, Map map) => c.InBounds(map) && (c.GetTerrain(map)?.IsWater ?? false);

        /// <summary>The water's word: the sea, a river, or the water.</summary>
        public static string WaterWord(Map map, IntVec3 water)
        {
            string n = water.InBounds(map) ? water.GetTerrain(map)?.defName ?? "" : "";
            if (n.IndexOf("Ocean", StringComparison.OrdinalIgnoreCase) >= 0) return "CC_R12L_Water_Sea".Translate().Resolve();
            if (n.IndexOf("Moving", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("River", StringComparison.OrdinalIgnoreCase) >= 0) return "CC_R12L_Water_River".Translate().Resolve();
            if (Lands.Of(map).Contains("lake")) return "CC_R12L_Water_Lake".Translate().Resolve();
            return "CC_R12L_Water_Water".Translate().Resolve();
        }

        private static bool SittableNear(Map map, IntVec3 c) =>
            GenRadial.RadialCellsAround(c, R12LMath.SeatClear, true).Any(n => n.InBounds(map) && n.GetThingList(map).Any(t =>
                (t.def.building?.isSittable ?? false) || ((t is Blueprint || t is Frame) && (t.def.entityDefToBuild as ThingDef)?.building?.isSittable == true)));

        /// <summary>
        /// The bank nearest the colony's middle to set a seat on: open ground by water (the sea, a lake, a river, a mod's water),
        /// under the sky, no seat already by it, where the game would let it stand, facing the water. Invalid for none.
        /// </summary>
        public static IntVec3 WaterSeatCell(Map map, Pawn p, ThingDef seat, ThingDef stuff, out Rot4 rot, out IntVec3 water)
        {
            rot = Rot4.South;
            water = IntVec3.Invalid;
            if (map == null || p == null || seat == null) return IntVec3.Invalid;
            var center = TemplatePlanner.ColonyCenter(map);
            int looked = 0;
            foreach (var c in GenRadial.RadialCellsAround(center, R12LMath.WaterReach, true))
            {
                if (!c.InBounds(map) || Water(c, map) || !c.Standable(map) || c.Roofed(map) || c.Fogged(map) || c.GetEdifice(map) != null || c.GetZone(map) != null) continue;
                IntVec3 w = IntVec3.Invalid;
                for (int i = 0; i < 4; i++)
                    if (Water(c + GenAdj.CardinalDirections[i], map))
                    {
                        w = c + GenAdj.CardinalDirections[i];
                        break;
                    }
                if (!w.IsValid) continue;
                if (++looked > 40) break;
                var room = c.GetRoom(map);
                if (room != null && !room.PsychologicallyOutdoors) continue;
                if (SittableNear(map, c) || !p.CanReach(c, PathEndMode.OnCell, Danger.Some)) continue;
                var facing = Rot4.FromIntVec3(w - c);
                foreach (var r in new[] { facing, Rot4.South })
                {
                    if (!GenConstruct.CanPlaceBlueprintAt(seat, c, r, map, false, null, null, stuff).Accepted) continue;
                    rot = r;
                    water = w;
                    return c;
                }
            }
            return IntVec3.Invalid;
        }
    }

    // =====================================================================================================
    // Personal stories
    // =====================================================================================================

    /// <summary>
    /// The old hand at the rock face (Rimfolk_R12L_Arc_RockFace): an old miner of the colony's (fifty or more, Mining 6, or 4
    /// and keen) and someone a generation younger who can mine and knows less of it (a teen first). They talk it over; the old
    /// one marks a dozen cells of the rock face nearest the colony for the game's own mining (ore first), and gives the first
    /// lesson at it (a lesson of the play-out engine). Once two in three of the cells are dug out, the old one takes the younger
    /// on to teach (a mentorship in the social web). The key keeps the rock and the cells; {NAME} is the rock.
    /// </summary>
    public class R12LArcWorker_RockFace : ArcWorker
    {
        private static List<IntVec3> Cells(Arc arc) => R12LMath.ReadFaceKey(arc?.key, out _, out string cells) ? R12LLives.Cells(cells) : new List<IntVec3>();

        private static int Dug(Arc arc, Map map, List<IntVec3> cells) => map == null ? 0 : cells.Count(c => c.InBounds(map) && !R12LLives.Rock(c.GetEdifice(map)?.def));

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, WorkTypeDefOf.Mining) || !R12LLives.Old(p)) return null;
            var mine = ArcUtil.Skill(p, SkillDefOf.Mining);
            if (mine == null || mine.TotallyDisabled || !R12LMath.RockTeacher(R12LLives.Age(p), mine.Level, People.Passionate(mine), ArcUtil.DaysHere(p))) return null;
            var pupil = home.Where(o => o != p && o.Map == map && Round4Lives.Grown(o) && !o.WorkTypeIsDisabled(WorkTypeDefOf.Mining) && !(ArcUtil.Skill(o, SkillDefOf.Mining)?.TotallyDisabled ?? true)
                                        && R12LMath.RockPupil(mine.Level, ArcUtil.Level(o, SkillDefOf.Mining), R12LLives.Age(p), R12LLives.Age(o), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p),
                                            Round4Lives.Rivals(p, o)))
                .OrderByDescending(o => R12LMath.PupilOrder(R12LLives.Teen(o), R12LLives.Age(o), ArcUtil.Level(o, SkillDefOf.Mining))).FirstOrDefault();
            if (pupil == null) return null;
            var face = R12LLives.Face(map, p, out var rock);
            if (rock == null || face.Count < R12LMath.FaceMinCells) return null;
            // Hilly land has more rock to show; the hills' and the mountains' lines are its own.
            bool hilly = map.TileInfo != null && map.TileInfo.hilliness >= Hilliness.LargeHills;
            return new ArcCandidate { other = pupil, skill = SkillDefOf.Mining, name = rock.label, weight = (hilly ? 1.3f : 1f) * (People.Passionate(mine) ? 1.1f : 1f) };
        }

        public override IEnumerable<string> LineTags(Arc arc) => R12LLives.LandTags(arc?.pawn?.MapHeld);

        /// <summary>After the talk: the face marked for the game's own mining, and the first lesson at it.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage != 0) return;
            try
            {
                var map = arc.pawn?.MapHeld;
                var cells = R12LLives.Face(map, arc.pawn, out var rock);
                if (rock == null || cells.Count < R12LMath.FaceMinCells || R12LLives.MarkMining(map, cells) == 0) return;
                arc.key = R12LMath.FaceKey(rock.defName, R12LLives.Encode(cells));
                arc.name = rock.label;
                R11PLives.Dust(map, cells[0]);
                R12LLives.Message(map, "CC_R12L_RockMarked".Translate(arc.pawn.Named("PAWN"), arc.other.Named("OTHER"), rock.label.Named("ROCK")).Resolve(),
                    new LookTargets(new TargetInfo(cells[0], map)), NewsKind.Land);
                var ctx = new DilemmaContext { map = map, a = arc.pawn, b = arc.other, skill = SkillDefOf.Mining };
                new DilemmaEffect_Lesson
                {
                    label = "CC_R12L_Play_RockLesson".Translate(arc.pawn.Named("OTHER")).Resolve(),
                    teacher = PlayWho.A, student = PlayWho.B, skill = SkillDefOf.Mining, hours = new IntRange(8, 17), duration = new FloatRange(2f, 3f)
                }.Apply(ctx);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: the rock face", e);
            }
        }

        /// <summary>Stage 1: two in three of the marked cells dug out.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.stage != 1) return false;
            var map = arc.pawn?.MapHeld;
            var cells = Cells(arc);
            if (map == null || cells.Count == 0 || !R12LMath.FaceMined(Dug(arc, map, cells), cells.Count)) return false;
            R11PLives.Dust(map, cells[cells.Count / 2]);
            return true;
        }

        /// <summary>The marks taken off the rock before it was dug out (or never laid for want of rock).</summary>
        public override string Broken(Arc arc)
        {
            if (arc.stage != 1) return null;
            var map = arc.pawn?.MapHeld;
            var cells = Cells(arc);
            if (map == null || cells.Count == 0) return "gone";
            var left = cells.Where(c => c.InBounds(map) && R12LLives.Rock(c.GetEdifice(map)?.def)).ToList();
            return left.Count > 0 && !left.Any(c => map.designationManager.DesignationAt(c, DesignationDefOf.Mine) != null) ? "gone" : null;
        }
    }

    /// <summary>
    /// Meat for the lean months (Rimfolk_R12L_Arc_LeanMonths): in autumn (any time on land with no seasons), a hunter of the
    /// colony's and a cook they get on with, game near the colony (the land's own kinds first), and food that keeps the colony
    /// can make from meat at its cooking bench. They talk it over; the game is marked for the game's own hunting; once it is
    /// down, a bill for food that keeps is set first on the bench for the cook; once a batch of it is in store, the story ends.
    /// The key keeps the animal (then the food), the tag the store before the bill; {NAME} is the game. Lines by the land.
    /// </summary>
    public class R12LArcWorker_LeanMonths : ArcWorker
    {
        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R12LLives.CanFight(p) || !R9PLives.Does(p, WorkTypeDefOf.Hunting) || !PlayHunt.CanHunt(p)) return null;
            if (!R12LMath.LeanSeason(Round4Lives.Autumn(map), R12LLives.NoSeasons(map))) return null;
            var shoot = ArcUtil.Skill(p, SkillDefOf.Shooting);
            if (shoot == null || shoot.TotallyDisabled || !R12LMath.LeanHunter(shoot.Level, People.Passionate(shoot))) return null;
            var cook = home.Where(o => o != p && o.Map == map && Round4Lives.Grown(o) && R9PLives.Does(o, R9PLives.Cooking)
                                       && R12LMath.LeanPair(ArcUtil.Level(o, SkillDefOf.Cooking), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p)))
                .OrderByDescending(o => ArcUtil.Opinion(p, o) + ArcUtil.Opinion(o, p)).FirstOrDefault();
            if (cook == null || R12LLives.KeepingRecipe(map, out _) == null) return null;
            var game = R12LLives.Game(map);
            if (game == null) return null;
            return new ArcCandidate { other = cook, skill = SkillDefOf.Shooting, name = game.KindLabel, weight = People.Passionate(shoot) ? 1.2f : 1f };
        }

        public override IEnumerable<string> LineTags(Arc arc) => R12LLives.LandTags(arc?.pawn?.MapHeld);

        private static Pawn Animal(Map map, int id) => map?.mapPawns.AllPawnsSpawned.FirstOrDefault(a => a.thingIDNumber == id && !a.Dead);

        private static bool Corpse(Map map, int id) =>
            map != null && map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>().Any(c => c.InnerPawn?.thingIDNumber == id);

        /// <summary>After the talk: the game marked for the hunt. After the kill: the bill for food that keeps, for the cook.</summary>
        public override void Settle(Arc arc)
        {
            var map = arc.pawn?.MapHeld;
            if (map == null) return;
            try
            {
                if (arc.stage == 0)
                {
                    var game = R12LLives.Game(map);
                    if (game == null) return;
                    map.designationManager.AddDesignation(new Designation(game, DesignationDefOf.Hunt));
                    arc.key = R12LMath.Pair(game.thingIDNumber, (int)R12LLives.ColonyKills(map));
                    arc.name = game.KindLabel;
                    R12LLives.Message(map, "CC_R12L_LarderHunt".Translate(arc.pawn.Named("PAWN"), arc.other.Named("OTHER"), game.Named("GAME")).Resolve(), new LookTargets(game), NewsKind.Land);
                }
                else if (arc.stage == 1)
                {
                    var recipe = R12LLives.KeepingRecipe(map, out var bench);
                    var food = recipe?.ProducedThingDef;
                    if (food == null) return;
                    int batch = recipe.products?.FirstOrDefault()?.count ?? 1;
                    var cook = arc.other != null && R9PLives.Does(arc.other, R9PLives.Cooking) ? arc.other : null;
                    if (R12LLives.Bill(bench, recipe, 1, cook) == null) return;
                    arc.key = food.defName;
                    arc.tag = R12LMath.Pair(R12LLives.Have(map, food), batch);
                    R12LLives.Message(map, "CC_R12L_LarderBill".Translate(arc.other.Named("OTHER"), food.label.Named("FOOD"), arc.name.Named("GAME")).Resolve(), new LookTargets(bench));
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: meat for the lean months", e);
            }
        }

        /// <summary>Stage 1: the game down (its body lies on the map, or the colony's hunters have a kill more). Stage 2: a batch put up.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            var map = arc.pawn?.MapHeld;
            if (map == null) return false;
            if (arc.stage == 1)
            {
                if (!R12LMath.ReadPair(arc.key, out int id, out int kills)) return false;
                if (Animal(map, id) != null) return false;
                return Corpse(map, id) || R12LLives.ColonyKills(map) > kills;
            }
            if (arc.stage != 2) return false;
            var food = DefDatabase<ThingDef>.GetNamedSilentFail(arc.key ?? "");
            return food != null && R12LMath.ReadPair(arc.tag, out int before, out int batch) && R12LMath.LeanStored(R12LLives.Have(map, food), before, batch);
        }

        /// <summary>The game gone off the map, or its mark taken off, before it was hunted.</summary>
        public override string Broken(Arc arc)
        {
            if (arc.stage != 1) return null;
            var map = arc.pawn?.MapHeld;
            if (map == null || !R12LMath.ReadPair(arc.key, out int id, out int kills)) return "gone";
            var a = Animal(map, id);
            if (a != null) return map.designationManager.DesignationOn(a, DesignationDefOf.Hunt) == null ? "gone" : null;
            return Corpse(map, id) || R12LLives.ColonyKills(map) > kills ? null : "gone";
        }
    }

    /// <summary>
    /// A blade of their own (Rimfolk_R12L_Arc_Blade): in summer (any time on land with no seasons), a good fighter up close
    /// and someone who can fight but carries nothing and knows little of it (a teen first). They talk; two evening bouts out in
    /// the open (the colony's own bouts, Harm/DrillBouts.cs: pulled blows, one in twenty-five landing for real through the shared
    /// harm budget, shown); then the best spare blade in the stores, one they may take up, is carried over to them by hand (the
    /// play-out engine) and they take it up; the fighter goes on teaching them (a mentorship). The key keeps the bouts, then the
    /// blade; {NAME} is the blade.
    /// </summary>
    public class R12LArcWorker_Blade : ArcWorker
    {
        private static readonly R4LGameCache<int, DrillBout> boutOf = new R4LGameCache<int, DrillBout>();

        private static bool CanBout(Pawn p) =>
            R12LLives.CanFight(p) && PlayOuts.OurPerson(p) && !p.DevelopmentalStage.Juvenile() && Together.Able(p) && Together.FreeTime(p) && PlayOuts.CanJoin(p)
            && PlayOuts.Interruptible(p) && !PlayOuts.NeedsPress(p) && p.GetLord() == null && DrillBouts.Of(p) == null && !OwnHappenings.Held(p);

        private static bool BoutsHere(Map map) => map != null && map.IsPlayerHome && PlayOuts.On && DrillBouts.Job != null && Harm.SystemOn(HarmKinds.Drills.system);

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R12LLives.CanFight(p) || ArcUtil.Psychopath(p)) return null;
            if (!R12LMath.BladeSeason(R12LLives.Summer(map), R12LLives.NoSeasons(map))) return null;
            var mine = ArcUtil.Skill(p, SkillDefOf.Melee);
            if (mine == null || !R12LMath.BladeTeacher(mine.Level, People.Passionate(mine))) return null;
            var pupil = home.Where(o => o != p && o.Map == map && Round4Lives.Grown(o) && R12LLives.CanFight(o) && !ArcUtil.Psychopath(o)
                                        && R12LMath.BladePupil(ArcUtil.Level(o, SkillDefOf.Melee), R12LLives.Unarmed(o), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p), Round4Lives.Rivals(p, o))
                                        && R12LLives.BladeFor(map, o) != null)
                .OrderByDescending(o => R12LMath.PupilOrder(R12LLives.Teen(o), R12LLives.Age(o), ArcUtil.Level(o, SkillDefOf.Melee))).FirstOrDefault();
            if (pupil == null) return null;
            return new ArcCandidate { other = pupil, skill = SkillDefOf.Melee, key = R8LMath.SparKey(0, -1), name = R12LLives.BladeFor(map, pupil).def.label, weight = 1f };
        }

        private static Thing Blade(Arc arc)
        {
            if (!int.TryParse(arc?.key ?? "", out int id)) return null;
            var pupil = arc.other;
            if (pupil?.equipment?.Primary != null && pupil.equipment.Primary.thingIDNumber == id) return pupil.equipment.Primary;
            var carried = pupil?.inventory?.innerContainer?.FirstOrDefault(t => t.thingIDNumber == id);
            if (carried != null) return carried;
            var map = arc.pawn?.MapHeld;
            return map?.listerThings.ThingsInGroup(ThingRequestGroup.Weapon).FirstOrDefault(t => t.thingIDNumber == id)
                   ?? map?.mapPawns.FreeColonistsSpawned.Select(c => c.carryTracker?.CarriedThing).FirstOrDefault(t => t != null && t.thingIDNumber == id);
        }

        /// <summary>
        /// Stage 1: two evening bouts (with bouts not shown on the map, they practise their own way and it's had). Stage 2: the
        /// blade at their feet, in their hands or their pack.
        /// </summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.pawn == null || arc.other == null) return false;
            if (arc.stage == 1)
            {
                var map = arc.pawn.MapHeld;
                if (!BoutsHere(map))
                {
                    ArcUtil.Skill(arc.other, SkillDefOf.Melee)?.Learn(R8LMath.SparXpLearner * 2f, true);
                    ArcUtil.Skill(arc.pawn, SkillDefOf.Melee)?.Learn(R8LMath.SparXpPartner, true);
                    return true;
                }
                R8LMath.ReadSparKey(arc.key, out int bouts, out int day);
                var cache = boutOf.Now;
                if (cache.TryGetValue(arc.pawn.thingIDNumber, out var bout) && bout != null)
                {
                    if (!bout.over && Find.TickManager.TicksGame - bout.start <= 2 * GenDate.TicksPerHour) return false;
                    cache.Remove(arc.pawn.thingIDNumber);
                    if (bout.swings > 0 || bout.hurt != null) bouts++;
                    if (bout.hurt != null) arc.tag = "blow";
                    else if (bout.swings >= HarmMath.DrillSwings * 2)
                    {
                        // together: the two have just finished their bout side by side.
                        ArcUtil.Skill(arc.other, SkillDefOf.Melee)?.Learn(R8LMath.SparXpLearner, true);
                        ArcUtil.Skill(arc.pawn, SkillDefOf.Melee)?.Learn(R8LMath.SparXpPartner, true);
                    }
                    arc.key = R8LMath.SparKey(bouts, day);
                }
                if (bouts >= R8LMath.SparBouts) return true;
                try
                {
                    Call(arc, bouts, day);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 12: a blade's bout", e);
                }
                return false;
            }
            if (arc.stage != 2) return false;
            var blade = Blade(arc);
            if (blade == null) return false;
            bool held = arc.other.equipment?.Primary == blade || (arc.other.inventory?.innerContainer?.Contains(blade) ?? false);
            // Nothing handed over on the map: theirs from the stores. Handed over: it waits forbidden until it lies at their
            // feet; the hour after, they may have walked on or the haulers carried it back to the stores, and then they go and
            // take it up (review of rounds 12 and 13: the story waited out its days with the blade handed over).
            bool here = blade.Spawned && arc.other.Spawned && blade.Map == arc.other.Map;
            return RR12Math.BladeHandedOver(held, PlayOuts.On, here, blade.IsForbidden(Faction.OfPlayer), here && blade.Position.InHorDistOf(arc.other.Position, R12LMath.HandedReach),
                here && CanFetch(arc.other, blade));
        }

        /// <summary>Free to go and take the blade up where it lies: nothing in hand, up and about, not on the player's order, and able to reach it.</summary>
        private static bool CanFetch(Pawn pupil, Thing blade) =>
            pupil.equipment != null && pupil.equipment.Primary == null && PlayOuts.CanJoin(pupil) && PlayOuts.Interruptible(pupil) && !OwnHappenings.Held(pupil)
            && EquipmentUtility.CanEquip(blade, pupil) && pupil.CanReserveAndReach(blade, PathEndMode.ClosestTouch, Danger.Some);

        private static void Call(Arc arc, int bouts, int day)
        {
            var a = arc.pawn;
            var b = arc.other;
            var map = a.MapHeld;
            int today = GenLocalDate.Year(map) * 60 + GenLocalDate.DayOfYear(map);
            if (!HarmMath.DrillHour(GenLocalDate.HourOfDay(map)) || !R8LMath.BoutDue(bouts, day, today)) return;
            if (PlayOuts.WhyNotNow(map, false) != null || !JoyUtility.EnjoyableOutsideNow(map)) return;
            if (!CanBout(a) || !CanBout(b) || a.Map != b.Map) return;
            var center = PlaySpots.OpenCell(map, a);
            if (!center.IsValid || !DrillBouts.Places(map, center, a, b, new List<IntVec3>(), out var ra, out var rb)) return;
            // apart: the two are called to their places from wherever they are; the bout begins once both stand there.
            if (!DrillBouts.Begin(map, a, b, ra, rb, false, false, false, "spar", HarmKinds.Drills, HarmSixMath.SparBlowChance)) return;
            boutOf.Now[a.thingIDNumber] = DrillBouts.Of(a);
            arc.key = R8LMath.SparKey(bouts, today);
        }

        /// <summary>After the bouts: the blade carried over to them by hand. Once it is theirs: they take it up when their hands are free.</summary>
        public override void Settle(Arc arc)
        {
            var map = arc.pawn?.MapHeld;
            var pupil = arc.other;
            if (map == null || pupil == null) return;
            try
            {
                if (arc.stage == 1)
                {
                    var blade = R12LLives.BladeFor(map, pupil);
                    if (blade == null) return;
                    arc.key = blade.thingIDNumber.ToString();
                    arc.name = blade.def.label;
                    if (LifeHands.Give(arc.pawn, pupil, blade, "CC_R12L_Play_Blade".Translate(pupil.Named("OTHER")).Resolve()) != null) return;
                    // Not handed over on the map (answers not played out): taken from the stores there and then.
                    TakeUp(pupil, blade, true);
                }
                else if (arc.stage == 2)
                {
                    var blade = Blade(arc);
                    if (blade == null || !blade.Spawned) return;
                    // At their feet they take it up there; carried back to the stores since, they walk over and take it up (the game's own).
                    if (!PlayOuts.On || blade.Map != pupil.Map || blade.Position.InHorDistOf(pupil.Position, R12LMath.HandedReach + 2f)) TakeUp(pupil, blade, !PlayOuts.On);
                    else if (CanFetch(pupil, blade)) OwnHappenings.Job(pupil, JobMaker.MakeJob(JobDefOf.Equip, blade));
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: a blade handed over", e);
            }
        }

        /// <summary>
        /// The blade taken up, by someone up and about with nothing in hand, not drafted, in a break or downed; else it stays theirs
        /// where it lies. Handed over, only from beside them; with nothing handed over on the map, from the stores.
        /// </summary>
        private static void TakeUp(Pawn pupil, Thing blade, bool fromStores)
        {
            if (!(blade is ThingWithComps w) || pupil.equipment == null || pupil.equipment.Primary != null || pupil.Drafted || pupil.Downed || pupil.InMentalState || !pupil.Spawned
                || !EquipmentUtility.CanEquip(blade, pupil)) return;
            if (w.Spawned)
            {
                if (w.Map != pupil.Map || (!fromStores && !w.Position.InHorDistOf(pupil.Position, R12LMath.HandedReach + 2f))) return;
                w.DeSpawn();
            }
            else if (w.holdingOwner != null) return;
            pupil.equipment.AddEquipment(w);
            R9PLives.Sparkle(pupil, 3);
            R12LLives.Message(pupil.Map, "CC_R12L_BladeTaken".Translate(pupil.Named("PAWN"), w.LabelNoCount.Named("BLADE")).Resolve(), new LookTargets(pupil), NewsKind.People);
        }

        /// <summary>A fight between the two; the blade gone before it was theirs.</summary>
        public override string Broken(Arc arc)
        {
            if (arc.stage >= arc.def.LastStage) return null;
            if (ArcLives.FoughtSince(arc, arc.pawn, arc.other)) return "fight";
            return arc.stage == 2 && Blade(arc) == null ? "gone" : null;
        }
    }

    /// <summary>
    /// Handing over the kitchen (Rimfolk_R12L_Arc_Kitchen): an old cook of the colony's (fifty or more, Cooking 6) and a younger
    /// one who cooks too and knows less of it. They talk; a lesson at the stove (the play-out engine's); once the younger has
    /// practised, a bill for a supper of the plainest meal, one for each of the colony (four to eight), first on the bench for
    /// the younger; once they have cooked it, a supper for everyone (the feast engine: the colony's meals eaten at the table),
    /// and the old cook goes on teaching them (a mentorship). The key keeps the recipe, the tag their meals before.
    /// </summary>
    public class R12LArcWorker_Kitchen : ArcWorker
    {
        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, R9PLives.Cooking) || !R12LLives.Old(p)) return null;
            int mine = ArcUtil.Level(p, SkillDefOf.Cooking);
            if (!R12LMath.KitchenOld(R12LLives.Age(p), mine)) return null;
            var pupil = home.Where(o => o != p && o.Map == map && Round4Lives.Grown(o) && R9PLives.Does(o, R9PLives.Cooking) && R12LLives.Age(o) < R12LLives.Age(p)
                                        && R12LMath.KitchenPupil(mine, ArcUtil.Level(o, SkillDefOf.Cooking), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p), Round4Lives.Rivals(p, o))
                                        && R12LLives.PlainMeal(map, o, out _) != null)
                .OrderByDescending(o => R12LMath.PupilOrder(R12LLives.Teen(o), R12LLives.Age(o), ArcUtil.Level(o, SkillDefOf.Cooking))).FirstOrDefault();
            return pupil == null ? null : new ArcCandidate { other = pupil, skill = SkillDefOf.Cooking, weight = People.Passionate(ArcUtil.Skill(p, SkillDefOf.Cooking)) ? 1.2f : 1f };
        }

        /// <summary>After the talk: the lesson at the stove. After the practice: the supper's bill. Once cooked: the supper.</summary>
        public override void Settle(Arc arc)
        {
            var map = arc.pawn?.MapHeld;
            var pupil = arc.other;
            if (map == null || pupil == null) return;
            try
            {
                if (arc.stage == 0)
                {
                    var ctx = new DilemmaContext { map = map, a = arc.pawn, b = pupil, skill = SkillDefOf.Cooking };
                    new DilemmaEffect_Lesson
                    {
                        label = "CC_R12L_Play_StoveLesson".Translate(arc.pawn.Named("OTHER")).Resolve(),
                        teacher = PlayWho.A, student = PlayWho.B, skill = SkillDefOf.Cooking, hours = new IntRange(8, 18), duration = new FloatRange(2f, 3f)
                    }.Apply(ctx);
                }
                else if (arc.stage == 1)
                {
                    var recipe = R12LLives.PlainMeal(map, pupil, out var bench);
                    int meals = R12LMath.SupperMeals(map.mapPawns.FreeColonistsSpawnedCount);
                    if (recipe == null || R12LLives.Bill(bench, recipe, meals, pupil) == null) return;
                    arc.key = recipe.defName;
                    arc.tag = R12LMath.Pair((int)(pupil.records?.GetValue(RecordDefOf.MealsCooked) ?? 0f), meals);
                    R12LLives.Message(map, "CC_R12L_SupperBill".Translate(pupil.Named("PAWN"), arc.pawn.Named("OTHER"), meals.Named("COUNT"), recipe.ProducedThingDef.label.Named("MEAL")).Resolve(),
                        new LookTargets(bench));
                }
                else if (arc.stage == 2)
                {
                    var ctx = new DilemmaContext { map = map, a = pupil, b = arc.pawn };
                    new DilemmaEffect_Feast { label = "CC_R12L_Play_Supper".Translate(pupil.Named("OTHER")).Resolve(), organizer = PlayWho.A, hours = new IntRange(17, 21) }.Apply(ctx);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: handing over the kitchen", e);
            }
        }

        /// <summary>Stage 2: the younger has cooked the supper (their own record of meals grown by half of it at least).</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.stage != 2 || arc.other?.records == null || !R12LMath.ReadPair(arc.tag, out int before, out int meals)) return false;
            return R12LMath.SupperCooked(arc.other.records.GetValue(RecordDefOf.MealsCooked), before, meals);
        }
    }

    /// <summary>
    /// The winter carving (Rimfolk_R12L_Arc_Carving): in winter (any time on land with no seasons), an artist of the colony's
    /// and someone with little art who can learn it (a teen first). They talk; the artist sets to a small piece at the bench (a
    /// bill first on the bench, for them, in the cheapest stuff in store) and the younger watches at their side (a lesson of the
    /// play-out engine); once the piece is made, or the younger has learned enough by watching, the artist goes on teaching them
    /// (a mentorship), and the two keep the evenings as a memory. The tag keeps the newest thing before the piece.
    /// </summary>
    public class R12LArcWorker_Carving : ArcWorker
    {
        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, R9PLives.Art)) return null;
            if (!R12LMath.CarvingSeason(Round4Lives.Winter(map), R12LLives.NoSeasons(map))) return null;
            var art = ArcUtil.Skill(p, SkillDefOf.Artistic);
            if (art == null || art.TotallyDisabled || !R12LMath.Carver(art.Level, People.Passionate(art)) || R12LLives.SmallArt(map, p, out _, out _) == null) return null;
            var pupil = home.Where(o => o != p && o.Map == map && Round4Lives.Grown(o) && !(ArcUtil.Skill(o, SkillDefOf.Artistic)?.TotallyDisabled ?? true)
                                        && R12LMath.CarvingPupil(art.Level, ArcUtil.Level(o, SkillDefOf.Artistic), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p), Round4Lives.Rivals(p, o)))
                .OrderByDescending(o => R12LMath.PupilOrder(R12LLives.Teen(o), R12LLives.Age(o), ArcUtil.Level(o, SkillDefOf.Artistic))).FirstOrDefault();
            return pupil == null ? null : new ArcCandidate { other = pupil, skill = SkillDefOf.Artistic, weight = People.Passionate(art) ? 1.2f : 1f };
        }

        /// <summary>After the talk: the piece set first on the bench for the artist, and the younger at their side.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage != 0) return;
            var map = arc.pawn?.MapHeld;
            if (map == null || arc.other == null) return;
            try
            {
                var recipe = R12LLives.SmallArt(map, arc.pawn, out var bench, out var stuff);
                arc.tag = R12LLives.Newest(map).ToString();
                arc.name = "CC_R12L_PieceWord".Translate().Resolve();
                if (recipe != null && R12LLives.Bill(bench, recipe, 1, arc.pawn, stuff) != null)
                {
                    arc.name = recipe.ProducedThingDef.label;
                    R12LLives.Message(map, "CC_R12L_CarvingBill".Translate(arc.pawn.Named("PAWN"), arc.other.Named("OTHER"), recipe.ProducedThingDef.label.Named("THING"), stuff.label.Named("STUFF")).Resolve(),
                        new LookTargets(bench));
                }
                var ctx = new DilemmaContext { map = map, a = arc.pawn, b = arc.other, skill = SkillDefOf.Artistic };
                new DilemmaEffect_Lesson
                {
                    label = "CC_R12L_Play_CarvingLesson".Translate(arc.pawn.Named("OTHER")).Resolve(),
                    teacher = PlayWho.A, student = PlayWho.B, skill = SkillDefOf.Artistic, hours = new IntRange(10, 20), duration = new FloatRange(2f, 3f)
                }.Apply(ctx);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: the winter carving", e);
            }
        }

        /// <summary>
        /// Stage 1: the artist's piece made since (their name on it), set down with Quiet Wonders' dust; the lines that tell of the
        /// piece are tagged [made] (watched enough instead, the lines tell of the lessons only).
        /// </summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.stage != 1 || !int.TryParse(arc.tag ?? "", out int since)) return false;
            var piece = R12LLives.PieceSince(arc.pawn?.MapHeld, arc.pawn, since);
            if (piece == null) return false;
            R9PLives.SetDown(piece);
            arc.tag = "made";
            return true;
        }
    }

    // =====================================================================================================
    // Wishes
    // =====================================================================================================

    /// <summary>
    /// Taught to fight (Rimfolk_R12L_Wish_Taught): a teen of the colony's who can fight asks the colony's best up close for a
    /// bout and to be taught. Promised, the round 9 bout's own way (an evening bout in the open, pulled blows, one in twenty-five
    /// landing for real through the shared harm budget); met, the fighter takes them on to teach (a mentorship) and the teen
    /// thinks well of them. other: the fighter.
    /// </summary>
    public class R12LWishWorker_Taught : R9PWishWorker_Bout
    {
        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.AtHome(pawn) || !R12LLives.Teen(pawn) || !R12LLives.CanFight(pawn)) yield break;
            int mine = ArcUtil.Level(pawn, SkillDefOf.Melee);
            var fighter = map.mapPawns.FreeColonistsSpawned
                .Where(o => o != pawn && Round4Lives.Grown(o) && !R12LLives.Teen(o) && R12LLives.CanFight(o) && !R12LLives.AskedAbout(o)
                            && R12LMath.TaughtPair(mine, ArcUtil.Level(o, SkillDefOf.Melee), ArcUtil.Opinion(pawn, o), ArcUtil.Opinion(o, pawn), Round4Lives.Rivals(pawn, o)))
                .OrderByDescending(o => ArcUtil.Level(o, SkillDefOf.Melee)).FirstOrDefault();
            if (fighter == null) yield break;
            var c = Candidate(People.Passionate(ArcUtil.Skill(pawn, SkillDefOf.Melee)) ? 1.2f : 0.9f, "CC_R12L_Reason_Taught".Translate(pawn.Named("PAWN"), fighter.Named("OTHER")).Resolve());
            c.other = fighter;
            c.targetValue = -1f;
            yield return c;
        }

        /// <summary>The fighter takes the teen on to teach, and the teen thinks well of them.</summary>
        public override void OnMet(Wish w)
        {
            var teen = w.Beneficiary;
            var fighter = w.other;
            if (teen == null || fighter == null || fighter.Dead) return;
            try
            {
                // together: met once the two have had their bout side by side (the round 9 bout's own wait).
                CouncilGameComponent.Instance?.social?.StartMentorship(fighter, teen, SkillDefOf.Melee);
                CouncilGameComponent.GiveThought(teen, R12LLives.Thought("Rimfolk_R12L_TaughtBy"), fighter);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: taught to fight", e);
            }
        }
    }

    /// <summary>
    /// Out with the hunter (Rimfolk_R12L_Wish_HuntAlong): a teen of the colony's who doesn't hunt yet and could, and a hunter of
    /// the colony's. Promised, one head of safe game near the colony is marked for the game's own hunting and the teen goes out at
    /// the hunter's side for a few hours (a lesson of the play-out engine); with answers not played out, the game is marked and the
    /// hunter shows them there and then. Met when it took place; the teen thinks well of the hunter. other: the hunter.
    /// </summary>
    public class R12LWishWorker_HuntAlong : R4LWishWorker_Visit
    {
        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.AtHome(pawn) || !R12LLives.Teen(pawn) || !R12LLives.CanFight(pawn)) yield break;
            if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hunting) || R9PLives.Does(pawn, WorkTypeDefOf.Hunting) || (ArcUtil.Skill(pawn, SkillDefOf.Shooting)?.TotallyDisabled ?? true)) yield break;
            int mine = ArcUtil.Level(pawn, SkillDefOf.Shooting);
            var hunter = map.mapPawns.FreeColonistsSpawned
                .Where(o => o != pawn && Round4Lives.Grown(o) && R9PLives.Does(o, WorkTypeDefOf.Hunting) && PlayHunt.CanHunt(o) && !R12LLives.AskedAbout(o)
                            && R12LMath.HuntAlongPair(mine, ArcUtil.Level(o, SkillDefOf.Shooting), ArcUtil.Opinion(pawn, o), ArcUtil.Opinion(o, pawn)))
                .OrderByDescending(o => ArcUtil.Level(o, SkillDefOf.Shooting)).FirstOrDefault();
            if (hunter == null || R12LLives.Game(map) == null) yield break;
            var c = Candidate(People.Passionate(ArcUtil.Skill(pawn, SkillDefOf.Shooting)) ? 1.2f : 0.9f, "CC_R12L_Reason_HuntAlong".Translate(pawn.Named("PAWN"), hunter.Named("OTHER")).Resolve());
            c.other = hunter;
            yield return c;
        }

        public override bool StillValid(Wish w) => w.other != null && !w.other.Dead && w.other.IsColonist && w.Beneficiary?.MapHeld != null;

        public override LookTargets LookAt(Wish w) => w.other != null && w.other.Spawned ? new LookTargets(w.other) : base.LookAt(w);

        protected override string PromiseKey => "CC_R12L_Promise_HuntAlong";

        private static void MarkGame(Map map)
        {
            var game = R12LLives.Game(map);
            if (game != null) map.designationManager.AddDesignation(new Designation(game, DesignationDefOf.Hunt));
        }

        protected override PlayOut Plan(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) return null;
            var ctx = new DilemmaContext { map = map, a = w.Beneficiary, b = w.other, skill = SkillDefOf.Shooting };
            var play = new DilemmaEffect_Lesson
            {
                label = "CC_R12L_Play_HuntAlong".Translate(w.other.Named("OTHER")).Resolve(),
                teacher = PlayWho.B, student = PlayWho.A, skill = SkillDefOf.Shooting, xpPerHour = R12LMath.HuntAlongXpPerHour,
                hours = new IntRange(7, 16), duration = new FloatRange(2.5f, 3.5f)
            }.Begin(ctx);
            if (play != null) MarkGame(map);
            return play;
        }

        protected override string Instead(Wish w)
        {
            MarkGame(w.Beneficiary?.MapHeld);
            ArcUtil.Skill(w.Beneficiary, SkillDefOf.Shooting)?.Learn(300f, true);
            w.baseline = 1f;
            return "CC_R12L_Promise_HuntAlongOwn";
        }

        public override void OnMet(Wish w)
        {
            if (w.Beneficiary == null || w.other == null || w.other.Dead) return;
            // together: met once the hours the lesson brought the teen out to the hunter's side have taken place.
            CouncilGameComponent.GiveThought(w.Beneficiary, R12LLives.Thought("Rimfolk_R12L_HuntedWith"), w.other);
        }
    }

    /// <summary>
    /// Stone worth carving (Rimfolk_R12L_Wish_FineStone): an artist of the colony's, and a vein near the colony of stone or ore
    /// that makes a finer piece than plain rock (the game's jade, gold, silver or marble, a mod's stones and metals: by the stuff's
    /// own beauty), and someone at home who mines. Promised (or done by themselves), the vein is marked for the game's own mining. Met when two in three of its
    /// cells are dug out. subjectKey: the cells; subjectLabel and thingDef: the rock.
    /// </summary>
    public class R12LWishWorker_FineStone : WishWorker
    {
        private static List<IntVec3> Cells(Wish w) => R12LLives.Cells(w.subjectKey);

        private static int Dug(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return map == null ? 0 : Cells(w).Count(c => c.InBounds(map) && c.GetEdifice(map)?.def != w.thingDef);
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R9PLives.Does(pawn, R12LLives.Art)) yield break;
            var art = ArcUtil.Skill(pawn, SkillDefOf.Artistic);
            if (art == null || art.TotallyDisabled || !R12LMath.FineArtist(art.Level, People.Passionate(art)) || !ArtBenches.Of(map).Any()) yield break;
            // Someone at home who mines, to dig it out (the best of them makes it likelier to be asked for).
            var miner = map.mapPawns.FreeColonistsSpawned.Where(o => R9PLives.Does(o, WorkTypeDefOf.Mining)).OrderByDescending(o => ArcUtil.Level(o, SkillDefOf.Mining)).FirstOrDefault();
            if (miner == null) yield break;
            var vein = R12LLives.FineVein(map, pawn, out var rock);
            var stuff = R12LLives.MinedStuff(rock);
            if (rock == null || stuff == null || vein.Count < R12LMath.FineMinCells) yield break;
            var c = Candidate((People.Passionate(art) ? 1.2f : 0.9f) * (ArcUtil.Level(miner, SkillDefOf.Mining) >= 6 ? 1.1f : 1f),
                "CC_R12L_Reason_FineStone".Translate(pawn.Named("PAWN"), rock.label.Named("STONE")).Resolve());
            c.thingDef = rock;
            c.subjectLabel = rock.label;
            c.subjectKey = R12LLives.Encode(vein);
            c.targetValue = vein.Count;
            yield return c;
        }

        public override bool IsFulfilled(Wish w) => R12LMath.FineDug(Dug(w), Cells(w).Count);

        public override bool StillValid(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var cells = Cells(w);
            return map != null && cells.Count > 0 && w.thingDef != null && (w.promised || cells.Count(c => c.InBounds(map) && c.GetEdifice(map)?.def == w.thingDef) * 2 >= cells.Count);
        }

        public override float Progress(Wish w) => Cells(w).Count == 0 ? -1f : Dug(w) / (float)Cells(w).Count;

        public override string ProgressText(Wish w) => "CC_R12L_Wish_FineStone_Progress".Translate(Dug(w), Cells(w).Count).Resolve();

        public override LookTargets LookAt(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var c = Cells(w).FirstOrDefault();
            return map != null && c.IsValid && c.InBounds(map) ? new LookTargets(new TargetInfo(c, map)) : base.LookAt(w);
        }

        private static bool Mark(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) return false;
            var cells = Cells(w);
            int marked = R12LLives.MarkMining(map, cells);
            if (marked > 0 && cells.Count > 0) R11PLives.Dust(map, cells[0]);
            return marked > 0;
        }

        public override string OnPromised(Wish w) => Mark(w) ? "CC_R12L_Promise_FineStone" : null;

        public override string TrySelfHelp(Wish w) => Mark(w) ? "CC_R12L_SelfHelp_FineStone" : null;
    }

    /// <summary>
    /// A seat by the water (Rimfolk_R12L_Wish_WaterSeat): an old one of the colony's, water near the colony (the sea, a lake, a
    /// river, a mod's water) and no seat by it. Promised (or done by themselves), a seat the colony can build (a bench first, the
    /// round 11 seat's own choice) is marked on the bank facing the water, for the colony's builders. Met once it stands; the
    /// seat stays. subjectKey: the cell and its facing; thingDef: the seat; subjectLabel: the water.
    /// </summary>
    public class R12LWishWorker_WaterSeat : WishWorker
    {
        private static bool Read(Wish w, out IntVec3 cell, out Rot4 rot)
        {
            cell = IntVec3.Invalid;
            rot = Rot4.South;
            var parts = (w?.subjectKey ?? "").Split('|');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int z) || !int.TryParse(parts[2], out int r)) return false;
            cell = new IntVec3(x, 0, z);
            rot = new Rot4(Math.Max(0, Math.Min(3, r)));
            return true;
        }

        private static Thing At(Wish w, bool built)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null || w.thingDef == null || !Read(w, out var cell, out _) || !cell.InBounds(map)) return null;
            foreach (var t in cell.GetThingList(map))
            {
                if (t.def == w.thingDef && t.Faction == Faction.OfPlayer) return t;
                if (!built && (t is Blueprint || t is Frame) && t.def.entityDefToBuild == w.thingDef) return t;
            }
            return null;
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R12LLives.Old(pawn)) yield break;
            var seat = R11PLives.Seat(map);
            if (seat == null) yield break;
            var cell = R12LLives.WaterSeatCell(map, pawn, seat, Round3Map.Stuff(map, seat), out var rot, out var water);
            if (!cell.IsValid) yield break;
            string word = R12LLives.WaterWord(map, water);
            var c = Candidate(0.9f, "CC_R12L_Reason_WaterSeat".Translate(pawn.Named("PAWN"), word.Named("WATER")).Resolve());
            c.thingDef = seat;
            c.subjectLabel = word;
            c.subjectKey = cell.x + "|" + cell.z + "|" + rot.AsInt;
            yield return c;
        }

        public override bool IsFulfilled(Wish w) => At(w, true) != null;

        public override bool StillValid(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null || !Read(w, out var cell, out _) || !cell.InBounds(map)) return false;
            return At(w, false) != null || (cell.Standable(map) && cell.GetEdifice(map) == null);
        }

        public override LookTargets LookAt(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return map != null && Read(w, out var cell, out _) && cell.InBounds(map) ? new LookTargets(new TargetInfo(cell, map)) : base.LookAt(w);
        }

        private static bool Place(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null || w.thingDef == null || !Read(w, out var cell, out var rot)) return false;
            if (At(w, false) != null) return true;
            try
            {
                var stuff = Round3Map.Stuff(map, w.thingDef);
                if (!GenConstruct.CanPlaceBlueprintAt(w.thingDef, cell, rot, map, false, null, null, stuff).Accepted)
                {
                    // Something stands there now: the next bank by the water, if there is one.
                    cell = R12LLives.WaterSeatCell(map, w.Beneficiary, w.thingDef, stuff, out rot, out _);
                    if (!cell.IsValid) return false;
                    w.subjectKey = cell.x + "|" + cell.z + "|" + rot.AsInt;
                }
                GenConstruct.PlaceBlueprintForBuild(w.thingDef, cell, map, rot, Faction.OfPlayer, stuff);
                R11PLives.Dust(map, cell);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: a seat by the water", e);
                return false;
            }
        }

        public override string OnPromised(Wish w) => Place(w) ? "CC_R12L_Promise_WaterSeat" : null;

        public override string TrySelfHelp(Wish w) => Place(w) ? "CC_R12L_SelfHelp_WaterSeat" : null;

        /// <summary>Met: Quiet Wonders' dust where the seat stands.</summary>
        public override void OnMet(Wish w) => R9PLives.SetDown(At(w, true));

        /// <summary>Kept: the seat stands by the water.</summary>
        public override KeptCheck Holds(Wish w) => At(w, true) != null ? KeptCheck.Holds : KeptCheck.Gone;
    }

    /// <summary>
    /// Out after game once more (Rimfolk_R12L_Wish_OnceMore): an old one of the colony's who could shoot (or hunted much before),
    /// doesn't hunt now and has something to hunt with, and safe game near the colony. Promised, a hunting party of the play-out
    /// engine with them first and one more of the colony's hunters (the game's own hunting, by its own rules; a head that can turn
    /// on its hunters only through the shared harm budget, named when it is marked); with answers not played out, a head is marked
    /// and they go out after it by the game's own work. Met when it took place.
    /// </summary>
    public class R12LWishWorker_OnceMore : R4LWishWorker_Visit
    {
        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R12LLives.Old(pawn) || !R12LLives.CanFight(pawn) || !PlayHunt.CanHunt(pawn)) yield break;
            if (!R12LMath.OnceMore(R12LLives.Age(pawn), ArcUtil.Level(pawn, SkillDefOf.Shooting), pawn.records?.GetValue(RecordDefOf.KillsAnimals) ?? 0f, R9PLives.Does(pawn, WorkTypeDefOf.Hunting))) yield break;
            if (R12LLives.Game(map) == null) yield break;
            yield return Candidate(0.9f, "CC_R12L_Reason_OnceMore".Translate(pawn.Named("PAWN")).Resolve());
        }

        public override bool StillValid(Wish w) => w.Beneficiary?.MapHeld != null && PlayHunt.CanHunt(w.Beneficiary);

        protected override string PromiseKey => "CC_R12L_Promise_OnceMore";

        protected override PlayOut Plan(Wish w)
        {
            var ctx = new DilemmaContext { map = w.Beneficiary?.MapHeld, a = w.Beneficiary };
            return new DilemmaEffect_HuntParty
            {
                label = "CC_R12L_Play_OnceMore".Translate(w.Beneficiary.Named("OTHER")).Resolve(),
                who = PlayWho.A, count = 2, animals = 1, mark = true, hours = new IntRange(6, 16), duration = new FloatRange(3f, 4f)
            }.Begin(ctx);
        }

        protected override string Instead(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var game = R12LLives.Game(map);
            if (game != null) map.designationManager.AddDesignation(new Designation(game, DesignationDefOf.Hunt));
            w.baseline = 1f;
            return "CC_R12L_Promise_OnceMoreOwn";
        }
    }

    /// <summary>
    /// Practice blades (Rimfolk_R12L_Wish_Blades): an old fighter of the colony's (fifty or more, Melee 6) who sees people who
    /// can fight going about with nothing in hand, and fewer spare blades in the stores than them. Promised (or done by
    /// themselves), a bill for one or two of the cheapest melee weapon the colony's benches make now (of the game's or a mod's, in
    /// the cheapest stuff in store), first on the bench. Met once that many more of them are in the colony; then the elder shows one
    /// of those with nothing to hold how to hold one (a lesson of the play-out engine). thingDef: the weapon;
    /// subjectKey: the recipe; targetValue: how many; baseline: how many there were.
    /// </summary>
    public class R12LWishWorker_Blades : WishWorker
    {
        private static int Unarmed(Map map) =>
            map.mapPawns.FreeColonistsSpawned.Count(p => !p.IsQuestLodger() && !p.DevelopmentalStage.Juvenile() && R12LLives.CanFight(p) && R12LLives.Unarmed(p));

        private static int Count(Map map, ThingDef d)
        {
            if (map == null || d == null) return 0;
            return map.listerThings.ThingsOfDef(d).Count + map.mapPawns.FreeColonistsSpawned.Count(p => p.equipment?.Primary?.def == d);
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R12LLives.Old(pawn) || !R12LLives.CanFight(pawn)) yield break;
            if (!R12LMath.BladesOld(R12LLives.Age(pawn), ArcUtil.Level(pawn, SkillDefOf.Melee))) yield break;
            int wanted = R12LMath.BladesWanted(Unarmed(map), R12LLives.SpareBlades(map).Count());
            if (wanted <= 0) yield break;
            var recipe = R12LLives.BladeRecipe(map, out _, out _);
            var blade = recipe?.ProducedThingDef;
            if (blade == null) yield break;
            var c = Candidate(0.9f, "CC_R12L_Reason_Blades".Translate(pawn.Named("PAWN"), wanted.Named("COUNT")).Resolve());
            c.thingDef = blade;
            c.subjectKey = recipe.defName;
            c.targetValue = wanted;
            c.baseline = Count(map, blade);
            yield return c;
        }

        public override bool IsFulfilled(Wish w) => Count(w.Beneficiary?.MapHeld, w.thingDef) >= w.baseline + w.targetValue;

        public override bool StillValid(Wish w) => w.thingDef != null && w.Beneficiary?.MapHeld != null;

        public override float Progress(Wish w) => w.targetValue <= 0f ? -1f : Mathf.Clamp01((Count(w.Beneficiary?.MapHeld, w.thingDef) - w.baseline) / w.targetValue);

        public override string ProgressText(Wish w) =>
            "CC_R12L_Wish_Blades_Progress".Translate(Mathf.Max(0, Count(w.Beneficiary?.MapHeld, w.thingDef) - (int)w.baseline), (int)w.targetValue).Resolve();

        private static bool Order(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) return false;
            try
            {
                var best = R12LLives.BladeRecipe(map, out var bench, out var stuff);
                if (best?.ProducedThingDef == null || bench == null) return false;
                if (best.ProducedThingDef != w.thingDef)
                {
                    // The stuff or the benches changed since it was asked: the cheapest blade now, counted from now.
                    w.subjectKey = best.defName;
                    w.thingDef = best.ProducedThingDef;
                    w.baseline = Count(map, w.thingDef);
                }
                return R12LLives.Bill(bench, best, Mathf.Max(1, (int)w.targetValue), null, stuff) != null;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: practice blades", e);
                return false;
            }
        }

        public override string OnPromised(Wish w) => Order(w) ? "CC_R12L_Promise_Blades" : null;

        public override string TrySelfHelp(Wish w) => Order(w) ? "CC_R12L_SelfHelp_Blades" : null;

        /// <summary>Met: the elder shows one of those with nothing to hold (a teen first) how to hold a blade, a lesson of the play-out engine.</summary>
        public override void OnMet(Wish w)
        {
            var old = w.Beneficiary;
            var map = old?.MapHeld;
            if (map == null) return;
            try
            {
                var pupil = map.mapPawns.FreeColonistsSpawned
                    .Where(p => p != old && !p.IsQuestLodger() && !p.DevelopmentalStage.Juvenile() && R12LLives.CanFight(p) && R12LLives.Unarmed(p))
                    .OrderByDescending(p => R12LMath.PupilOrder(R12LLives.Teen(p), R12LLives.Age(p), ArcUtil.Level(p, SkillDefOf.Melee))).FirstOrDefault();
                if (pupil == null) return;
                new DilemmaEffect_Lesson
                {
                    label = "CC_R12L_Play_BladesLesson".Translate(old.Named("OTHER")).Resolve(),
                    teacher = PlayWho.B, student = PlayWho.A, skill = SkillDefOf.Melee, hours = new IntRange(16, 21), duration = new FloatRange(1.5f, 2f)
                }.Apply(new DilemmaContext { map = map, a = pupil, b = old, skill = SkillDefOf.Melee });
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: the new blades shown", e);
            }
        }
    }

    // =====================================================================================================
    // A life goal's worker
    // =====================================================================================================

    /// <summary>
    /// Keep my hand in (Rimfolk_R12L_Asp_HandIn): the skill worker, for an old one who can fight and is good at it already
    /// (Melee 6 or more): reached, it marks the skill (GoalRewardMath.SkillFor), so it never slips with the years.
    /// </summary>
    public class R12LAspWorker_HandIn : AspirationWorker_Skill
    {
        public override bool CanHave(Pawn p) => base.CanHave(p) && R12LLives.CanFight(p) && R12LMath.BladesOld(R12LLives.Age(p), ArcUtil.Level(p, SkillDefOf.Melee));
    }

    // =====================================================================================================
    // The ambitions' goals and effect
    // =====================================================================================================

    /// <summary>
    /// Everyone who can fight at <see cref="level"/> or more in <see cref="skill"/> (fighting up close): a floor, not a depth;
    /// the teens with the grown. Only with three such people at least and someone below it.
    /// </summary>
    public class R12LGoal_SkillFloor : AmbitionGoal
    {
        public SkillDef skill;
        public int level = R12LMath.FloorLevel;

        private List<SkillRecord> Able(Map map) =>
            MapFacts.ResidentsOf(map).Where(p => !p.DevelopmentalStage.Juvenile() && !p.WorkTagIsDisabled(WorkTags.Violent))
                .Select(p => p.skills?.GetSkill(skill)).Where(r => r != null && !r.TotallyDisabled).ToList();

        public override bool Possible(Map map)
        {
            if (skill == null || map == null) return false;
            var able = Able(map);
            return R12LMath.FloorPossible(able.Count, able.Count(r => r.Level < level));
        }

        public override float Progress(Map map, float baseline)
        {
            var able = Able(map);
            return able.Count == 0 ? 0f : Ratio(able.Count(r => r.Level >= level), able.Count);
        }

        public override string Describe(Map map, float baseline)
        {
            var able = Able(map);
            return "CC_R12L_Goal_Floor".Translate(skill?.label ?? "?", level, able.Count(r => r.Level >= level), able.Count);
        }
    }

    /// <summary>
    /// <see cref="count"/> pieces of art made of the land's own stone (the blocks of the rocks of the colony's tile, a mod's
    /// rocks too) while the project runs. Only with a bench that makes art.
    /// </summary>
    public class R12LGoal_LandStoneArt : AmbitionGoal
    {
        public int count = 2;

        public static HashSet<ThingDef> LandStones(Map map)
        {
            var set = new HashSet<ThingDef>();
            try
            {
                if (map != null)
                    foreach (var rock in Find.World.NaturalRockTypesIn(map.Tile))
                    {
                        var s = R12LLives.MinedStuff(rock);
                        if (s != null) set.Add(s);
                    }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: the land's stone", e);
            }
            return set;
        }

        private static IEnumerable<Thing> Pieces(Map map)
        {
            var stones = LandStones(map);
            if (stones.Count == 0) yield break;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing)))
            {
                var inner = (t as MinifiedThing)?.InnerThing ?? t;
                if (inner?.def != null && inner.def.IsArt && inner.Stuff != null && stones.Contains(inner.Stuff)) yield return t;
            }
        }

        public override bool Possible(Map map) => map != null && ArtBenches.Of(map).Any() && LandStones(map).Count > 0;

        public override float Baseline(Map map) => Pieces(map).Count();

        public override float Progress(Map map, float baseline) => Ratio(Pieces(map).Count() - baseline, count);

        public override string Describe(Map map, float baseline) =>
            "CC_R12L_Goal_LandStone".Translate(count, Mathf.Max(0, Pieces(map).Count() - (int)baseline), string.Join(", ", LandStones(map).Select(s => s.label)));

        public override Thing Showpiece(Map map) => Pieces(map).OrderByDescending(t => t.thingIDNumber).FirstOrDefault();
    }

    /// <summary>
    /// The land's own larder: meat of <see cref="kinds"/> kinds of the land's own game (the wild animals the colony's land lists,
    /// BiomeAnimals) in store at once, <see cref="each"/> or more of each. Only with someone who hunts and that many kinds of it
    /// on the land now.
    /// </summary>
    public class R12LGoal_LandMeats : AmbitionGoal
    {
        public int kinds = R12LMath.LarderKinds;
        public int each = R12LMath.LarderEach;

        private static HashSet<ThingDef> Meats(Map map)
        {
            var set = new HashSet<ThingDef>();
            if (map == null) return set;
            foreach (var k in BiomeAnimals.Of(map.Biome))
            {
                var meat = k?.RaceProps?.meatDef;
                if (meat != null) set.Add(meat);
            }
            return set;
        }

        private int Have(Map map) => Meats(map).Count(m => map.resourceCounter.GetCount(m) >= each);

        public override bool Possible(Map map)
        {
            if (map == null || !map.mapPawns.FreeColonistsSpawned.Any(p => R9PLives.Does(p, WorkTypeDefOf.Hunting) && PlayHunt.CanHunt(p))) return false;
            var meats = Meats(map);
            int onLand = map.mapPawns.AllPawnsSpawned.Where(a => PlayHunt.Safe(a, map) && a.RaceProps.meatDef != null && meats.Contains(a.RaceProps.meatDef))
                .Select(a => a.RaceProps.meatDef).Distinct().Count();
            return onLand >= kinds && Have(map) < kinds;
        }

        public override float Progress(Map map, float baseline) => Ratio(Have(map), kinds);

        public override string Describe(Map map, float baseline) => "CC_R12L_Goal_LandMeats".Translate(kinds, each, Have(map));
    }

    /// <summary>
    /// A bill for food that keeps, made with meat, first on the cooking bench for the colony's best cook (the land's larder put
    /// up): the round's meat for the lean months' own choice of recipe. Nothing when the colony can make none.
    /// </summary>
    public class R12LEffect_KeepingBill : DilemmaEffect
    {
        public int batches = 2;

        public override bool ChanceEach => false;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var recipe = R12LLives.KeepingRecipe(ctx?.map, out _);
            if (recipe?.ProducedThingDef == null) return;
            sheet.Play("CC_R12L_Impact_Keeping".Translate(recipe.ProducedThingDef.label, batches).Resolve(), "CC_R12L_Impact_KeepingBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var recipe = R12LLives.KeepingRecipe(map, out var bench);
            if (recipe?.ProducedThingDef == null) return;
            try
            {
                var cook = VarietyThree.Best(VarietyThree.Grown(map), SkillDefOf.Cooking, R9PLives.Cooking);
                var bill = R12LLives.Bill(bench, recipe, batches, cook);
                if (bill == null) return;
                Narrow(bill, ctx);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12L_KeepingBill".Translate(recipe.ProducedThingDef.label.Named("FOOD")).Resolve(), new LookTargets(bench),
                    MessageTypeDefOf.PositiveEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12: food put up", e);
            }
        }

        /// <summary>What goes into the bill beyond the recipe's own (none here).</summary>
        protected virtual void Narrow(Bill_Production bill, DilemmaContext ctx)
        {
        }
    }
}
