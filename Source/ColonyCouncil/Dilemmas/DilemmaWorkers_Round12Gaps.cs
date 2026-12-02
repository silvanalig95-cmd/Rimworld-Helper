using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 12's council questions for the gaps the second review named (docs/content-round-12-gaps.md, R12G-C1 to
    // R12G-C10; Defs/DilemmaDefs/Rimfolk_Round12_CouncilGaps.xml): the neighbours, drink, prisoners and children, winter, and the
    // lands the council had few lines for. In the flavour style of the council's questions, each a trade-off the game keeps: a
    // prisoner through a lean winter let go or won over, the brewer's crop brewed or sold to a people at peace, the children's
    // winter lessons at the table or at a school desk of their own, firewood for the neighbours given or traded for grain, the
    // drink in the stores poured on a long night or sent as a cask, a sick prisoner given the colony's best or none, the children
    // kept to the home ground or taken out to learn the land, the youngest taken hunting or taught at home, a pair from the herd
    // sold or given to a people at peace, and a new field for the brewer's crop or for grain. Everything plays out with the game's
    // own work: prisoners' orders, bills, blueprints, zones, the allowed area, their people's couriers. No saved collection: one
    // context with a word. The pure rules are Happenings/Round12GapsMath.cs (R12GMath).

    /// <summary>A council question of the round: its word ({WORD}) besides the more context of the variety rounds.</summary>
    public class R12GContext : DilemmaContextMore
    {
        public string word;

        protected override void AddArgs(List<NamedArgument> args)
        {
            base.AddArgs(args);
            args.Add((word ?? "").Named("WORD"));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref word, "word");
        }
    }

    /// <summary>Shared look-ups of the round's council questions.</summary>
    public static class R12GCouncil
    {
        public static bool Winter(Map map) => map != null && R11CCouncil.Winter(map);

        /// <summary>The colony's prisoners (people, not its slaves) at home.</summary>
        public static List<Pawn> Prisoners(Map map) =>
            map?.mapPawns.PrisonersOfColonySpawned.Where(p => p != null && !p.Dead && p.RaceProps.Humanlike && p.guest != null && !p.IsSlaveOfColony).ToList() ?? new List<Pawn>();

        /// <summary>Days the stores feed everyone at home, the prisoners too.</summary>
        public static float FoodDays(Map map) =>
            map == null ? float.PositiveInfinity : R12GMath.FoodDays(map.resourceCounter.TotalHumanEdibleNutrition, map.mapPawns.FreeColonistsSpawnedCount + Prisoners(map).Count);

        /// <summary>The colony's children at home (the game's own childhood), up and about.</summary>
        public static List<Pawn> Children(Map map) =>
            MapFacts.PeopleOf(map).Where(p => p.DevelopmentalStage.Child() && !p.Downed).ToList();

        /// <summary>A people at peace with the colony that has a town and can send someone, the warmest first, not yet its ally.</summary>
        public static Faction PeacePeople(Map map) =>
            map == null ? null
                : Find.FactionManager.AllFactionsVisible.Where(f => Couriers.Usable(f) && f.HasGoodwill && f.PlayerGoodwill < 90 && Find.WorldObjects.Settlements.Any(s => s.Faction == f))
                    .OrderByDescending(f => f.PlayerGoodwill).FirstOrDefault();

        public static bool Usable(Faction f) => f != null && Couriers.Usable(f);

        // ---------------- Brewing (C2, C10) ----------------

        /// <summary>
        /// A recipe that brews: what it makes ferments into drink (the game's wort, Rim-Bees' must, Vanilla Brewing Expanded's
        /// mushes: never a food, so a mod's corn mush or a plant whose name ends in wort is not one) or is a drink itself.
        /// </summary>
        public static bool Brews(RecipeDef r)
        {
            var p = r?.ProducedThingDef;
            if (p == null) return false;
            string n = p.defName ?? "";
            bool ferments = n == "Wort" || n.EndsWith("_Wort", StringComparison.Ordinal) || n.EndsWith("Must", StringComparison.Ordinal) || n.EndsWith("Mush", StringComparison.Ordinal);
            if (ferments && !p.IsNutritionGivingIngestible) return true;
            return Drink(p);
        }

        /// <summary>Drink: a social drug whose chemical is alcohol (the game's beer, any mod's spirits).</summary>
        public static bool Drink(ThingDef d) =>
            d != null && d.IsDrug && !d.IsMedicine && d.GetCompProperties<CompProperties_Drug>()?.chemical?.defName == "Alcohol";

        /// <summary>The crop a brewing recipe takes (its first ingredient's kinds), with how much one batch takes.</summary>
        public static IEnumerable<(ThingDef crop, int per)> CropsOf(RecipeDef r)
        {
            if (r?.ingredients == null || r.ingredients.Count == 0) yield break;
            var first = r.ingredients[0];
            int per = Mathf.Max(1, Mathf.RoundToInt(first.GetBaseCount()));
            foreach (var d in first.filter.AllowedThingDefs)
                if (d != null && d.category == ThingCategory.Item && !d.IsDrug) yield return (d, per);
        }

        /// <summary>
        /// The colony's brewing at its benches: the bench, the recipe and the crop with the most in the stores; false when the
        /// colony has no bench that brews now.
        /// </summary>
        public static bool Brewing(Map map, out Building_WorkTable bench, out RecipeDef recipe, out ThingDef crop, out int per, out int stock)
        {
            bench = null;
            recipe = null;
            crop = null;
            per = 0;
            stock = 0;
            if (map == null) return false;
            bool any = false;
            float best = -1f;
            foreach (var b in map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>())
            {
                if (!b.Spawned || b.def.AllRecipes == null || !b.CurrentlyUsableForBills()) continue;
                foreach (var r in b.def.AllRecipes)
                {
                    if (r == null || !r.AvailableNow || !Brews(r)) continue;
                    foreach (var (c, p) in CropsOf(r))
                    {
                        int have = map.resourceCounter.GetCount(c);
                        // The brewer's own crop first (hops, which nobody eats), a food the colony could eat after it.
                        float score = c.IsNutritionGivingIngestible ? have * 0.25f : have;
                        if (any && score <= best) continue;
                        any = true;
                        best = score;
                        bench = b;
                        recipe = r;
                        crop = c;
                        per = p;
                        stock = have;
                    }
                }
            }
            return any;
        }

        /// <summary>The plant the colony can sow for a crop (its harvest), with the learning for it; null when none.</summary>
        public static ThingDef PlantFor(ThingDef crop) =>
            crop == null ? null
                : DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => d.plant != null && d.plant.Sowable && !d.plant.IsTree && d.plant.harvestedThingDef == crop
                                                                                  && (d.plant.sowResearchPrerequisites == null || d.plant.sowResearchPrerequisites.All(r => r.IsFinished)));

        /// <summary>The fields growing a plant now.</summary>
        public static int FieldsOf(Map map, ThingDef plant) => plant == null ? 0 : R11CCouncil.Fields(map).Count(z => z.GetPlantDefToGrow() == plant);

        // ---------------- Drink in the stores (C5, E8) ----------------

        /// <summary>The colony's drink in its stores, by kind (the most first).</summary>
        public static List<(ThingDef def, int count)> DrinkInStores(Map map, Func<ThingDef, bool> which = null)
        {
            if (map == null) return new List<(ThingDef, int)>();
            which ??= Drink;
            return map.listerThings.ThingsInGroup(ThingRequestGroup.Drug).Where(t => t.Spawned && t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer) && which(t.def))
                .GroupBy(t => t.def).Select(g => (g.Key, g.Sum(t => t.stackCount))).OrderByDescending(x => x.Item2).ToList();
        }

        // ---------------- A school desk (C3) ----------------

        public static ThingDef SchoolDesk => DefDatabase<ThingDef>.GetNamedSilentFail("SchoolDesk");

        /// <summary>A school desk of the colony's own already stands (or is marked).</summary>
        public static bool HasDesk(Map map) =>
            map != null && SchoolDesk is ThingDef d && (map.listerBuildings.allBuildingsColonist.Any(b => b.def == d)
                                                        || map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Any(t => t.def.entityDefToBuild == d && t.Faction == Faction.OfPlayer));

        /// <summary>The stuff a desk is made of: the colony's most plentiful that the desk takes.</summary>
        public static ThingDef DeskStuff(Map map, ThingDef desk)
        {
            if (desk == null || !desk.MadeFromStuff) return null;
            return GenStuff.AllowedStuffsFor(desk).Where(s => map.resourceCounter.GetCount(s) >= desk.costStuffCount).OrderByDescending(s => map.resourceCounter.GetCount(s)).FirstOrDefault();
        }

        /// <summary>
        /// The room keeps the role it has with <paramref name="building"/> placed in it, by the game's own scores (each room role's
        /// worker, with what the building would add to it), as the game gives a room the role that scores it highest. The review
        /// of the open ends: Biotech counts school desks toward a classroom, and one desk could make a dining room with a table
        /// or two a classroom, its dining room's mood gone.
        /// </summary>
        public static bool KeepsRole(Room room, ThingDef building)
        {
            var now = room?.Role;
            if (now == null || building == null) return true;
            var roles = DefDatabase<RoomRoleDef>.AllDefsListForReading;
            var scores = new List<float>(roles.Count);
            foreach (var r in roles)
            {
                float s;
                try
                {
                    s = r.Worker.GetScore(room) + r.Worker.GetScoreDeltaIfBuildingPlaced(room, building);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("a room's role with a building in it", e);
                    s = float.NaN;
                }
                scores.Add(s);
            }
            int top = ReviewOpenEndsMath.TopRole(scores);
            return top >= 0 && roles[top] == now;
        }

        /// <summary>A place for a desk in the colony's warm hall: the dining room or the rec room, one it stays (<see cref="KeepsRole"/>), against nothing in the way.</summary>
        public static IntVec3 DeskPlace(Map map, ThingDef desk, ThingDef stuff, out Rot4 rot)
        {
            rot = Rot4.South;
            if (map == null || desk == null) return IntVec3.Invalid;
            var rooms = map.regionGrid.AllRooms.Where(r => r != null && !r.PsychologicallyOutdoors && !r.IsHuge && !r.IsPrisonCell && RoomUtil.IsCommonRoom(r) && KeepsRole(r, desk))
                .OrderByDescending(r => r.CellCount).ToList();
            foreach (var room in rooms)
                foreach (var c in room.Cells.OrderBy(c => c.DistanceToSquared(room.Cells.First())))
                    foreach (var r in new[] { Rot4.South, Rot4.East, Rot4.North, Rot4.West })
                    {
                        if (!GenConstruct.CanPlaceBlueprintAt(desk, c, r, map, false, null, null, stuff).Accepted) continue;
                        if (GenAdj.OccupiedRect(c, r, desk.Size).Cells.Any(x => x.GetFirstItem(map) != null)) continue;
                        rot = r;
                        return c;
                    }
            return IntVec3.Invalid;
        }

        // ---------------- The herd (C9) ----------------

        /// <summary>The colony's own animals of one kind that could go: grown, not bonded, not anyone's companion, the most of a kind.</summary>
        public static List<Pawn> HerdOfKind(Map map)
        {
            if (map == null) return new List<Pawn>();
            return map.mapPawns.SpawnedColonyAnimals.Where(a => a != null && !a.Dead && !a.Downed && a.RaceProps.Animal && a.ageTracker.CurLifeStage?.reproductive == true
                                                                && a.relations?.GetFirstDirectRelationPawn(PawnRelationDefOf.Bond) == null && !PokeWorldLink.IsPokemon(a)
                                                                && !SacredAnimals.HeldSacred(a) && a.playerSettings?.Master == null)
                .GroupBy(a => a.def).OrderByDescending(g => g.Count()).FirstOrDefault()?.ToList() ?? new List<Pawn>();
        }

        /// <summary>A pair of them: a male and a female where there are both (so they can breed for their new people), the youngest grown first.</summary>
        public static List<Pawn> Pair(List<Pawn> herd)
        {
            if (herd == null || herd.Count < R12GMath.Pair) return new List<Pawn>();
            var byAge = herd.OrderBy(a => a.ageTracker.AgeBiologicalTicks).ToList();
            var male = byAge.FirstOrDefault(a => a.gender == Gender.Male);
            var female = byAge.FirstOrDefault(a => a.gender == Gender.Female);
            if (male != null && female != null) return new List<Pawn> { male, female };
            return byAge.Take(R12GMath.Pair).ToList();
        }

        // ---------------- The youngest's first hunt (C8) ----------------

        /// <summary>Wild game on the colony's land the hunters could take: wild, not a predator, big enough to be worth it.</summary>
        public static int Game(Map map) =>
            map?.mapPawns.AllPawnsSpawned.Count(a => a.RaceProps.Animal && a.Faction == null && !a.Downed && !a.RaceProps.predator && a.BodySize >= 0.5f
                                                     && !a.InAggroMentalState && !a.Position.Fogged(map) && !PokeWorldLink.IsPokemon(a)) ?? 0;

        /// <summary>A grown colonist carries a weapon to hunt with.</summary>
        public static bool CanHunt(Pawn p) => p?.equipment?.Primary != null && p.equipment.Primary.def.IsRangedWeapon && !p.WorkTagIsDisabled(WorkTags.Violent)
                                               && !p.WorkTypeIsDisabled(WorkTypeDefOf.Hunting);
    }

    // ===================================================================================================
    // R12G-C1. An extra mouth for the winter
    // ===================================================================================================

    /// <summary>
    /// Winter, a prisoner in the colony's cell, and the stores short enough that every mouth counts. A is the warden (the best
    /// talker), who would win the prisoner over; B the cook who counts the stores, who would let them go before the snow deepens.
    /// </summary>
    public class DilemmaWorker_R12GWinterMouth : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var prisoners = R12GCouncil.Prisoners(map);
            float days = R12GCouncil.FoodDays(map);
            if (!R12GMath.ExtraMouth(R12GCouncil.Winter(map), prisoners.Count, days)) return false;
            var x = prisoners.Where(p => !p.Downed).OrderBy(p => p.thingIDNumber).FirstOrDefault();
            if (x == null) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social, VarietyThree.Work("Warden"));
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Cooking, VarietyThree.Work("Cooking"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Cooking);
            if (a == null || b == null) return false;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, stranger = x, faction = x.Faction, count = Mathf.Max(1, Mathf.FloorToInt(days)) };
            return true;
        }
    }

    // ===================================================================================================
    // R12G-C2. The brewer's crop
    // ===================================================================================================

    /// <summary>
    /// The stores hold the brewer's crop (the game's hops, any mod's brewing crop) enough for two batches, a bench brews it, and a
    /// people at peace with a town would buy it. A is the brewer (the best cook), who wants it brewed; B the best talker, who
    /// would sell it to them.
    /// </summary>
    public class DilemmaWorker_R12GBrewersCrop : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            if (!R12GCouncil.Brewing(map, out var bench, out var recipe, out var crop, out int per, out int stock) || !R12GMath.BrewCrop(stock, per)) return false;
            var f = R12GCouncil.PeacePeople(map);
            if (f == null) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Social, null, a);
            if (a == null || b == null) return false;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, thing = crop, place = bench, recipe = recipe, faction = f, count = stock, word = recipe.ProducedThingDef.label };
            return true;
        }
    }

    /// <summary>
    /// The question's brewing recipe ordered at its bench, first in line, for as many batches as the crop in the stores makes (at
    /// most R12GMath.BatchesMax): the game's own brewing. Can't be chosen once the bench is gone.
    /// </summary>
    public class DilemmaEffect_R12GBrew : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Building_WorkTable Bench(DilemmaContext ctx) =>
            (ctx as DilemmaContextMore)?.place is Building_WorkTable b && b.Spawned && b.Map == ctx.map && b.CurrentlyUsableForBills() ? b : null;

        private static int Batches(DilemmaContext ctx)
        {
            var more = ctx as DilemmaContextMore;
            if (more?.recipe == null || ctx.thing == null || ctx.map == null) return 0;
            int per = R12GCouncil.CropsOf(more.recipe).Where(x => x.crop == ctx.thing).Select(x => x.per).FirstOrDefault();
            return R12GMath.Batches(ctx.map.resourceCounter.GetCount(ctx.thing), per);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null || (ctx as DilemmaContextMore)?.recipe == null) return null;
            if (Bench(ctx) == null) return "CC_R12G_BenchGone".Translate().Resolve();
            return Batches(ctx) == 0 ? "CC_R12G_CropGone".Translate((ctx.thing?.label ?? "").Named("CROP")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var b = Bench(ctx);
            int n = Batches(ctx);
            var more = ctx as DilemmaContextMore;
            if (b == null || n == 0 || more?.recipe == null) return;
            sheet.Play("CC_R12G_Impact_Brew".Translate(n.Named("N"), more.recipe.ProducedThingDef.label.Named("DRINK"), b.LabelNoCount.Named("BENCH"), ctx.thing.label.Named("CROP")).Resolve(),
                "CC_R12G_Impact_BrewBrief".Translate(more.recipe.ProducedThingDef.label.Named("DRINK")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var b = Bench(ctx);
            var more = ctx as DilemmaContextMore;
            int n = Batches(ctx);
            if (b == null || more?.recipe == null || n == 0) return;
            try
            {
                if (!(more.recipe.MakeNewBill() is Bill_Production bill)) return;
                bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                bill.repeatCount = n;
                VarietyThree.First(b, bill);
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R12G_BrewOrdered".Translate(n.Named("N"), more.recipe.ProducedThingDef.label.Named("DRINK"), b.LabelNoCount.Named("BENCH")).Resolve(),
                    new LookTargets(b), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: the brewing ordered", e);
            }
        }
    }

    /// <summary>
    /// Goods from the colony's stores to the question's people (their courier comes for them): sold for silver at their worth and
    /// a share more (<see cref="sell"/>), or given for goodwill. What: <see cref="what"/> "thing" (the question's {THING}),
    /// "wood", "drink" (the most plentiful drink in the stores) or "social" (the most plentiful social drug); how many: <see cref="count"/> (at most what the stores hold
    /// for "thing" up to R12GMath.SaleMax). Goodwill: <see cref="goodwill"/>, or by the goods' worth for a cask of drink.
    /// </summary>
    public class DilemmaEffect_R12GStores : DilemmaEffect
    {
        public string what = "thing";
        public int count;
        /// <summary>As many as the stores hold up to <see cref="count"/>, rather than all of it or none.</summary>
        public bool upTo;
        public bool sell;
        public int goodwill;

        public override bool ChanceEach => false;

        private ThingDef Def(DilemmaContext ctx)
        {
            switch (what)
            {
                case "wood": return ThingDefOf.WoodLog;
                case "drink": return R12GCouncil.DrinkInStores(ctx?.map).Select(x => x.def).FirstOrDefault();
                case "social": return R12GCouncil.DrinkInStores(ctx?.map, R12GEvents.Social).Select(x => x.def).FirstOrDefault();
                default: return ctx?.thing;
            }
        }

        private int Count(DilemmaContext ctx, ThingDef def)
        {
            if (ctx?.map == null || def == null) return 0;
            int have = VarietyUtil.InStores(ctx.map, def);
            if (what == "thing" || upTo) return Math.Min(have, count > 0 ? count : R12GMath.SaleMax);
            return have >= count ? count : 0;
        }

        private static Faction People(DilemmaContext ctx) => R12GCouncil.Usable(ctx?.faction) ? ctx.faction : null;

        private int Goodwill(float worth) => what == "drink" && goodwill <= 0 ? R12GMath.CaskGoodwill(worth) : goodwill;

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (People(ctx) == null) return "CC_R12G_NoPeople".Translate().Resolve();
            var def = Def(ctx);
            return def == null || Count(ctx, def) <= 0 ? "CC_R12G_NotInStores".Translate((def?.label ?? "").Named("WHAT")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var f = People(ctx);
            var def = Def(ctx);
            int n = Count(ctx, def);
            if (f == null || def == null || n <= 0) return;
            float worth = def.BaseMarketValue * n;
            sheet.Goods(-1, def, n);
            if (sell) sheet.Silver(R12GMath.SalePrice(worth));
            int gw = Goodwill(worth);
            if (gw != 0) sheet.Goodwill(f, gw);
            sheet.Play("CC_R12G_Impact_Courier".Translate(f.Name.Named("PEOPLE")).Resolve(), "CC_R12G_Impact_CourierBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var f = People(ctx);
            var def = Def(ctx);
            int n = Count(ctx, def);
            if (map == null || f == null || def == null || n <= 0) return;
            try
            {
                float worth = def.BaseMarketValue * n;
                var near = R11CCouncil.Middle(map);
                bool done = sell ? Couriers.Sell(map, def, n, R12GMath.SalePrice(worth), f, near) : Couriers.TakeFromStores(map, def, n, f);
                if (!done) return;
                int gw = Goodwill(worth);
                if (gw != 0) WorldSituationWorker.Goodwill(f, gw, GoodwillWhy.ForEffects);
                Tell.Message(NewsKind.World, Importance.Notable, map, ("CC_R12G_StoresGo_" + (sell ? "sold" : "given")).Translate(n.Named("N"), def.label.Named("WHAT"), f.Name.Named("PEOPLE")).Resolve(),
                    null, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: goods for a people at peace", e);
            }
        }
    }

    // ===================================================================================================
    // R12G-C3. The children's winter lessons
    // ===================================================================================================

    /// <summary>
    /// Winter, a child of the colony at home, and someone who knows their letters well enough to teach. A is a child; B the
    /// colony's best scholar, who would teach at the table in the evenings.
    /// </summary>
    public class DilemmaWorker_R12GWinterLessons : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var children = R12GCouncil.Children(map);
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var b = VarietyThree.Best(grown, SkillDefOf.Intellectual);
            if (b == null || !R12GMath.WinterLessons(R12GCouncil.Winter(map), children.Count, VarietyThree.Level(b, SkillDefOf.Intellectual))) return false;
            var a = children.OrderBy(c => VarietyThree.Level(c, SkillDefOf.Intellectual)).ThenBy(c => c.thingIDNumber).FirstOrDefault();
            if (a == null) return false;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, count = children.Count };
            return true;
        }

        /// <summary>[desk] when a school desk already stands.</summary>
        public override void AddTags(DilemmaContext ctx, HashSet<string> tags)
        {
            base.AddTags(ctx, tags);
            if (R12GCouncil.HasDesk(ctx?.map)) tags.Add("desk");
        }
    }

    /// <summary>
    /// A school desk (Biotech's own, where the colony's teachers give the game's own lessons) marked in the colony's dining room
    /// or rec room, of the colony's most plentiful stuff it takes. Can't be chosen without Biotech, with a desk already, or with
    /// nowhere to put it.
    /// </summary>
    public class DilemmaEffect_R12GSchoolDesk : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static bool Place(DilemmaContext ctx, out ThingDef desk, out ThingDef stuff, out IntVec3 at, out Rot4 rot)
        {
            desk = R12GCouncil.SchoolDesk;
            stuff = null;
            at = IntVec3.Invalid;
            rot = Rot4.South;
            var map = ctx?.map;
            if (map == null || desk == null || !Avail.CanBuild(desk, map) || R12GCouncil.HasDesk(map)) return false;
            stuff = R12GCouncil.DeskStuff(map, desk);
            if (desk.MadeFromStuff && stuff == null) return false;
            at = R12GCouncil.DeskPlace(map, desk, stuff, out rot);
            return at.IsValid;
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (R12GCouncil.SchoolDesk == null) return "CC_R12G_NoDeskKind".Translate().Resolve();
            if (R12GCouncil.HasDesk(ctx.map)) return "CC_R12G_DeskThere".Translate().Resolve();
            return Place(ctx, out _, out _, out _, out _) ? null : "CC_R12G_NoDeskPlace".Translate().Resolve();
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (!Place(ctx, out var desk, out var stuff, out var at, out _)) return;
            string room = at.GetRoom(ctx.map)?.GetRoomRoleLabel() ?? "";
            sheet.Play("CC_R12G_Impact_Desk".Translate(desk.label.Named("DESK"), (stuff?.label ?? "").Named("STUFF"), room.Named("ROOM")).Resolve(), "CC_R12G_Impact_DeskBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            if (!Place(ctx, out var desk, out var stuff, out var at, out var rot)) return;
            try
            {
                if (GenConstruct.PlaceBlueprintForBuild(desk, at, ctx.map, rot, Faction.OfPlayer, stuff) == null) return;
                if (QuietWondersFx.Scatter(ctx.map, "QW_BuildDust", at.ToVector3Shifted(), 2, 0.6f) == 0) FleckMaker.ThrowDustPuff(at, ctx.map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, ctx.map, "CC_R12G_DeskMarked".Translate(desk.label.Named("DESK")).Resolve(), new LookTargets(new TargetInfo(at, ctx.map)),
                    MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: a school desk", e);
            }
        }
    }

    // ===================================================================================================
    // R12G-C4. Firewood for the neighbours
    // ===================================================================================================

    /// <summary>
    /// Winter, a people at peace with a town, and the colony's woodpile big enough to spare a load. A is the best talker, who
    /// would help them; B the one who keeps the woodpile (the best at cutting and growing), who counts what the colony burns.
    /// </summary>
    public class DilemmaWorker_R12GNeighboursWood : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var f = R12GCouncil.PeacePeople(map);
            if (!R12GMath.NeighboursWood(R12GCouncil.Winter(map), f != null, map.resourceCounter.GetCount(ThingDefOf.WoodLog))) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Plants, VarietyThree.Work("PlantCutting"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Plants);
            if (a == null || b == null) return false;
            var grain = Grain();
            ctx = new R12GContext { def = def, map = map, a = a, b = b, faction = f, thing = ThingDefOf.WoodLog, other = grain, count = R12GMath.WoodLoad, word = grain?.label ?? "" };
            return true;
        }

        /// <summary>Their grain: the plainest raw food grown everywhere (corn, rice, potatoes), whichever the game has.</summary>
        public static ThingDef Grain() =>
            new[] { "RawCorn", "RawRice", "RawPotatoes" }.Select(DefDatabase<ThingDef>.GetNamedSilentFail).FirstOrDefault(d => d != null);
    }

    /// <summary>
    /// The load of wood for their grain: their courier sets down grain worth the wood (R12GMath.GrainFor) and takes the wood
    /// from the stores (Couriers.Exchange); with nobody to send, the wood goes now and the grain is set down by the gate.
    /// </summary>
    public class DilemmaEffect_R12GWoodForGrain : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static int Grain(DilemmaContext ctx, ThingDef grain) =>
            grain == null ? 0 : R12GMath.GrainFor(ThingDefOf.WoodLog.BaseMarketValue * R12GMath.WoodLoad, grain.BaseMarketValue);

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (!R12GCouncil.Usable(ctx.faction)) return "CC_R12G_NoPeople".Translate().Resolve();
            return VarietyUtil.InStores(ctx.map, ThingDefOf.WoodLog) < R12GMath.WoodLoad ? "CC_R12G_NotInStores".Translate(ThingDefOf.WoodLog.label.Named("WHAT")).Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var grain = (ctx as DilemmaContextMore)?.other;
            int g = Grain(ctx, grain);
            if (ctx?.faction == null || grain == null || g <= 0) return;
            sheet.Goods(-1, ThingDefOf.WoodLog, R12GMath.WoodLoad);
            sheet.Goods(1, grain, g);
            sheet.Goodwill(ctx.faction, R12GMath.GrainGoodwill);
            sheet.Play("CC_R12G_Impact_Courier".Translate(ctx.faction.Name.Named("PEOPLE")).Resolve(), "CC_R12G_Impact_CourierBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var grain = (ctx as DilemmaContextMore)?.other;
            int g = Grain(ctx, grain);
            if (map == null || grain == null || g <= 0 || !R12GCouncil.Usable(ctx.faction)) return;
            try
            {
                if (!Couriers.Exchange(map, null, ThingDefOf.WoodLog, R12GMath.WoodLoad, Couriers.Make(grain, g), ctx.faction))
                {
                    if (!VarietyUtil.TakeFromStores(map, ThingDefOf.WoodLog, R12GMath.WoodLoad)) return;
                    Couriers.Hand(grain, g, map, R11CCouncil.Middle(map), ctx.faction);
                }
                WorldSituationWorker.Goodwill(ctx.faction, R12GMath.GrainGoodwill, GoodwillWhy.ForEffects);
                Tell.Message(NewsKind.World, Importance.Notable, map, "CC_R12G_WoodForGrain".Translate(R12GMath.WoodLoad.Named("N"), g.Named("G"), grain.label.Named("GRAIN"), ctx.faction.Name.Named("PEOPLE")).Resolve(),
                    null, MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: wood for grain", e);
            }
        }
    }

    // ===================================================================================================
    // R12G-C5. Drink for the long nights
    // ===================================================================================================

    /// <summary>
    /// Winter, drink in the stores (the game's beer, any mod's spirits), and a people at peace with a town. A is the one who
    /// would pour it on a long evening; B the one who keeps the stores (the best cook), who would send a cask to the neighbours.
    /// </summary>
    public class DilemmaWorker_R12GLongNights : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var drink = R12GCouncil.DrinkInStores(map);
            int n = drink.Sum(x => x.count);
            var f = R12GCouncil.PeacePeople(map);
            if (f == null || !R12GMath.LongNights(R12GCouncil.Winter(map), n)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Social);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Cooking, VarietyThree.Work("Cooking"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Cooking);
            if (a == null || b == null) return false;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, faction = f, thing = drink[0].def, count = n };
            return true;
        }
    }

    // ===================================================================================================
    // R12G-C6. A fever in the cell
    // ===================================================================================================

    /// <summary>
    /// A prisoner of the colony is ill or hurt and wants tending (a disease, an infection, wounds the doctor must see to), and the
    /// colony's medicine is scarce. A is the doctor, who counts the medicine; B the warden, who would give the prisoner the best.
    /// </summary>
    public class DilemmaWorker_R12GPrisonerFever : DilemmaWorker
    {
        public static bool Ill(Pawn x) =>
            x?.health?.hediffSet != null && (x.health.HasHediffsNeedingTendByPlayer() || x.health.hediffSet.hediffs.Any(h => h.def.makesSickThought && h.Visible));

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            int medicine = LifeChecks.Medicine(map);
            var x = R12GCouncil.Prisoners(map).Where(p => R12GMath.PrisonerFever(Ill(p), medicine) && p.playerSettings != null && p.playerSettings.medCare != MedicalCareCategory.NoMeds)
                .OrderByDescending(p => p.health.hediffSet.hediffs.Count(h => h.def.makesSickThought)).ThenBy(p => p.thingIDNumber).FirstOrDefault();
            if (x == null) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Medicine, WorkTypeDefOf.Doctor);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Social, VarietyThree.Work("Warden"), a) ?? VarietyThree.Other(grown, a, SkillDefOf.Social);
            if (a == null || b == null) return false;
            var h = x.health.hediffSet.hediffs.Where(d => d.Visible && (d.def.makesSickThought || d.TendableNow())).OrderByDescending(d => d.def.makesSickThought).FirstOrDefault();
            ctx = new R12GContext { def = def, map = map, a = a, b = b, stranger = x, faction = x.Faction, count = medicine, word = h?.LabelBase ?? "" };
            return true;
        }
    }

    /// <summary>
    /// The prisoner's medical care set so the colony's medicine is kept for its own (the game's own care setting): herbs and
    /// lesser where the stores hold herbal medicine, else no medicine at all. The doctor still tends them. Stays until the player
    /// sets another.
    /// </summary>
    public class DilemmaEffect_R12GSpareMedicine : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static Pawn Prisoner(DilemmaContext ctx) => ctx?.stranger is Pawn x && !x.Dead && x.IsPrisonerOfColony && x.playerSettings != null ? x : null;

        private static MedicalCareCategory Care(Map map) =>
            map != null && DefDatabase<ThingDef>.GetNamedSilentFail("MedicineHerbal") is ThingDef herb && map.resourceCounter.GetCount(herb) > 0 ? MedicalCareCategory.HerbalOrWorse : MedicalCareCategory.NoMeds;

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Prisoner(ctx) == null ? "CC_R11C_PrisonerGone".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var x = Prisoner(ctx);
            if (x == null) return;
            sheet.Add(ImpactKind.Goods, 1, ("CC_R12G_Impact_Spare_" + Care(ctx.map)).Translate(x.LabelShort.Named("X")).Resolve(), "CC_R12G_Impact_SpareBrief".Translate().Resolve(), "medcare");
        }

        public override void Apply(DilemmaContext ctx)
        {
            var x = Prisoner(ctx);
            if (x == null) return;
            try
            {
                var care = Care(ctx.map);
                x.playerSettings.medCare = care;
                Tell.Message(NewsKind.Health, Importance.Notable, ctx.map, ("CC_R12G_Spared_" + care).Translate(x.LabelShort.Named("X")).Resolve(), new LookTargets(x), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: a prisoner's care", e);
            }
        }
    }

    // ===================================================================================================
    // R12G-C7. The children out in the wild
    // ===================================================================================================

    /// <summary>
    /// Out of winter, a child of the colony is out on the wild land, well away from the colony's middle and outside its home
    /// ground, and no allowed area keeps them in. A is that child; B the grown-up who knows the land best (plants or animals).
    /// </summary>
    public class DilemmaWorker_R12GChildrenRoaming : DilemmaWorker
    {
        public static bool Free(Pawn c) => c?.playerSettings != null && c.playerSettings.AreaRestrictionInPawnCurrentMap == null;

        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var mid = R11CCouncil.Middle(map);
            var out_ = R12GCouncil.Children(map).Where(c => Free(c) && !map.areaManager.Home[c.Position] && !c.Position.Roofed(map)).OrderByDescending(c => c.Position.DistanceTo(mid)).FirstOrDefault();
            float far = out_ == null ? 0f : out_.Position.DistanceTo(mid);
            if (!R12GMath.ChildrenRoam(R12GCouncil.Winter(map), R12GCouncil.Children(map).Count, far, out_ != null)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var b = grown.OrderByDescending(p => Math.Max(VarietyThree.Level(p, SkillDefOf.Plants), VarietyThree.Level(p, SkillDefOf.Animals))).FirstOrDefault();
            if (b == null) return false;
            var skill = VarietyThree.Level(b, SkillDefOf.Animals) > VarietyThree.Level(b, SkillDefOf.Plants) ? SkillDefOf.Animals : SkillDefOf.Plants;
            ctx = new R12GContext { def = def, map = map, a = out_, b = b, skill = skill, count = Mathf.RoundToInt(far) };
            return true;
        }
    }

    /// <summary>
    /// The colony's children kept to its home ground: their allowed area set to the home area (the game's own), so they play and
    /// wander only there. Stays until the player sets another.
    /// </summary>
    public class DilemmaEffect_R12GHomeGround : DilemmaEffect
    {
        public override bool ChanceEach => false;

        private static List<Pawn> Who(DilemmaContext ctx) => R12GCouncil.Children(ctx?.map).Where(DilemmaWorker_R12GChildrenRoaming.Free).ToList();

        public override string Unavailable(DilemmaContext ctx) => ctx?.map != null && Who(ctx).Count == 0 ? "CC_R12G_NoChildFree".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var who = Who(ctx);
            if (who.Count == 0) return;
            sheet.Play("CC_R12G_Impact_HomeGround".Translate(TextUtil.JoinAnd(who.Select(p => p.LabelShort).ToList()).Named("WHO")).Resolve(), "CC_R12G_Impact_HomeGroundBrief".Translate().Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var who = Who(ctx);
            if (map == null || who.Count == 0) return;
            try
            {
                var home = map.areaManager.Home;
                foreach (var c in who) c.playerSettings.AreaRestrictionInPawnCurrentMap = home;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12G_HomeGroundSet".Translate(TextUtil.JoinAnd(who.Select(p => p.LabelShort).ToList()).Named("WHO")).Resolve(),
                    new LookTargets(who), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: the children's home ground", e);
            }
        }
    }

    // ===================================================================================================
    // R12G-C8. The youngest's first hunt
    // ===================================================================================================

    /// <summary>
    /// One of the colony's youngest grown (13 to 17), carrying a weapon to hunt with but still a poor shot, wants to go out with
    /// the hunters; there is game on the land, and a hunter well ahead of them. A is the youngest; B that hunter.
    /// </summary>
    public class DilemmaWorker_R12GFirstHunt : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            int game = R12GCouncil.Game(map);
            foreach (var a in grown.Where(p => def.roleA.Allows(p, null) && R12GCouncil.CanHunt(p)).OrderBy(p => Flavor.HumanAge(p)))
            {
                var b = VarietyThree.Best(grown, SkillDefOf.Shooting, WorkTypeDefOf.Hunting, a);
                if (b == null || !R12GMath.FirstHunt(Flavor.HumanAge(a), VarietyThree.Level(a, SkillDefOf.Shooting), VarietyThree.Level(b, SkillDefOf.Shooting), game)) continue;
                ctx = new R12GContext { def = def, map = map, a = a, b = b, count = game };
                return true;
            }
            return false;
        }
    }

    // ===================================================================================================
    // R12G-C9. A pair for the neighbours' herd
    // ===================================================================================================

    /// <summary>
    /// Out of winter, the colony keeps six or more grown animals of one kind, and a people at peace with a town would have a pair.
    /// A is the handler (the best with animals); B the best talker.
    /// </summary>
    public class DilemmaWorker_R12GHerdPair : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            var herd = R12GCouncil.HerdOfKind(map);
            var f = R12GCouncil.PeacePeople(map);
            if (!R12GMath.HerdPair(R12GCouncil.Winter(map), f != null, herd.Count) || !Couriers.On) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Animals, WorkTypeDefOf.Handling);
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Social, null, a);
            if (a == null || b == null) return false;
            var kind = herd[0].kindDef;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, faction = f, pet = herd[0], count = herd.Count, word = kind.GetLabelPlural() };
            return true;
        }
    }

    /// <summary>
    /// A pair of the herd's kind (a male and a female where there are both) handed to the question's people: their courier comes
    /// and leads them away (Couriers.Fetch), with the price in silver set down (<see cref="sell"/>) or for goodwill by their worth.
    /// Can't be chosen once the pair or their people can't be had.
    /// </summary>
    public class DilemmaEffect_R12GHandPair : DilemmaEffect
    {
        public bool sell;

        public override bool ChanceEach => false;

        private static List<Pawn> Pair(DilemmaContext ctx)
        {
            var kind = ctx?.pet?.def;
            var herd = R12GCouncil.HerdOfKind(ctx?.map).Where(a => kind == null || a.def == kind).ToList();
            return R12GCouncil.Pair(herd);
        }

        private static float Worth(List<Pawn> pair) => pair.Sum(a => a.MarketValue);

        public override string Unavailable(DilemmaContext ctx)
        {
            if (ctx?.map == null) return null;
            if (!R12GCouncil.Usable(ctx.faction) || !Couriers.CanSend(ctx.map, ctx.faction)) return "CC_R12G_NoPeople".Translate().Resolve();
            return Pair(ctx).Count < R12GMath.Pair ? "CC_R12G_NoPair".Translate().Resolve() : null;
        }

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var pair = Pair(ctx);
            if (pair.Count < R12GMath.Pair || ctx.faction == null) return;
            float worth = Worth(pair);
            sheet.Add(ImpactKind.Goods, -1, "CC_R12G_Impact_Pair".Translate(TextUtil.JoinAnd(pair.Select(a => a.LabelShort).ToList()).Named("PAIR"), ctx.faction.Name.Named("PEOPLE")).Resolve(),
                "CC_R12G_Impact_PairBrief".Translate().Resolve(), "pair");
            if (sell) sheet.Silver(Mathf.RoundToInt(worth));
            else sheet.Goodwill(ctx.faction, R12GMath.PairGoodwill(worth));
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var pair = Pair(ctx);
            if (map == null || pair.Count < R12GMath.Pair || !R12GCouncil.Usable(ctx.faction)) return;
            try
            {
                float worth = Worth(pair);
                var near = R11CCouncil.Middle(map);
                int sent = 0;
                for (int i = 0; i < pair.Count; i++)
                {
                    // The price comes with the first; the second follows the same courier's people.
                    var pay = sell && i == 0 ? Couriers.Make(ThingDefOf.Silver, Mathf.RoundToInt(worth)) : null;
                    if (Couriers.Fetch(map, pair[i], ctx.faction, pay, near, false)) sent++;
                }
                if (sent == 0) return;
                if (!sell) WorldSituationWorker.Goodwill(ctx.faction, R12GMath.PairGoodwill(worth), GoodwillWhy.ForEffects);
                Tell.Message(NewsKind.World, Importance.Notable, map, ("CC_R12G_PairGoes_" + (sell ? "sold" : "given")).Translate(TextUtil.JoinAnd(pair.Select(a => a.LabelShort).ToList()).Named("PAIR"),
                    ctx.faction.Name.Named("PEOPLE")).Resolve(), new LookTargets(pair), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: a pair for the neighbours", e);
            }
        }
    }

    // ===================================================================================================
    // R12G-C10. Hops or grain
    // ===================================================================================================

    /// <summary>
    /// Out of winter, the colony brews at a bench but grows none of the crop for it, and there is open ground beside its fields
    /// for a new one. A is the brewer (the best cook), who wants the brewer's crop; B the best grower, who wants grain.
    /// </summary>
    public class DilemmaWorker_R12GHopsOrGrain : DilemmaWorker
    {
        public override bool TryCast(Map map, out DilemmaContext ctx)
        {
            ctx = null;
            if (!CanHappenNow(map)) return false;
            if (!R12GCouncil.Brewing(map, out var bench, out var recipe, out var crop, out _, out _)) return false;
            var plant = R12GCouncil.PlantFor(crop);
            var main = R11CCouncil.MainCrop(map);
            if (plant == null || main == null || R11CCouncil.Fields(map).Count == 0) return false;
            int ground = R11CCouncil.NearGround(map, R12GMath.FieldMax).Count;
            if (!R12GMath.HopsOrGrain(R12GCouncil.Winter(map), true, R12GCouncil.FieldsOf(map, plant), ground)) return false;
            var grown = VarietyThree.Grown(map);
            if (grown.Count < def.minColonists) return false;
            var a = VarietyThree.Best(grown.Where(p => def.roleA.Allows(p, null)), SkillDefOf.Cooking, VarietyThree.Work("Cooking"));
            var b = a == null ? null : VarietyThree.Best(grown, SkillDefOf.Plants, WorkTypeDefOf.Growing, a) ?? VarietyThree.Other(grown, a, SkillDefOf.Plants);
            if (a == null || b == null) return false;
            ctx = new R12GContext { def = def, map = map, a = a, b = b, thing = plant, other = main, place = bench, recipe = recipe, word = recipe.ProducedThingDef.label };
            return true;
        }
    }

    /// <summary>
    /// A new field beside the colony's fields (the game's own growing zone, up to R12GMath.FieldMax cells of the open ground there):
    /// <see cref="crop"/> "brew", for the brewer's crop ({THING}); "main", for the colony's grain ({PLAIN}). Can't be chosen once
    /// the ground is taken.
    /// </summary>
    public class DilemmaEffect_R12GField : DilemmaEffect
    {
        public string crop = "brew";

        public override bool ChanceEach => false;

        private ThingDef Plant(DilemmaContext ctx) => crop == "main" ? (ctx as DilemmaContextMore)?.other ?? R11CCouncil.MainCrop(ctx?.map) : ctx?.thing;

        private static List<IntVec3> Cells(DilemmaContext ctx) => ctx?.map == null ? new List<IntVec3>() : R11CCouncil.NearGround(ctx.map, R12GMath.FieldMax);

        public override string Unavailable(DilemmaContext ctx) =>
            ctx?.map != null && (Plant(ctx)?.plant == null || Cells(ctx).Count < R12GMath.FieldFrom) ? "CC_R11C_NoGround".Translate().Resolve() : null;

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var p = Plant(ctx);
            int n = Cells(ctx).Count;
            if (p == null || n == 0) return;
            sheet.Play("CC_R12G_Impact_Field".Translate(n.Named("N"), p.label.Named("CROP")).Resolve(), "CC_R11C_Impact_FieldBrief".Translate(p.label.Named("CROP")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = ctx?.map;
            var p = Plant(ctx);
            if (map == null || p?.plant == null) return;
            try
            {
                var cells = Cells(ctx);
                if (cells.Count < R12GMath.FieldFrom) return;
                var zone = new Zone_Growing(map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                foreach (var c in cells) zone.AddCell(c);
                zone.SetPlantDefToGrow(p);
                foreach (var c in cells.Take(5))
                    if (QuietWondersFx.Scatter(map, "QW_Seed", c.ToVector3Shifted(), 1, 0.4f) == 0) FleckMaker.ThrowDustPuff(c, map, 0.5f);
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_R12G_FieldMarked".Translate(cells.Count.Named("N"), p.label.Named("CROP")).Resolve(),
                    new LookTargets(new TargetInfo(cells[0], map)), MessageTypeDefOf.NeutralEvent);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 12 gaps: a new field", e);
            }
        }
    }
}
