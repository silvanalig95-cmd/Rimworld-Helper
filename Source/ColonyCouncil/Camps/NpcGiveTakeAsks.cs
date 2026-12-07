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
    /// Help both ways (NPC mind 4, C point 12): the camp's requests of the give and take, asked by letter like their other
    /// requests (CampRequests.cs) and answered by the same letter's two answers. Food when they have gone short of it for
    /// hours; medicine for one of theirs hurt with none of their own; logs bought for silver when their fires run short and
    /// nothing of their own is left to try; the colony's ripe harvest, which they offer to help bring in; what they can't
    /// carry, offered for half its worth; and what one of them took from the stores, asked back or let be. Built for each
    /// camp from its own numbers when the letter is opened (NpcGiveTake.AskByKey).
    /// </summary>
    public static class NpcGiveTakeAsks
    {
        private static List<string> Lines(string key)
        {
            var list = new List<string>();
            if (key.CanTranslate()) list.Add(key.Translate().RawText);
            for (int i = 2; i <= 4; i++)
                if ((key + "_" + i).CanTranslate())
                    list.Add((key + "_" + i).Translate().RawText);
            return list;
        }

        /// <summary>The request under this key, with this camp's numbers in its words; null for an unknown key.</summary>
        public static CampAsk For(Camp c, string key)
        {
            switch (key)
            {
                case NpcGiveTake.FoodKey:
                    return new CampAsk
                    {
                        key = key, label = "CC_GiveTake_Food_Grant".Translate(Math.Max(1, c.foodAskMeals).Named("MEALS")).Resolve(), once = true, theyAsk = true,
                        outcomes = Lines("CC_GiveTake_Food_Done"), refuseLabel = "CC_GiveTake_Food_Refuse".Translate(), refused = Lines("CC_GiveTake_Food_Refused"),
                        tension = -6f, warm = 2, deed = "campHelped", refuseTension = 5f, refuseGoodwill = 1,
                        effects = new List<DilemmaEffect> { new DilemmaEffect_GtFood() }
                    };
                case NpcGiveTake.MedicineKey:
                    return new CampAsk
                    {
                        key = key, label = "CC_GiveTake_Medicine_Grant".Translate(Math.Max(1, c.medAskCount).Named("MEDS")).Resolve(), once = true, theyAsk = true,
                        outcomes = Lines("CC_GiveTake_Medicine_Done"), refuseLabel = "CC_GiveTake_Medicine_Refuse".Translate(), refused = Lines("CC_GiveTake_Medicine_Refused"),
                        tension = -5f, warm = 2, deed = "campHealed", refuseTension = 5f, refuseGoodwill = 1,
                        effects = new List<DilemmaEffect> { new DilemmaEffect_GtMedicine() }
                    };
                case NpcGiveTake.WoodKey:
                    return new CampAsk
                    {
                        key = key, label = "CC_GiveTake_Wood_Grant".Translate(c.woodBuyCount.Named("LOGS"), c.woodBuyPrice.Named("PRICE")).Resolve(), once = false,
                        theyAsk = true, outcomes = Lines("CC_GiveTake_Wood_Done"), refuseLabel = "CC_GiveTake_Wood_Refuse".Translate(), refused = Lines("CC_GiveTake_Wood_Refused"),
                        tension = -2f, warm = 1, refuseTension = 2f,
                        effects = new List<DilemmaEffect> { new DilemmaEffect_GtWood() }
                    };
                case NpcGiveTake.HarvestKey:
                    return new CampAsk
                    {
                        key = key, label = "CC_GiveTake_Harvest_Grant".Translate(), once = true, theyAsk = true, skill = SkillDefOf.Plants,
                        outcomes = Lines("CC_GiveTake_Harvest_Done"), refuseLabel = "CC_GiveTake_Harvest_Refuse".Translate(), refused = Lines("CC_GiveTake_Harvest_Refused"),
                        tension = -3f, warm = 1, refuseTension = 0f,
                        effects = new List<DilemmaEffect> { new DilemmaEffect_GtHarvest() }
                    };
                case NpcGiveTake.SaleKey:
                    return new CampAsk
                    {
                        key = key, label = "CC_GiveTake_Sale_Grant".Translate(c.salePrice.Named("PRICE")).Resolve(), once = true, theyAsk = true,
                        outcomes = Lines("CC_GiveTake_Sale_Done"), refuseLabel = "CC_GiveTake_Sale_Refuse".Translate(), refused = Lines("CC_GiveTake_Sale_Refused"),
                        tension = -1f, warm = 1, refuseTension = 0f,
                        effects = new List<DilemmaEffect> { new DilemmaEffect_GtSale() }
                    };
                case NpcGiveTake.TheftKey:
                    return new CampAsk
                    {
                        key = key, label = "CC_GiveTake_Theft_Grant".Translate(), once = true, theyAsk = true,
                        outcomes = Lines("CC_GiveTake_Theft_Done"), refuseLabel = "CC_GiveTake_Theft_Refuse".Translate(), refused = Lines("CC_GiveTake_Theft_Refused"),
                        tension = 4f, warm = 0, refuseTension = -4f,
                        effects = new List<DilemmaEffect> { new DilemmaEffect_GtReturnStolen() }
                    };
                default:
                    return null;
            }
        }
    }

    public partial class Camp
    {
        // ---------------- Their letters ----------------

        /// <summary>A request of the give and take sent by letter (as CampRequests.Request does, with this camp's numbers); false when it can't be asked now.</summary>
        private bool GtAsk(string key, string title, string text, Pawn speaker, int count, string thing, float days = 1f)
        {
            if (!ColonyCouncil.Tell.CanAsk) return false;
            var ask = AskByKey(key);
            if (ask == null || AskBlocked(ask) != null) return false;
            var who = AskColonist(ask);
            string words = Text(TextVariants.Vary(text), speaker ?? Speaker, who, count, thing);
            if (words.NullOrEmpty()) return false;
            Ask("request", Text(title), words, speaker ?? Speaker, days, key);
            lastRequestDay = GenDate.DaysPassed;
            return true;
        }

        // ---------------- Help asked: food, medicine (C, point 12) ----------------

        /// <summary>The meals the colony could give: cooked meals in its stores.</summary>
        private int ColonyMeals() => PlaySpots.Meals(map).Sum(t => t.stackCount);

        /// <summary>The medicine in the colony's stores.</summary>
        private int ColonyMedicine() => DilemmaEffect_Consume.Medicine(map).Sum(t => t.stackCount);

        /// <summary>
        /// Short of food for hours on end with their own work not enough, they ask the colony for a day's meals (once a stay);
        /// one of theirs hurt with no medicine of their own and a healer to use it, they ask for some (once a stay).
        /// </summary>
        private void AsksHour(List<Pawn> here)
        {
            foodShortHours = FoodShort >= NpcGiveTakeMath.AskFoodFrom ? foodShortHours + 1 : 0;
            int adults = here.Count(p => !p.DevelopmentalStage.Juvenile());
            int want = NpcGiveTakeMath.MealsToAsk(adults, here.Count - adults);
            if (NpcGiveTakeMath.AsksFood(FoodShort, foodShortHours, asksMade.Contains(NpcGiveTake.FoodKey) || foodAskMeals > 0, ColonyMeals(), want))
            {
                foodAskMeals = want;
                var say = here.FirstOrDefault(p => p == leader) ?? Speaker;
                if (GtAsk(NpcGiveTake.FoodKey, "CC_GiveTake_Food_Title", "CC_GiveTake_Food_Ask", say, want, null))
                    NpcGiveTake.Say(say, "askfood", 0.7f);
                else foodAskMeals = 0;
                return;
            }
            var hurt = here.Where(p => p.health != null && p.health.HasHediffsNeedingTend()).ToList();
            if (hurt.Count == 0) return;
            int meds = NpcGiveTakeMath.MedicineToAsk(hurt.Count);
            bool healer = hurt.Any(p => Healer(p) != null);
            if (healer && NpcGiveTakeMath.AsksMedicine(hurt.Count, OwnMedicine() != null || expectMed > 0, ColonyMedicine(), asksMade.Contains(NpcGiveTake.MedicineKey) || medAskCount > 0, meds))
            {
                medAskCount = meds;
                var who = Healer(hurt[0]);
                if (!GtAsk(NpcGiveTake.MedicineKey, "CC_GiveTake_Medicine_Title", "CC_GiveTake_Medicine_Ask", who, meds, hurt[0].LabelShort)) medAskCount = 0;
            }
        }

        /// <summary>Their food asked for and refused: they're desperate sooner (NpcGiveTakeMath.Desperate).</summary>
        private bool FoodRefused => asksMade.Contains(NpcGiveTake.FoodKey) && !foodGiven;

        /// <summary>Logs to buy for their fires: the letter, with what they'd pay at the wood's worth.</summary>
        private void AskToBuyWood(int count)
        {
            int price = NpcGiveTakeMath.WoodPrice(count, ThingDefOf.WoodLog.BaseMarketValue);
            woodBuyCount = count;
            woodBuyPrice = price;
            woodAskDay = GenDate.DaysPassed;
            var say = Up().FirstOrDefault();
            if (GtAsk(NpcGiveTake.WoodKey, "CC_GiveTake_Wood_Title", "CC_GiveTake_Wood_Ask", say, count, price.ToString()))
                NpcGiveTake.Say(say, "wood", 0.6f);
            else woodBuyCount = woodBuyPrice = 0;
        }

        /// <summary>A letter about the wood answered either way: asked again tomorrow at the soonest.</summary>
        internal void WoodAnswered() => woodBuyCount = 0;

        /// <summary>What they can't carry offered for sale, by letter.</summary>
        private void OfferSale(Pawn say)
        {
            if (!GtAsk(NpcGiveTake.SaleKey, "CC_GiveTake_Sale_Title", "CC_GiveTake_Sale_Ask", say, salePrice, saleWords, 0.6f))
            {
                // No letter now: what they can't carry is left as before, said so.
                var rest = SaleGoods();
                saleIds.Clear();
                if (rest.Count > 0) Note(Text("CC_GiveTake_Leave", say, null, rest.Sum(t => t.stackCount), saleWords), MessageTypeDefOf.NeutralEvent, Importance.Flavor, rest[0]);
            }
        }

        // ---------------- Hands offered: the harvest (C, point 12) ----------------

        /// <summary>
        /// At nine in the morning, an offer to help bring in the colony's harvest: the colony's growers behind with a ripe crop (CampLand.HarvestBehind),
        /// and a camp with hands to spare that is warm to the colony (NpcGiveTakeMath.OffersHarvest), half the mornings it would.
        /// </summary>
        private void HarvestOfferHour()
        {
            if (harvestOffered || GenLocalDate.HourOfDay(map) != 9 || !ColonyCouncil.Tell.CanAsk) return;
            var up = Up();
            var traits = up.Select(NpcRhythms.TraitsOf).ToList();
            int warm = warmth?.Values.Sum() ?? 0;
            if (!NpcGiveTakeMath.OffersHarvest(CampLand.HarvestBehind(map), up.Count(p => p != trader && !p.WorkTypeIsDisabled(WorkTypeDefOf.Growing)), DaysHere, tension, warm,
                    traits.Any(t => t.kind), traits.Any(t => t.industry >= 1), kind.needs == "harvest", harvestOffered))
                return;
            if (!Rand.Chance(NpcGiveTakeMath.HarvestOfferChance)) return;
            harvestOffered = true;
            var say = up.FirstOrDefault(p => p == leader) ?? up.FirstOrDefault();
            if (GtAsk(NpcGiveTake.HarvestKey, "CC_GiveTake_Harvest_Title", "CC_GiveTake_Harvest_Ask", say, NpcGiveTakeMath.HarvestHands, null, 0.5f))
                NpcGiveTake.Say(say, "harvest", 0.6f);
        }

        /// <summary>Their help with the harvest is on: a ripe crop of the colony's for this one of them, two of them at it, by day.</summary>
        private Job HarvestHelpJob(Pawn p)
        {
            if (harvestUntil < 0 || Now > harvestUntil || p == trader || p.WorkTypeIsDisabled(WorkTypeDefOf.Growing)) return null;
            if (Here.Count(o => o != p && ServingOf(o) == CampNeed.Help) >= NpcGiveTakeMath.HarvestHands) return null;
            foreach (var plant in CampLand.Crops(map).Where(x => x.Spawned && x.HarvestableNow && map.designationManager.DesignationOn(x) == null)
                         .OrderBy(x => x.Position.DistanceToSquared(p.Position)).Take(20))
            {
                if (Here.Any(o => o != p && o.CurJob != null && o.CurJob.targetA.Thing == plant)) continue;
                if (!p.CanReserveAndReach(plant, PathEndMode.Touch, Danger.Some) || KeepOut.KeptFrom(p, plant.Position)) continue;
                return JobMaker.MakeJob(NpcGiveTakeDefOf.Rimfolk_CampHelpReap, plant);
            }
            return null;
        }

        /// <summary>A crop of the colony's brought in, as the game harvests one: what it yields left where it grew for the colony's haulers.</summary>
        private void HelpReaped(Pawn p, Plant plant)
        {
            if (plant == null || !plant.Spawned || !plant.HarvestableNow || p == null || !p.Position.InHorDistOf(plant.Position, 2f)) return;
            var def = plant.def.plant.harvestedThingDef;
            int n = plant.YieldNow();
            var cell = plant.Position;
            plant.PlantCollected(p, PlantDestructionMode.Cut);
            if (def != null && n > 0)
            {
                var t = ThingMaker.MakeThing(def);
                t.stackCount = n;
                if (GenPlace.TryPlaceThing(t, cell, map, ThingPlaceMode.Near, out var put)) put?.SetForbidden(false, false);
            }
            harvestReaped++;
            if (harvestReaped % 10 == 1) NpcGiveTake.Say(p, "reaping", 0.5f);
        }

        /// <summary>Their hours at the harvest over: what they brought in told, and the colony in their debt.</summary>
        private void HarvestHelpOver()
        {
            if (harvestUntil < 0 || Now <= harvestUntil) return;
            harvestUntil = -1;
            if (harvestReaped <= 0) return;
            var by = Up().FirstOrDefault();
            Note(Text("CC_GiveTake_HarvestOver", by, null, harvestReaped), MessageTypeDefOf.PositiveEvent, Importance.Notable, by);
            FactionMemory.Note(faction, "aid", null, 6);
            foreach (var c in map.mapPawns.FreeColonistsSpawned.Where(c => !c.Dead && !c.WorkTypeIsDisabled(WorkTypeDefOf.Growing)).Take(4))
                CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_Helped);
        }

        // ---------------- A rare theft (C, point 12) ----------------

        /// <summary>
        /// Now and then (NpcGiveTakeMath.TheftChanceHour) one of them who is greedy, a kleptomaniac, or desperate for food sets
        /// out to take a little from the colony's stores: food when hungry, else silver, medicine or something small of worth.
        /// Once a stay, never at the light mark, never by a camp at odds with the colony.
        /// </summary>
        private void TheftHour(List<Pawn> here)
        {
            if (stole || filcher != null || Hostile || tension >= 70f) return;
            bool desperate = NpcGiveTakeMath.Desperate(FoodShort, FoodRefused);
            Pawn who = null;
            float chance = 0f;
            foreach (var p in here)
            {
                if (p.DevelopmentalStage.Juvenile() || p.Downed || p.InMentalState || p == leader || !p.Awake()) continue;
                float c = NpcGiveTakeMath.TheftChanceHour(NpcRhythms.TraitsOf(p).greedy, NpcGiveTake.Klepto(p), desperate, NpcGiveTake.Mark, DaysHere, stole);
                if (c > chance)
                {
                    chance = c;
                    who = p;
                }
            }
            if (who == null || !Rand.Chance(chance)) return;
            var target = FilchTarget(who, desperate);
            if (target == null) return;
            filcher = who;
            filchTarget = target;
        }

        /// <summary>A small stack in the colony's stores within their reach: food when they're hungry, else silver, medicine or something small of worth.</summary>
        private Thing FilchTarget(Pawn p, bool food)
        {
            Thing best = null;
            float bestScore = float.MinValue;
            foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
            {
                if (!t.Spawned || t.def.category != ThingCategory.Item || t is Corpse || t is MinifiedThing || !StoreUtility.IsInAnyStorage(t)) continue;
                if (!t.Position.InHorDistOf(center, 70f) || t.Position.Fogged(map) || KeepOut.KeptFrom(p, t.Position) || !InColonysOwnStore(t)) continue;
                bool edible = t.def.IsNutritionGivingIngestible && t.def.ingestible != null && !t.def.IsDrug && t.def.ingestible.preferability >= FoodPreferability.RawTasty;
                bool worth = t.def == ThingDefOf.Silver || t.def.IsMedicine || t.def.stackLimit > 1 && t.def.BaseMarketValue >= 2f && t.GetStatValue(StatDefOf.Mass) <= 1f;
                if (food ? !edible : !worth || edible) continue;
                float score = (food ? 0f : t.def == ThingDefOf.Silver ? 20f : t.def.IsMedicine ? 10f : 0f) - t.Position.DistanceTo(center) * 0.2f;
                if (score <= bestScore || !p.CanReserveAndReach(t, PathEndMode.Touch, Danger.Some)) continue;
                best = t;
                bestScore = score;
            }
            return best;
        }

        /// <summary>
        /// In one of the colony's own stores (a stockpile, or a shelf the colony built) and nobody else's: never a camp's goods
        /// on a shelf of theirs, or a thing a camp calls its own wherever it lies.
        /// </summary>
        private bool InColonysOwnStore(Thing t)
        {
            var parent = t.Position.GetSlotGroup(map)?.parent;
            if (!(parent is Zone || parent is Thing b && b.Faction == Faction.OfPlayer)) return false;
            var camps = CampTracker.Instance?.All;
            return camps == null || !camps.Any(c => c != null && c.Owns(t));
        }

        /// <summary>The one about to take something walks over to it; given up when it is gone or out of reach.</summary>
        private Job FilchJob(Pawn p)
        {
            var t = filchTarget;
            if (t == null || t.Destroyed || !t.Spawned || !InColonysOwnStore(t) || MapFacts.ThreatOn(map) || !p.CanReserveAndReach(t, PathEndMode.Touch, Danger.Some))
            {
                filcher = null;
                filchTarget = null;
                return null;
            }
            return JobMaker.MakeJob(NpcGiveTakeDefOf.Rimfolk_CampFilch, t);
        }

        /// <summary>
        /// Taken: a little of the stack into their pack, theirs now; seen and told at once, the letter asking whether to ask
        /// for it back (NpcGiveTake.TheftKey).
        /// </summary>
        private void Filched(Pawn p, Thing t)
        {
            filcher = null;
            filchTarget = null;
            if (t == null || t.Destroyed || !t.Spawned || p?.inventory == null || !p.Position.InHorDistOf(t.Position, 2.5f)) return;
            int n = NpcGiveTakeMath.TheftCount(t.stackCount, t.def.BaseMarketValue);
            if (n <= 0) return;
            var part = t.SplitOff(n);
            if (!p.inventory.innerContainer.TryAdd(part))
            {
                if (!part.Spawned) GenPlace.TryPlaceThing(part, p.Position, map, ThingPlaceMode.Near);
                return;
            }
            stole = true;
            thief = p;
            stolenDef = part.def;
            stolenCount = n;
            string what = GenLabel.ThingLabel(part.def, part.Stuff, n);
            string words = Text(TextVariants.Vary("CC_GiveTake_Theft_Seen"), p, null, n, what);
            if (!GtAsk(NpcGiveTake.TheftKey, "CC_GiveTake_Theft_Title", "CC_GiveTake_Theft_Ask", p, n, what))
                Note(words, MessageTypeDefOf.NegativeEvent, Importance.Notable, p, true);
        }

        /// <summary>Asked back: the one who took it carries it to the colony's gate and sets it down (CampCarry); false when they can't.</summary>
        internal bool ReturnStolen()
        {
            var p = thief;
            if (p == null || p.Dead || !p.Spawned || p.Map != map || stolenDef == null) return false;
            var inv = p.inventory?.innerContainer;
            var have = inv?.FirstOrDefault(t => t.def == stolenDef);
            if (have == null) return false;
            var back = inv.Take(have, Math.Min(stolenCount, have.stackCount));
            if (back == null) return false;
            if (BringFound(back)) return true;
            // Nobody free to carry it: set down where they stand, the colony's again.
            if (GenPlace.TryPlaceThing(back, p.Position, map, ThingPlaceMode.Near, out var put)) put?.SetForbidden(false, false);
            return true;
        }
    }

    // ---------------- The answers' effects ----------------

    /// <summary>A day's meals from the colony's stores carried to the camp (NpcGiveTake.FoodKey).</summary>
    public class DilemmaEffect_GtFood : DilemmaEffect
    {
        private static Camp CampOf(DilemmaContext ctx) => CampTracker.About(ctx, x => x.foodAskMeals > 0);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            sheet.Goods(-1, "CC_GiveTake_Meals".Translate().Resolve(), c.foodAskMeals, "meals");
            sheet.Play("CC_Impact_CarryCamp".Translate(ctx.a?.LabelShort ?? "CC_Impact_Someone".Translate().Resolve(), c.Label).Resolve());
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c?.map == null) return "CC_CampAsk_NotNow".Translate();
            return PlaySpots.Meals(c.map).Sum(t => t.stackCount) < c.foodAskMeals ? "CC_Dilemma_NotEnough".Translate(c.foodAskMeals, "CC_GiveTake_Meals".Translate()).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            c.foodGiven = true;
            // apart: a colonist carries the meals over to the camp, where one of them takes them.
            CampAnswers.Carry(c, "meals", c.foodAskMeals, ctx.a, "CC_GiveTake_FoodLabel".Translate(c.Label.Named("NAME")).Resolve());
        }
    }

    /// <summary>Medicine from the colony's stores carried to the camp, for their healer (NpcGiveTake.MedicineKey).</summary>
    public class DilemmaEffect_GtMedicine : DilemmaEffect
    {
        private static Camp CampOf(DilemmaContext ctx) => CampTracker.About(ctx, x => x.medAskCount > 0);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            sheet.Goods(-1, "CC_Dilemma_Medicine".Translate().Resolve(), c.medAskCount, "medicine");
            sheet.Play("CC_Impact_CarryCamp".Translate(ctx.a?.LabelShort ?? "CC_Impact_Someone".Translate().Resolve(), c.Label).Resolve());
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c?.map == null) return "CC_CampAsk_NotNow".Translate();
            return DilemmaEffect_Consume.Medicine(c.map).Sum(t => t.stackCount) < c.medAskCount ? "CC_Dilemma_NotEnough".Translate(c.medAskCount, "CC_Dilemma_Medicine".Translate()).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            c.expectMed += c.medAskCount;
            c.expectUntil = Find.TickManager.TicksGame + GenDate.TicksPerDay;
            // apart: a colonist carries the medicine over to the camp, where one of them takes it.
            CampAnswers.Carry(c, "medicine", c.medAskCount, ctx.a, "CC_GiveTake_MedicineLabel".Translate(c.Label.Named("NAME")).Resolve());
        }
    }

    /// <summary>Logs from the colony's stores carried to the camp, and their silver set down by the colony's gate (NpcGiveTake.WoodKey).</summary>
    public class DilemmaEffect_GtWood : DilemmaEffect
    {
        private static Camp CampOf(DilemmaContext ctx) => CampTracker.About(ctx, x => x.woodBuyCount > 0);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            sheet.Goods(-1, ThingDefOf.WoodLog, c.woodBuyCount);
            sheet.Silver(c.woodBuyPrice);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c?.map == null) return "CC_CampAsk_NotNow".Translate();
            return VarietyUtil.InStores(c.map, ThingDefOf.WoodLog) < c.woodBuyCount ? "CC_Dilemma_NotEnough".Translate(c.woodBuyCount, ThingDefOf.WoodLog.label).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            int logs = c.woodBuyCount, price = c.woodBuyPrice;
            c.expectWood += logs;
            c.expectUntil = Find.TickManager.TicksGame + GenDate.TicksPerDay;
            c.WoodAnswered();
            // apart: a colonist carries the logs over to the camp, where one of them takes them.
            CampAnswers.Carry(c, "wood", logs, ctx.a, "CC_GiveTake_WoodLabel".Translate(c.Label.Named("NAME")).Resolve());
            // Their silver carried to the colony's gate by one of them; set down by their share spot if nobody can go.
            if (!c.StartBring(ThingDefOf.Silver, price)) c.GiveGoods("silver", price, null);
        }
    }

    /// <summary>Their offer to help with the colony's harvest taken up: two of them at the ripe crops for the hours they gave (NpcGiveTake.HarvestKey).</summary>
    public class DilemmaEffect_GtHarvest : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampTracker.About(ctx);
            if (c == null) return;
            sheet.Play("CC_GiveTake_Impact_Harvest".Translate(c.Label.Named("NAME"), NpcGiveTakeMath.HarvestHands.Named("HANDS")).Resolve());
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampTracker.About(ctx);
            if (c == null) return;
            c.harvestUntil = Find.TickManager.TicksGame + NpcGiveTakeMath.HarvestHours * GenDate.TicksPerHour;
            c.harvestReaped = 0;
        }
    }

    /// <summary>What they can't carry bought: the silver carried to the camp, the goods the colony's to fetch (NpcGiveTake.SaleKey).</summary>
    public class DilemmaEffect_GtSale : DilemmaEffect
    {
        private static Camp CampOf(DilemmaContext ctx) => CampTracker.About(ctx, x => x.salePrice > 0);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            sheet.Silver(-c.salePrice);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c?.map == null || c.SaleGoods().Count == 0) return "CC_CampAsk_NotNow".Translate();
            return CampAnswers.Silver(c.map) < c.salePrice ? "CC_Dilemma_NotEnough".Translate(c.salePrice, ThingDefOf.Silver.label).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            if (c == null) return;
            if (!CampAnswers.Pay(c, c.salePrice, ctx.a)) return;
            c.Sold();
        }
    }

    /// <summary>What one of them took, asked back: carried to the colony's gate by the one who took it (NpcGiveTake.TheftKey).</summary>
    public class DilemmaEffect_GtReturnStolen : DilemmaEffect
    {
        private static Camp CampOf(DilemmaContext ctx) => CampTracker.About(ctx, x => x.stole && x.stolenDef != null);

        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var c = CampOf(ctx);
            if (c?.stolenDef == null) return;
            sheet.Goods(1, c.stolenDef, c.stolenCount);
        }

        public override string Unavailable(DilemmaContext ctx)
        {
            var c = CampOf(ctx);
            var p = c?.thief;
            return p == null || p.Dead || !p.Spawned || p.Map != c.map ? "CC_GiveTake_ThiefGone".Translate().ToString() : null;
        }

        public override void Apply(DilemmaContext ctx) => CampOf(ctx)?.ReturnStolen();
    }
}
