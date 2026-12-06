using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>A camp's stocks as its page shows them: food and firewood against what it wants in hand, and its stores' room.</summary>
    public sealed class CampStock
    {
        public bool food, wood, room;
        public float foodFill, foodUrgency, woodFill, woodUrgency;
        public int used, capacity;
        /// <summary>Goods of theirs lying out with no store that takes them or has room.</summary>
        public bool lyingOut;
        /// <summary>Their store as the game draws it (their shelf, a basket, a store tent's wall), for its icon.</summary>
        public ThingDef storeDef, storeStuff;
    }

    /// <summary>A need of a camp's as its page shows it: what it is, why in the camp's own words, and what they do about it.</summary>
    public sealed class CampNeedRow
    {
        public CampNeed need;
        public string why, doing;
        /// <summary>Badly short (two thirds and more): drawn in the bad colour, else in the colour of what needs the player soon.</summary>
        public bool pressing;
    }

    /// <summary>A camp's mark on the land round it: the share of the trees and the game near it they have taken (-1: not their work).</summary>
    public sealed class CampMark
    {
        public float grove = -1f, game = -1f;
        public int felled, hunted;
    }

    /// <summary>
    /// What a camp's page shows (NPC mind 7; UI/GroupPageView.cs builds the page, a few times a second at most and only while it
    /// is open): the stocks it takes stock of each hour (CampMind, NpcGiveTake), read now rather than at the last hour; the
    /// needs it is at, with the camp's own words for why (CampMindMath.WhyKey, NpcGiveTakeMath.WhyKey) and who of them is at
    /// each; the trees and game it has taken against what stands; their trader's goods and their stall.
    /// </summary>
    public partial class Camp
    {
        /// <summary>Days left of their stay by their plan (thirty for a camp settled for good).</summary>
        public float PageDaysLeft => DaysLeft;

        /// <summary>Their food and firewood against what they want in hand, and their stores' room, read now.</summary>
        public CampStock PageStock()
        {
            var s = new CampStock();
            if (map == null) return s;
            var here = Here;
            int adults = here.Count(p => !p.DevelopmentalStage.Juvenile());
            int children = here.Count - adults;
            if (here.Count > 0)
            {
                // As the hour's stock-taking counts it (CampMind.TakeStock): carried, cooked at their fire, their provisions, their own raw food.
                int carried = here.Sum(MealsOf);
                int lying = MealsAtCamp().Sum(t => t.stackCount);
                float raw = 0f;
                foreach (var t in Goods())
                    if (IsRawFood(t) && !IsWare(t) && !IsProp(t)) raw += t.GetStatValue(StatDefOf.Nutrition) * t.stackCount;
                float days = CampMindMath.FoodDays(CampMindMath.Meals(carried, lying, provisions, raw), adults, children);
                s.food = true;
                s.foodUrgency = CampMindMath.FoodUrgency(days, DaysLeft);
                s.foodFill = GroupPageMath.Fill(days, CampMindMath.FoodWanted(DaysLeft));
            }
            float perDay = LogsADay();
            if (perDay > 0f)
            {
                float days = NpcGiveTakeMath.WoodDays(WoodHave(), perDay);
                s.wood = true;
                s.woodUrgency = NpcGiveTakeMath.WoodUrgency(days, DaysLeft);
                s.woodFill = GroupPageMath.Fill(days, NpcGiveTakeMath.WoodWanted(DaysLeft));
            }
            var stores = Stores();
            foreach (var b in stores)
            {
                var group = (b as ISlotGroupParent)?.GetSlotGroup();
                if (group == null) continue;
                int per = GroupPageMath.PerCell(b.def.building?.maxItemsInCell ?? 1);
                foreach (var c in group.CellsList)
                {
                    s.capacity += per;
                    s.used += Math.Min(per, ItemsAt(c));
                }
                if (s.storeDef == null || CampKit.Keeps(b.def))
                {
                    s.storeDef = b.def;
                    s.storeStuff = b.Stuff;
                }
            }
            foreach (var c in TentCells())
            {
                s.capacity++;
                s.used += Math.Min(1, ItemsAt(c));
            }
            if (s.storeDef == null && TentCells().Count > 0)
            {
                var wall = StoreTentPlans().Select(p => p.Built(map, faction)).FirstOrDefault(x => x != null);
                s.storeDef = wall?.def;
                s.storeStuff = wall?.Stuff;
            }
            s.room = s.capacity > 0;
            if (s.room) s.lyingOut = LooseWithoutRoom().count > 0;
            return s;
        }

        private int ItemsAt(IntVec3 c)
        {
            if (!c.InBounds(map)) return 0;
            int n = 0;
            var list = c.GetThingList(map);
            for (int i = 0; i < list.Count; i++)
                if (list[i].def.category == ThingCategory.Item)
                    n++;
            return n;
        }

        /// <summary>
        /// The needs they are at now, the most pressing first: those the hour's stock-taking found (food, one of their own
        /// hurt, firewood, a store going up, the colony's harvest they offered to help with) and any one of them is serving.
        /// </summary>
        public List<CampNeedRow> PageNeeds(CampStock stock)
        {
            var rows = new List<CampNeedRow>();
            if (map == null || phase == CampPhase.Over) return rows;
            var here = Here;
            var serving = new Dictionary<CampNeed, List<Pawn>>();
            foreach (var p in here)
            {
                var n = ServingOf(p);
                if (n == CampNeed.None) continue;
                if (!serving.TryGetValue(n, out var list)) serving[n] = list = new List<Pawn>();
                list.Add(p);
            }
            string Names(CampNeed n) => serving.TryGetValue(n, out var l) && l.Count > 0 ? TextUtil.JoinAnd(l.Select(p => p.LabelShort).ToList()) : null;
            string By(string key, CampNeed n)
            {
                string names = Names(n);
                return names == null ? null : key.Translate(names.Named("NAMES")).Resolve();
            }
            void Add(CampNeed n, string why, string doing, bool pressing)
            {
                if (rows.Any(r => r.need == n)) return;
                rows.Add(new CampNeedRow { need = n, why = why.NullOrEmpty() ? null : why.CapitalizeFirst(), doing = doing, pressing = pressing });
            }
            float foodDays = stock != null && stock.food ? CampMindMath.FoodWanted(DaysLeft) * stock.foodFill : FoodDays;
            // Food: short enough that one of them goes for it, or someone is at it.
            if (stock != null && stock.food && stock.foodUrgency >= CampMindMath.FoodOneGoes || serving.ContainsKey(CampNeed.Food))
            {
                string doing = By("CC_GroupPage_Do_Food", CampNeed.Food)
                               ?? (foodAskMeals > 0 ? "CC_GroupPage_Do_FoodAsked".Translate().Resolve() : "CC_GroupPage_Do_FoodNone".Translate().Resolve());
                Add(CampNeed.Food, Why(CampNeed.Food, foodDays, null), doing, stock != null && stock.foodUrgency >= CampMindMath.FoodTwoGo);
            }
            // One of their own hurt: their healer at it, the colony's doctor asked for, medicine asked for or on its way.
            var hurt = HurtOwn ?? here.FirstOrDefault(p => p.health != null && p.health.HasHediffsNeedingTend() && !p.Dead);
            if (hurt != null || serving.ContainsKey(CampNeed.Tend))
            {
                string doing = By("CC_GroupPage_Do_Tend", CampNeed.Tend);
                if (doing == null)
                {
                    if (hurt != null && CampDoctor.Asked(hurt)) doing = "CC_GroupPage_Do_TendDoctor".Translate().Resolve();
                    else if (expectMed > 0) doing = "CC_GroupPage_Do_TendMedsComing".Translate().Resolve();
                    else if (medAskCount > 0) doing = "CC_GroupPage_Do_TendMeds".Translate().Resolve();
                    else doing = "CC_GroupPage_Do_TendNone".Translate().Resolve();
                }
                var patient = hurt ?? serving[CampNeed.Tend].Select(p => p.CurJob?.targetA.Thing as Pawn).FirstOrDefault(x => x != null);
                Add(CampNeed.Tend, Why(CampNeed.Tend, foodDays, patient), doing, hurt != null && hurt.Downed);
            }
            // Firewood: short of it by the hour's look (NpcGiveTake.WoodHour), and the way they have taken.
            bool woodShort = stock != null && stock.wood && stock.woodUrgency >= NpcGiveTakeMath.WoodShort;
            if (woodShort || serving.ContainsKey(CampNeed.Wood))
            {
                string doing = By("CC_GroupPage_Do_Wood", CampNeed.Wood);
                if (doing == null)
                {
                    if (expectWood > 0) doing = "CC_GroupPage_Do_WoodComing".Translate().Resolve();
                    else
                        switch (gtWoodWay)
                        {
                            case WoodWay.FellMore: doing = "CC_GroupPage_Do_WoodFellMore".Translate().Resolve(); break;
                            case WoodWay.Deadwood: doing = "CC_GroupPage_Do_WoodDeadwood".Translate().Resolve(); break;
                            case WoodWay.FarTree: doing = "CC_GroupPage_Do_WoodFarTree".Translate().Resolve(); break;
                            case WoodWay.Buy: doing = "CC_GroupPage_Do_WoodBuy".Translate().Resolve(); break;
                            default:
                                doing = GenDate.DaysPassed - woodAskDay < 2 ? "CC_GroupPage_Do_WoodBuy".Translate().Resolve() : "CC_GroupPage_Do_WoodNone".Translate().Resolve();
                                break;
                        }
                }
                Add(CampNeed.Wood, Why(CampNeed.Wood, foodDays, null), doing, stock != null && stock.woodUrgency >= 0.67f);
            }
            // Goods lying loose with a store that takes them, and goods with no room: another store going up.
            if (serving.ContainsKey(CampNeed.Store)) Add(CampNeed.Store, Why(CampNeed.Store, foodDays, null), By("CC_GroupPage_Do_Store", CampNeed.Store), false);
            if (StoreGoingUp || serving.ContainsKey(CampNeed.Room))
                Add(CampNeed.Room, Why(CampNeed.Room, foodDays, null), By("CC_GroupPage_Do_Room", CampNeed.Room) ?? "CC_GroupPage_Do_RoomPlanned".Translate().Resolve(), false);
            // The colony's harvest they offered to help with, while their help lasts.
            if (harvestOffered && Now < harvestUntil || serving.ContainsKey(CampNeed.Help))
                Add(CampNeed.Help, Why(CampNeed.Help, foodDays, null), By("CC_GroupPage_Do_Help", CampNeed.Help) ?? "CC_GroupPage_Do_HelpOffered".Translate().Resolve(), false);
            if (serving.ContainsKey(CampNeed.Sapling)) Add(CampNeed.Sapling, Why(CampNeed.Sapling, foodDays, null), By("CC_GroupPage_Do_Sapling", CampNeed.Sapling), false);
            if (serving.ContainsKey(CampNeed.Burn)) Add(CampNeed.Burn, Why(CampNeed.Burn, foodDays, null), By("CC_GroupPage_Do_Burn", CampNeed.Burn), false);
            return rows;
        }

        /// <summary>Why a need, in the camp's own words (as the Doing line has it).</summary>
        private static string Why(CampNeed need, float foodDays, Pawn patient)
        {
            string key = CampMindMath.WhyKey(need, foodDays) ?? NpcGiveTakeMath.WhyKey(need);
            if (key == null || !key.CanTranslate()) return null;
            float days = Mathf.Max(1f, Mathf.Round(foodDays));
            return key.Translate(days.ToString("0").Named("DAYS"), (patient?.LabelShort ?? "").Named("PATIENT")).Resolve();
        }

        /// <summary>The trees and game round their camp they have taken against what stands, where it is their work.</summary>
        public CampMark PageMark()
        {
            var m = new CampMark { felled = treesFelled, hunted = animalsHunted };
            if (map == null || kind == null) return m;
            if (treesFelled > 0 || Calls(CampLabour.Chop)) m.grove = CampMindMath.Thinned(treesFelled, StandingNow(CampLabour.Chop));
            if (animalsHunted > 0 || kind.huntsPerDay > 0f || Calls(CampLabour.Hunt)) m.game = GameThin();
            return m;
        }

        /// <summary>Their trader's goods for trade (not their own keep, not silver) and the wares of their stall by the colony's gate.</summary>
        public List<Thing> PageGoods()
        {
            var list = new List<Thing>();
            if (trader != null && !trader.Dead && trader.inventory != null && trader.trader?.traderKind != null && Here.Contains(trader))
                foreach (var t in trader.inventory.innerContainer)
                    if (t != null && t.def != ThingDefOf.Silver && !trader.inventory.NotForSale(t))
                        list.Add(t);
            foreach (var t in stallWares)
                if (t != null && !t.Destroyed && t.def != ThingDefOf.Silver)
                    list.Add(t);
            return list;
        }
    }
}
