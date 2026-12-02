using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    // Content round 10's quests at home, the second half (docs/content-round-10-quests.md; the words in
    // Defs/MissionDefs/Rimfolk_Round10_Quests.xml, the pure rules in R10QMath.cs, what they share in R10QQuests.cs): a dish an
    // old one of theirs remembers, cooked at the colony's stove and eaten at its table; a firebreak cut in the dry months; and
    // the road their carts come in by cleared of deep snow. The weapon, the shelter and the seam are in Workers_MissionR10Q.cs.

    // ===================== A dish their old one remembers =====================

    /// <summary>
    /// An old one of a neighbouring people remembers a dish of their people from when they were young, and nobody at home
    /// cooks it any more: they ask the colony's cook to make it (a fine or lavish dish of their people's ways, every enabled
    /// mod's) from the colony's own stores. Cooked at one of the colony's stoves as part of the cooking work, it is set aside
    /// for them; the old one comes, sits down and eats it, pays, and goes home. A cook of Cooking 10 or more makes it as they
    /// remember it, for a quarter more.
    /// </summary>
    public class HappeningWorker_MissionR10QDish : HappeningWorker_Mission
    {
        protected override string Kind => R10QMath.DishKind;

        protected override float RestDays => R10QMath.RestDays;

        protected override int Rating => 1;

        private static WorkTypeDef CookingWork => DefDatabase<WorkTypeDef>.GetNamedSilentFail("Cooking");

        /// <summary>The dish being cooked at this home now (taken on, not yet made), or null.</summary>
        public static Mission Cooking(Map map)
        {
            var m = R10Q.Active(R10QMath.DishKind, map);
            return m != null && m.stage == 0 ? m : null;
        }

        /// <summary>The raw food is in the stores, or already taken for it.</summary>
        public static bool CanStart(Map map)
        {
            var m = Cooking(map);
            return m != null && (m.misses == 1 || Missions.Count(map, "rawfood") >= R10QMath.DishIngredients);
        }

        /// <summary>The raw food taken from the colony's stores as the cooking starts (once): false when there isn't enough.</summary>
        public static bool Ingredients(Map map)
        {
            var m = Cooking(map);
            if (m == null) return false;
            if (m.misses == 1) return true;
            if (Missions.Count(map, "rawfood") < R10QMath.DishIngredients) return false;
            if (Missions.Take(map, "rawfood", R10QMath.DishIngredients) < R10QMath.DishIngredients) return false;
            m.misses = 1;
            return true;
        }

        /// <summary>A stint at the stove counted: true once it is cooked.</summary>
        public static bool Worked(Map map, int delta)
        {
            var m = Cooking(map);
            if (m == null) return false;
            m.tally += delta;
            return m.tally >= R10QMath.DishTicks;
        }

        public static float Progress(Map map)
        {
            var m = Cooking(map);
            return m == null ? 0f : Mathf.Clamp01(m.tally / (float)R10QMath.DishTicks);
        }

        /// <summary>Cooked: the dish set down by the stove, kept aside for the old one, and the cook's skill remembered for the pay.</summary>
        public static void Made(Pawn cook, Thing stove)
        {
            var map = cook?.Map;
            var m = Cooking(map);
            if (m == null || m.tally < R10QMath.DishTicks) return;
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(m.variant) ?? ThingDefOf.MealFine;
            var dish = ThingMaker.MakeThing(def);
            var at = stove != null && stove.def.hasInteractionCell ? stove.InteractionCell : cook.Position;
            if (!GenPlace.TryPlaceThing(dish, at, map, ThingPlaceMode.Near, out var placed)) return;
            dish = placed ?? dish;
            dish.SetForbidden(true, false);
            int now = Find.TickManager.TicksGame;
            m.thing = dish;
            m.stage = 1;
            m.a = cook;
            m.target = cook.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0;
            m.due = now + Mathf.RoundToInt(R10QMath.DishFetchHours * GenDate.TicksPerHour);
            m.lastLook = now;
            R10Q.Say(cook, "Rimfolk_Pool_R10Q_DishCooked");
            var w = Missions.Worker(m) as HappeningWorker_MissionR10QDish;
            string line = w == null ? null : Line(w.More?.ready, m, map, null, null);
            if (!line.NullOrEmpty()) Tell.Message(NewsKind.World, Importance.Important, map, line, new LookTargets(dish), MessageTypeDefOf.PositiveEvent);
        }

        protected override bool Possible(Map map)
        {
            var cooking = CookingWork;
            return Neighbor(map) != null && R10Q.Benches(map, R10Q.IsStove).Any() && Missions.Count(map, "rawfood") >= R10QMath.DishIngredients
                   && StorytellerEvents.Adults(map).Any(p => cooking == null || !p.WorkTypeIsDisabled(cooking));
        }

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var map = ctx.map;
            m.faction = Neighbor(map);
            if (m.faction == null) return false;
            var dish = R10Q.DishFor(m.faction, map);
            var x = HomeQuests.Person(m.faction, new FloatRange(72f, 92f));
            if (dish == null || x == null) return false;
            m.x = x;
            m.name = x.LabelShort;
            m.variant = dish.defName;
            m.tale = dish.label;
            m.place = LivingEvents.TownOf(m.faction, map) ?? m.faction.Name;
            m.a = R10Q.Best(map, SkillDefOf.Cooking);
            if (m.a == null) return false;
            m.days = R10QMath.Days(R10QQuest.Dish, Rand.Value);
            m.reward = R10Q.Reward(R10QQuest.Dish, m.faction, map);
            m.goodwill = R10QMath.Goodwill(R10QQuest.Dish);
            m.penalty = R10QMath.Penalty(R10QQuest.Dish);
            Fill(m, ctx);
            ctx.stranger = x;
            ctx.tale = m.tale;
            ctx.count = R10QMath.DishIngredients;
            return true;
        }

        /// <summary>The terms: {X} the old one, {TALE} the dish, {COUNT} the raw food it takes, {DAYS} the days, {ITEM} the pay.</summary>
        protected override string Extra(HappeningContext ctx) => HomeQuests.Terms(this, ctx, Missions.Of(ctx) ?? Making, mm => Mathf.RoundToInt(mm.days), mm => mm.reward);

        public override bool Start(Mission m, Map map)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(m.variant) == null) return false;
            m.stage = 0;
            m.tally = 0;
            m.misses = 0;
            return true;
        }

        private static bool Spoiled(Thing dish) => dish == null || dish.Destroyed || dish.TryGetComp<CompRottable>() is CompRottable r && r.Stage != RotStage.Fresh;

        public override void Check(Mission m, Map map, int now)
        {
            var x = m.x;
            var dish = m.thing;
            bool here = x != null && x.Spawned && x.Map == map && !x.Dead && !x.Downed;
            // Their dish no longer in the game (a mod removed): nothing to cook.
            if (m.stage == 0 && DefDatabase<ThingDef>.GetNamedSilentFail(m.variant) == null)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            switch (m.stage)
            {
                case 0:
                    if (now < m.deadline) return;
                    Missions.Goodwill(m, -m.penalty);
                    Missions.Finish(m, MissionState.Failed, "unmade", null);
                    return;
                case 1:
                    if (Spoiled(dish) || !HomeQuests.OnMap(dish, map))
                    {
                        Fail(m, map);
                        return;
                    }
                    if (now < m.due) return;
                    // The old one comes to eat it at the colony; nobody can come, their people take it home to them.
                    m.lastLook = now;
                    if (x != null && !x.Dead && !x.Discarded && dish.Spawned && Arrivals.Visit(new List<Pawn> { x }, map, m.faction, dish.Position, 8f) != null)
                    {
                        m.stage = 2;
                        return;
                    }
                    SendHome(m, map, now);
                    return;
                case 2:
                {
                    // The old one here: once free and near the dish, they sit down and eat it.
                    if (dish == null || dish.Destroyed)
                    {
                        if (here && m.meals > 0)
                        {
                            Eaten(m, map);
                            return;
                        }
                        Fail(m, map);
                        return;
                    }
                    if (Spoiled(dish))
                    {
                        Fail(m, map);
                        return;
                    }
                    if (here && x.CurJobDef == JobDefOf.Ingest) return;
                    if (here && dish.Spawned && Hosting.Free(x) && x.Position.InHorDistOf(dish.Position, 14f) && Hosting.Eat(x, dish, m)) return;
                    if (now - m.lastLook > GenDate.TicksPerHour * 10) SendHome(m, map, now);
                    return;
                }
                default:
                {
                    // Taken home by their people.
                    if (dish == null || dish.Destroyed || HomeQuests.HeldBy(dish, m.faction) || !HomeQuests.OnMap(dish, map)) Sent(m, map, false);
                    else if (now - m.lastLook > GenDate.TicksPerDay * 3 / 2) Sent(m, map, true);
                    return;
                }
            }
        }

        private int Pay(Mission m) => R10QMath.DishPay(m.reward, m.target);

        /// <summary>The old one has eaten it at the colony's table: a word, the pay where they sit, and home.</summary>
        private void Eaten(Mission m, Map map)
        {
            var x = m.x;
            bool fine = m.target >= R10QMath.DishFineCook;
            R10Q.Say(x, "Rimfolk_Pool_R10Q_DishEaten", null, fine ? "fine" : "plain");
            HomeQuests2.PayInPerson(m, map, x, Pay(m));
            Arrivals.SendAway(new List<Pawn> { x });
            Missions.Goodwill(m, m.goodwill);
            FactionMemory.Note(m.faction, "mission", m.title);
            Missions.Finish(m, MissionState.Done, fine ? "savoured" : "eaten", HomeQuests.RewardWords(m, Pay(m)), new LookTargets(x));
        }

        /// <summary>The old one can't come: their people take the dish home to them, and bring the pay.</summary>
        private void SendHome(Mission m, Map map, int now)
        {
            var x = m.x;
            if (x != null && x.Spawned) Arrivals.SendAway(new List<Pawn> { x });
            m.stage = 3;
            m.lastLook = now;
            var dish = m.thing;
            if (dish == null || !dish.Spawned || !Couriers.CollectThings(map, new List<Thing> { dish }, m.faction, HomeQuests.PayThings(m, Pay(m)))) Sent(m, map, true);
        }

        private void Sent(Mission m, Map map, bool now)
        {
            if (now)
            {
                if (m.thing != null && !m.thing.Destroyed) m.thing.Destroy();
                HomeQuests.Pay(m, map, IntVec3.Invalid, null, Pay(m));
            }
            Missions.Goodwill(m, m.goodwill);
            Missions.Finish(m, MissionState.Done, "sent", HomeQuests.RewardWords(m, Pay(m)));
        }

        /// <summary>The dish spoiled, eaten by someone else, or gone: no good to them.</summary>
        private void Fail(Mission m, Map map)
        {
            if (m.x != null && m.x.Spawned) Arrivals.SendAway(new List<Pawn> { m.x });
            Missions.Goodwill(m, -m.penalty);
            Missions.Finish(m, MissionState.Failed, "spoiled", null);
        }

        public override void Release(Mission m)
        {
            if (m.x != null && !m.x.Spawned && !m.x.Dead && m.started < 0) Arrivals.Discard(m.x);
            // Kept aside for them: the colony's own if the quest ends without them.
            if (m.thing != null && m.thing.Spawned && m.state != MissionState.Done) m.thing.SetForbidden(false, false);
        }

        public override LookTargets Targets(Mission m)
        {
            if (m.x != null && m.x.Spawned) return new LookTargets(m.x);
            var t = m.thing;
            return t != null && !t.Destroyed && t.SpawnedOrAnyParentSpawned ? new LookTargets(t.SpawnedParentOrMe) : LookTargets.Invalid;
        }

        public override string Status(Mission m)
        {
            var map = m.Map;
            if (m.stage == 0)
            {
                string stoves = R10Q.Benches(map, R10Q.IsStove).Any() ? null : "CC_R10Q_Dish_NoStove".Translate().Resolve();
                string food = m.misses == 1 || map != null && Missions.Count(map, "rawfood") >= R10QMath.DishIngredients
                    ? null
                    : "CC_R10Q_Dish_NoFood".Translate(R10QMath.DishIngredients.Named("COUNT")).Resolve();
                string line = "CC_R10Q_Dish_Status0".Translate(Mathf.RoundToInt(Mathf.Clamp01(m.tally / (float)R10QMath.DishTicks) * 100f).Named("DONE")).Resolve();
                return string.Join(" ", new[] { line, stoves, food }.Where(s => !s.NullOrEmpty()));
            }
            return m.stage == 1
                ? "CC_R10Q_Dish_Status1".Translate((m.name ?? "?").Named("NAME")).Resolve()
                : "CC_R10Q_Dish_Status2".Translate((m.name ?? "?").Named("NAME")).Resolve();
        }
    }

    // ===================== A firebreak in the dry months =====================

    /// <summary>
    /// In the dry months (summer, a season the land's climate made dry, or a drought year), a neighbouring people whose
    /// fields lie down the valley ask the colony to cut back a strip of the grass and brush on the far side of its land, so a
    /// fire there would have less to run along. The strip is marked and its plants marked for cutting; the colony's growers cut
    /// them as part of their work (the game's own cutting and learning). Nine patches in ten cut by the day, their people pay;
    /// half of it, half.
    /// </summary>
    public class HappeningWorker_MissionR10QFirebreak : HappeningWorker_Mission, IR10QArea
    {
        protected override string Kind => R10QMath.FirebreakKind;

        protected override float RestDays => R10QMath.RestDays;

        protected override int Rating => 1;

        /// <summary>The dry months on this map.</summary>
        public static bool DryMonths(Map map)
        {
            if (map == null) return false;
            var s = GenLocalDate.Season(map);
            bool summer = s == Season.Summer || s == Season.PermanentSummer;
            bool dry = false, drought = false;
            try
            {
                if (LandClimate.Works(map))
                {
                    dry = LandClimate.SeasonNow(map).kind == SeasonKind.Dry;
                    drought = LandClimate.YearNow(map).kind == YearKind.Drought;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 10 quests: the dry months", e);
            }
            return R10QMath.DryMonths(summer, dry, drought);
        }

        /// <summary>
        /// A plant the strip's cutting takes: grass, brush and trees, never a crop in a growing zone, a tree the game won't cut on
        /// its own (an anima tree), the tree not of this land, or a tree at all while someone at home holds felling wrong (as the
        /// jungle cut back at the walls leaves them: Happenings/Round8Events.cs).
        /// </summary>
        public static bool Cuttable(Map map, Plant p)
        {
            if (p == null || !p.Spawned || p.def.plant == null) return false;
            if (p.Position.GetZone(map) is Zone_Growing) return false;
            if (p.def.plant.IsTree && (!p.def.plant.allowAutoCut || !R8E.TreesAllowed(map))) return false;
            return NewcomerBook.Of(map)?.tree != p;
        }

        public static int Plants(Map map, CellRect r) => r.Cells.Count(c => c.InBounds(map) && Cuttable(map, c.GetPlant(map)));

        /// <summary>A strip along one side of the map, away from the colony's home ground and fields, with enough to cut.</summary>
        public static bool Strip(Map map, out CellRect rect)
        {
            rect = CellRect.Empty;
            if (map == null) return false;
            var home = map.areaManager.Home;
            foreach (int side in new[] { 0, 1, 2, 3 }.InRandomOrder())
            {
                int span = side == 0 || side == 2 ? map.Size.x : map.Size.z;
                int length = Rand.RangeInclusive(R10QMath.StripLengthMin, R10QMath.StripLengthMax);
                int along = span / 2 + Rand.RangeInclusive(-span / 5, span / 5);
                var r = R10Q.AgainstSide(map, side, R10QMath.StripFromEdge, R10QMath.StripWidth, length, along);
                if (r.Area < R10QMath.StripWidth * R10QMath.StripLengthMin) continue;
                if (r.Cells.Any(c => home != null && home[c] || c.GetZone(map) != null || c.GetEdifice(map) != null)) continue;
                if (Plants(map, r) < R10QMath.StripMinPlants) continue;
                rect = r;
                return true;
            }
            return false;
        }

        protected override bool Possible(Map map) =>
            Neighbor(map) != null && DryMonths(map) && Strip(map, out _) && StorytellerEvents.Adults(map).Any(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting));

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var map = ctx.map;
            m.faction = Neighbor(map);
            if (m.faction == null || !Strip(map, out var rect)) return false;
            R10Q.SetRect(m, rect);
            m.tale = HomeQuests.Direction(map, rect.CenterCell);
            m.place = LivingEvents.TownOf(m.faction, map) ?? m.faction.Name;
            m.a = R10Q.Best(map, SkillDefOf.Plants);
            if (m.a == null) return false;
            m.days = R10QMath.Days(R10QQuest.Firebreak, Rand.Value);
            m.reward = R10Q.Reward(R10QQuest.Firebreak, m.faction, map);
            m.goodwill = R10QMath.Goodwill(R10QQuest.Firebreak);
            m.penalty = R10QMath.Penalty(R10QQuest.Firebreak);
            Fill(m, ctx);
            ctx.tale = m.tale;
            ctx.count = R10QMath.StripWidth;
            return true;
        }

        /// <summary>The terms: {TALE} which way the strip is, {COUNT} how wide, {DAYS} the days, {ITEM} the pay.</summary>
        protected override string Extra(HappeningContext ctx) => HomeQuests.Terms(this, ctx, Missions.Of(ctx) ?? Making, mm => Mathf.RoundToInt(mm.days), mm => mm.reward);

        public override bool Start(Mission m, Map map)
        {
            var r = R10Q.Rect(m);
            if (r.Area <= 0) return false;
            m.target = Plants(map, r);
            m.lastLook = Find.TickManager.TicksGame;
            Mark(m, map);
            return true;
        }

        /// <summary>Every plant of the strip still standing marked for the colony's cutters (grass that came back with it).</summary>
        private static void Mark(Mission m, Map map)
        {
            foreach (var c in R10Q.Cells(m, map))
            {
                var p = c.GetPlant(map);
                if (!Cuttable(map, p) || map.designationManager.DesignationOn(p, DesignationDefOf.CutPlant) != null) continue;
                try
                {
                    map.designationManager.RemoveAllDesignationsOn(p);
                    map.designationManager.AddDesignation(new Designation(p, DesignationDefOf.CutPlant));
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("round 10 quests: the strip marked", e);
                }
            }
        }

        public bool Marked(Mission m, Map map, out List<IntVec3> cells)
        {
            cells = R10Q.Cells(m, map);
            return cells.Count > 0;
        }

        public override void Check(Mission m, Map map, int now)
        {
            if (R10Q.Rect(m).Area <= 0)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            if (now - m.lastLook < GenDate.TicksPerHour && now < m.deadline) return;
            m.lastLook = now;
            int left = Plants(map, R10Q.Rect(m));
            var end = R10QMath.ClearOutcome(left, m.target, now >= m.deadline);
            switch (end)
            {
                case ClearEnd.Working:
                    Mark(m, map);
                    return;
                case ClearEnd.Cleared:
                    HomeQuests.Pay(m, map, IntVec3.Invalid, null, m.reward);
                    Missions.Goodwill(m, m.goodwill);
                    FactionMemory.Note(m.faction, "mission", m.title);
                    Missions.Finish(m, MissionState.Done, "cleared", HomeQuests.RewardWords(m, m.reward), Targets(m));
                    return;
                case ClearEnd.Half:
                {
                    int pay = R10QMath.HalfPay(m.reward);
                    HomeQuests.Pay(m, map, IntVec3.Invalid, null, pay);
                    Missions.Goodwill(m, m.goodwill / 2);
                    Missions.Finish(m, MissionState.Done, "half", HomeQuests.RewardWords(m, pay), Targets(m));
                    return;
                }
                default:
                    Missions.Goodwill(m, -m.penalty);
                    Missions.Finish(m, MissionState.Failed, "uncut", null, Targets(m));
                    return;
            }
        }

        /// <summary>Over: what is left of the strip is no longer marked for cutting (the colony cuts it if it likes).</summary>
        public override void Release(Mission m)
        {
            var map = m.Map;
            if (map == null || m.started < 0) return;
            foreach (var c in R10Q.Cells(m, map))
            {
                var p = c.GetPlant(map);
                var d = p == null ? null : map.designationManager.DesignationOn(p, DesignationDefOf.CutPlant);
                if (d != null) map.designationManager.RemoveDesignation(d);
            }
        }

        public override LookTargets Targets(Mission m)
        {
            var map = m.Map;
            var r = R10Q.Rect(m);
            return map != null && r.Area > 0 ? new LookTargets(r.CenterCell, map) : LookTargets.Invalid;
        }

        public override string Status(Mission m)
        {
            var map = m.Map;
            int left = map == null ? 0 : Plants(map, R10Q.Rect(m));
            return "CC_R10Q_Firebreak_Status".Translate(left.Named("LEFT"), m.target.Named("ALL")).Resolve();
        }
    }

    // ===================== Their road cleared of snow =====================

    /// <summary>
    /// In winter, with the snow lying deep, a neighbouring people's traders ask the colony to clear the road their carts come
    /// in by, from the edge of its land some way toward the colony: the road's cells go into the colony's own snow-clearing
    /// area, and its cleaners shovel them. Nine in ten clear by the day, their caravan comes along it to trade (the game's own
    /// trader caravan) and they pay for the work; half clear, half the pay and no caravan.
    /// </summary>
    public class HappeningWorker_MissionR10QSnowRoad : HappeningWorker_Mission, IR10QArea
    {
        protected override string Kind => R10QMath.SnowRoadKind;

        protected override float RestDays => R10QMath.RestDays;

        protected override int Rating => 1;

        private static bool Winter(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == Season.Winter || s == Season.PermanentWinter;
        }

        private static bool Traders(Faction f) => f?.def?.caravanTraderKinds != null && f.def.caravanTraderKinds.Count > 0;

        private static Faction Asker(Map map) => Arrivals.Friendly(f => VarietyUtil.OnGoodTerms(f) && Traders(f) && MissionPeoples.CallingFits(f), MissionPeoples.CallingWeight);

        /// <summary>The road's cells a cart could use: standable, not water.</summary>
        public static List<IntVec3> RoadCells(Map map, CellRect r) =>
            r.Cells.Where(c => c.InBounds(map) && c.Standable(map) && !(c.GetTerrain(map)?.IsWater ?? false)).ToList();

        private static int Deep(Map map, List<IntVec3> cells, float depth) => map.snowGrid == null ? 0 : cells.Count(c => map.snowGrid.GetDepth(c) > depth);

        /// <summary>A road in from where people come onto the map, mostly ground a cart could use, under deep snow.</summary>
        public static bool Road(Map map, out CellRect rect)
        {
            rect = CellRect.Empty;
            if (map?.snowGrid == null) return false;
            for (int tries = 0; tries < 8; tries++)
            {
                if (!Arrivals.TryEntryCell(map, out var entry)) continue;
                int side = R10Q.SideOf(map, entry, out int along);
                int length = Rand.RangeInclusive(R10QMath.RoadLengthMin, R10QMath.RoadLengthMax);
                var r = R10Q.AgainstSide(map, side, 0, length, R10QMath.RoadWidth, along);
                var cells = RoadCells(map, r);
                if (cells.Count * 10 < r.Area * 7) continue;
                if (!R10QMath.Snowed(Deep(map, cells, R10QMath.DeepSnow), cells.Count)) continue;
                rect = r;
                return true;
            }
            return false;
        }

        protected override bool Possible(Map map) => Winter(map) && Asker(map) != null && Road(map, out _);

        protected override bool Setup(Mission m, HappeningContext ctx, HappeningExtension ext)
        {
            var map = ctx.map;
            m.faction = Asker(map);
            if (m.faction == null || !Road(map, out var rect)) return false;
            R10Q.SetRect(m, rect);
            m.tale = HomeQuests.Direction(map, rect.CenterCell);
            m.place = LivingEvents.TownOf(m.faction, map) ?? m.faction.Name;
            m.a = StorytellerEvents.Adults(map).RandomElementWithFallback();
            if (m.a == null) return false;
            m.days = R10QMath.Days(R10QQuest.SnowRoad, Rand.Value);
            m.reward = R10Q.Reward(R10QQuest.SnowRoad, m.faction, map);
            m.goodwill = R10QMath.Goodwill(R10QQuest.SnowRoad);
            m.penalty = R10QMath.Penalty(R10QQuest.SnowRoad);
            Fill(m, ctx);
            ctx.tale = m.tale;
            ctx.count = R10QMath.RoadWidth;
            return true;
        }

        /// <summary>The terms: {TALE} which way the road comes in, {COUNT} how wide, {DAYS} the days, {ITEM} the pay.</summary>
        protected override string Extra(HappeningContext ctx) => HomeQuests.Terms(this, ctx, Missions.Of(ctx) ?? Making, mm => Mathf.RoundToInt(mm.days), mm => mm.reward);

        public override bool Start(Mission m, Map map)
        {
            var area = map.areaManager.SnowOrSandClear;
            var cells = RoadCells(map, R10Q.Rect(m));
            if (area == null || cells.Count == 0) return false;
            // The road in the colony's own snow-clearing area: its cleaners shovel it as part of their work.
            foreach (var c in cells)
                if (!area[c])
                    area[c] = true;
            m.target = cells.Count;
            m.lastLook = Find.TickManager.TicksGame;
            return true;
        }

        public bool Marked(Mission m, Map map, out List<IntVec3> cells)
        {
            cells = R10Q.Cells(m, map);
            return cells.Count > 0;
        }

        /// <summary>The road's own end at the edge of the map, where their caravan comes onto it.</summary>
        private static IntVec3 RoadEnd(Map map, List<IntVec3> cells) =>
            cells.OrderBy(c => Mathf.Min(Mathf.Min(c.x, c.z), Mathf.Min(map.Size.x - 1 - c.x, map.Size.z - 1 - c.z))).FirstOrDefault();

        public override void Check(Mission m, Map map, int now)
        {
            if (now - m.lastLook < GenDate.TicksPerHour && now < m.deadline) return;
            m.lastLook = now;
            var cells = RoadCells(map, R10Q.Rect(m));
            if (cells.Count == 0)
            {
                Missions.Finish(m, MissionState.Failed, "ended", null);
                return;
            }
            int deep = Deep(map, cells, R10QMath.ClearSnow);
            var end = R10QMath.ClearOutcome(deep, cells.Count, now >= m.deadline);
            switch (end)
            {
                case ClearEnd.Working:
                    return;
                case ClearEnd.Cleared:
                {
                    bool came = Caravan(m, map, cells);
                    HomeQuests.Pay(m, map, cells.Count > 0 ? RoadEnd(map, cells) : IntVec3.Invalid, null, m.reward);
                    Missions.Goodwill(m, m.goodwill);
                    FactionMemory.Note(m.faction, "mission", m.title);
                    Missions.Finish(m, MissionState.Done, came ? "cleared" : "paid", HomeQuests.RewardWords(m, m.reward), Targets(m));
                    return;
                }
                case ClearEnd.Half:
                {
                    int pay = R10QMath.HalfPay(m.reward);
                    HomeQuests.Pay(m, map, IntVec3.Invalid, null, pay);
                    Missions.Goodwill(m, m.goodwill / 2);
                    Missions.Finish(m, MissionState.Done, "half", HomeQuests.RewardWords(m, pay), Targets(m));
                    return;
                }
                default:
                    Missions.Goodwill(m, -m.penalty);
                    Missions.Finish(m, MissionState.Failed, "snowed", null, Targets(m));
                    return;
            }
        }

        /// <summary>Their caravan comes along the cleared road to trade: the game's own trader caravan, at the road's end. False when it can't come now.</summary>
        private static bool Caravan(Mission m, Map map, List<IntVec3> cells)
        {
            if (m.faction == null || !Traders(m.faction) || MapFacts.ThreatOn(map) || cells.Count == 0) return false;
            try
            {
                var def = IncidentDefOf.TraderCaravanArrival;
                var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                parms.faction = m.faction;
                parms.spawnCenter = RoadEnd(map, cells);
                parms.forced = true;
                return def.Worker.TryExecute(parms);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 10 quests: their caravan", e);
                return false;
            }
        }

        /// <summary>
        /// Over: the road is taken out of the snow-clearing area again, so the colony's cleaners don't walk out to the edge of
        /// its land after every snowfall for good; a cell of the colony's home area is left as it is (the player's own).
        /// </summary>
        public override void Release(Mission m)
        {
            var map = m.Map;
            var area = map?.areaManager?.SnowOrSandClear;
            if (map == null || area == null || m.started < 0) return;
            var home = map.areaManager.Home;
            foreach (var c in RoadCells(map, R10Q.Rect(m)))
                if (area[c] && (home == null || !home[c]))
                    area[c] = false;
        }

        public override LookTargets Targets(Mission m)
        {
            var map = m.Map;
            var r = R10Q.Rect(m);
            return map != null && r.Area > 0 ? new LookTargets(r.CenterCell, map) : LookTargets.Invalid;
        }

        public override string Status(Mission m)
        {
            var map = m.Map;
            if (map == null) return null;
            var cells = RoadCells(map, R10Q.Rect(m));
            return "CC_R10Q_Snow_Status".Translate(Deep(map, cells, R10QMath.ClearSnow).Named("LEFT"), cells.Count.Named("ALL")).Resolve();
        }
    }
}
