using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The content round 8's happenings between two of the colony's people (docs/content-round-8-gods-council.md, R8G-6 to
    /// R8G-8), in the frame of the gods between them (Between.cs): the best meal carried to the one who carried you out of a
    /// fight, a meal carried in the night to one going hungry, and a cat that catches the rat in the stores. Each is played out
    /// on the map (walks, a meal carried and eaten, a cat's hunt), ends in the game's own opinions of each other, and names no
    /// god in its words. Shared look-ups are in <see cref="R8GBetween"/>. Nobody is hurt.
    /// </summary>
    public static class R8GBetween
    {
        /// <summary>A meal in the stores the giver can reach, the best first (any mod's meal, by how much people like it).</summary>
        public static Thing BestMeal(Map map, Pawn giver) =>
            map?.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree)
                .Where(t => t.Spawned && t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer) && t.def.IsNutritionGivingIngestible && t.def.ingestible.IsMeal
                            && (giver == null || giver.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some)))
                .OrderByDescending(t => t.def.ingestible.preferability).FirstOrDefault();

        /// <summary>A meal of the best kind (fine or better).</summary>
        public static bool Fine(Thing meal) => meal?.def?.ingestible != null && meal.def.ingestible.preferability >= FoodPreferability.MealFine;

        /// <summary>The meal carried to a cell, lying there now, or null.</summary>
        public static Thing MealAt(Map map, IntVec3 at, ThingDef def) =>
            map == null || !at.IsValid || def == null ? null : at.GetThingList(map).FirstOrDefault(t => t.def == def && t.Spawned);

        /// <summary>They eat it there (the game's own eating), one portion; through the frame's one door, so never one held.</summary>
        public static bool Eat(Pawn p, Thing meal)
        {
            if (p == null || meal == null || !meal.Spawned || p.needs?.food == null) return false;
            var j = JobMaker.MakeJob(JobDefOf.Ingest, meal);
            j.count = 1;
            return OwnHappenings.Job(p, j);
        }
    }

    /// <summary>
    /// A good turn repaid (OwnHappening.DucatRepaid): one of the colony carried out of a fight by another (the game's own
    /// "rescued me"), up and about again, takes the best meal in the stores to the one who carried them, at supper time, and
    /// stands with them while they eat it. A debt paid is gold set moving again, the Restless Gold's believers say.
    /// </summary>
    public class DucatRepaid : BetweenKind
    {
        public override OwnHappening H => OwnHappening.DucatRepaid;

        private static ThoughtDef Rescued => DefDatabase<ThoughtDef>.GetNamedSilentFail("RescuedMe");

        /// <summary>One of the colony carried out lately by another of it, both free now: the one carried and the one who carried them.</summary>
        public static (Pawn carried, Pawn carrier) Pair(Map map)
        {
            var def = Rescued;
            if (def == null) return (null, null);
            var people = OwnBetween.People(map).Where(p => OwnBetween.Grown(p) && OwnBetween.FreeNow(p)).ToList();
            foreach (var a in people.InRandomOrder())
            {
                var mem = a.needs?.mood?.thoughts?.memories?.Memories;
                if (mem == null) continue;
                foreach (var m in mem)
                {
                    if (m?.def != def || m.otherPawn == null || m.age > OwnHappeningsMath.RepaidWithinDays * GenDate.TicksPerDay) continue;
                    var b = people.FirstOrDefault(p => p == m.otherPawn);
                    if (b != null && b != a) return (a, b);
                }
            }
            return (null, null);
        }

        public override void Hourly(OwnHappeningsBook b, God g, Map map, int now)
        {
            int hour = OwnHappenings.Hour(map);
            if (hour < OwnHappeningsMath.RepaidFrom || hour > OwnHappeningsMath.RepaidTo) return;
            var (x, y) = Pair(map);
            var meal = x == null ? null : R8GBetween.BestMeal(map, x);
            var t = OwnHappeningsMath.RepaidTrigger(x != null, y != null, meal != null, R8GBetween.Fine(meal));
            if (!OwnHappenings.Calls(b, H, t, g, map, now)) return;
            Begin(b, g, map, x, y, meal);
        }

        private static bool Begin(OwnHappeningsBook b, God g, Map map, Pawn carried, Pawn carrier, Thing meal)
        {
            if (carried == null || carrier == null || meal == null) return false;
            var beside = OwnHappenings.Beside(map, carrier.Position, carried);
            if (!beside.IsValid || !OwnHappenings.Carry(carried, meal, beside, 1)) return false;
            var s = OwnBetween.Begin(b, OwnHappening.DucatRepaid, g, map, beside, carried, carrier, 3f);
            s.thing = meal;
            s.word = meal.def.defName;
            s.stage = 1;
            return true;
        }

        public override void Step(OwnHappeningsBook b, BetweenScene s, int now)
        {
            var map = s.map;
            var g = s.God;
            var carried = s.a;
            var carrier = s.b;
            if (!OwnBetween.Still(carried, map) || !OwnBetween.Still(carrier, map))
            {
                s.stage = -1;
                return;
            }
            var def = s.word.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(s.word);
            if (s.stage == 1)
            {
                bool walking = carried.CurJobDef == JobDefOf.HaulToCell || carried.CurJobDef == JobDefOf.Goto;
                var meal = R8GBetween.MealAt(map, s.at, def);
                if (!walking && meal != null)
                {
                    // The meal is down beside them: the one who carried them out comes over and eats it there, the other standing with them.
                    if (!carrier.Position.InHorDistOf(s.at, 2.5f)) OwnBetween.Send(carrier, map, s.at, 1f, 1);
                    s.thing = meal;
                    s.stage = 2;
                    OwnBetween.Wait(s, 120);
                    return;
                }
                if (now > s.until) s.stage = -1;
                OwnBetween.Wait(s, 120);
                return;
            }
            if (s.stage == 2)
            {
                var meal = s.thing;
                if (meal == null || meal.Destroyed || !meal.Spawned)
                {
                    s.stage = -1;
                    return;
                }
                bool there = carrier.Position.InHorDistOf(meal.Position, 2.5f) && carrier.CurJobDef != JobDefOf.Goto;
                if (there && carried.Position.InHorDistOf(carrier.Position, 4f) && Together.Can(carried, carrier))
                {
                    string label = Find.ActiveLanguageWorker.WithIndefiniteArticle(meal.LabelNoCount);
                    OwnBetween.Say(carried, H, "give", g, carrier, label.Named("FOOD"));
                    OwnBetween.Say(carrier, H, "take", g, carried);
                    R8GBetween.Eat(carrier, meal);
                    OwnHappenings.Stand(carried, carrier.Position, 900);
                    OwnHappenings.Glow(map, meal.Position, new Color(1f, 0.85f, 0.4f), 3, 0.6f, 0.3f);
                    OwnBetween.End(H, BetweenOutcome.Kind, carrier, carried, null, null, label.Named("FOOD"));
                    OwnBetween.Card(H, g, map, carrier.Position, false, null, carried.Named("A"), carrier.Named("B"), label.Named("FOOD"));
                    OwnBetween.Book(H, g, map, carrier.Position, GodActKind.Blessing, carried, carrier.LabelShort.Named("OTHER"), label.Named("FOOD"));
                    s.stage = -1;
                    return;
                }
                if (!there && carrier.CurJobDef != JobDefOf.Goto) OwnBetween.Send(carrier, map, meal.Position, 1f, 1);
                if (now > s.until) s.stage = -1;
                OwnBetween.Wait(s, 120);
            }
        }

        public override string Fire(OwnHappeningsBook b, God g, Map map)
        {
            var (x, y) = Pair(map);
            if (x == null)
            {
                var two = OwnBetween.People(map).Where(OwnBetween.Grown).Take(2).ToList();
                if (two.Count < 2) return "two grown of the colony are needed.";
                x = two[0];
                y = two[1];
            }
            var meal = R8GBetween.BestMeal(map, x);
            if (meal == null) return "a meal in the stores is needed.";
            return Begin(b, g, map, x, y, meal) ? x.LabelShort + " carries " + meal.LabelNoCount + " to " + y.LabelShort + "." : x.LabelShort + " can't carry it there.";
        }
    }

    /// <summary>
    /// Fed in the night (OwnHappening.UndertowHunger): in a hungry time, one of the colony going hungry (the game's own
    /// malnutrition) is awake in the night; another, still fed, takes a meal from what is left in the stores to them and stands
    /// by while they eat it. A dark at the edge of the light draws back when the meal comes. The Hunger is never named.
    /// </summary>
    public class UndertowHunger : BetweenKind
    {
        public override OwnHappening H => OwnHappening.UndertowHunger;

        private static float Hungry(Pawn p) => HediffDefOf.Malnutrition == null ? 0f : p?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Malnutrition)?.Severity ?? 0f;

        /// <summary>The hungriest of the colony awake now, and another, not going hungry, free to carry a meal.</summary>
        public static (Pawn hungry, Pawn giver) Pair(Map map)
        {
            var people = OwnBetween.People(map);
            var hungry = people.Where(p => Hungry(p) >= OwnHappeningsMath.HungerFrom).OrderByDescending(Hungry).FirstOrDefault();
            if (hungry == null) return (null, null);
            var giver = people.Where(p => p != hungry && OwnBetween.Grown(p) && OwnBetween.FreeNow(p) && Hungry(p) < OwnHappeningsMath.HungerFrom)
                .OrderByDescending(p => OwnBetween.Opinion(p, hungry)).FirstOrDefault();
            return (hungry, giver);
        }

        public override void Hourly(OwnHappeningsBook b, God g, Map map, int now)
        {
            if (!OwnHappeningsMath.HungerHour(OwnHappenings.Hour(map))) return;
            var (x, y) = Pair(map);
            var meal = y == null ? null : R8GBetween.BestMeal(map, y);
            var t = OwnHappeningsMath.HungerTrigger(OwnHappenings.FoodDays(map), Hungry(x), meal != null, y != null);
            if (!OwnHappenings.Calls(b, H, t, g, map, now)) return;
            Begin(b, g, map, x, y, meal);
        }

        private static bool Begin(OwnHappeningsBook b, God g, Map map, Pawn hungry, Pawn giver, Thing meal)
        {
            if (hungry == null || giver == null || meal == null) return false;
            var beside = OwnHappenings.Beside(map, hungry.Position, giver);
            if (!beside.IsValid || !OwnHappenings.Carry(giver, meal, beside, 1)) return false;
            // A darkness at the edge of the light round the one going hungry, drawing back once the meal is there.
            OwnHappenings.Motes(map, hungry.DrawPos, OwnHappenings.GrayTwinkle, new Color(0.15f, 0.12f, 0.2f), 5, 1.4f);
            var s = OwnBetween.Begin(b, OwnHappening.UndertowHunger, g, map, beside, hungry, giver, 3f);
            s.word = meal.def.defName;
            s.stage = 1;
            return true;
        }

        public override void Step(OwnHappeningsBook b, BetweenScene s, int now)
        {
            var map = s.map;
            var g = s.God;
            var hungry = s.a;
            var giver = s.b;
            if (hungry == null || hungry.Dead || !hungry.Spawned || hungry.Map != map || !OwnBetween.Still(giver, map))
            {
                s.stage = -1;
                return;
            }
            var def = s.word.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(s.word);
            bool walking = giver.CurJobDef == JobDefOf.HaulToCell || giver.CurJobDef == JobDefOf.Goto;
            var meal = R8GBetween.MealAt(map, s.at, def);
            if (!walking && meal != null && giver.Position.InHorDistOf(hungry.Position, 4f) && Together.Can(giver, hungry))
            {
                string label = Find.ActiveLanguageWorker.WithIndefiniteArticle(meal.LabelNoCount);
                OwnBetween.Say(giver, H, "bring", g, hungry, label.Named("FOOD"));
                OwnBetween.Say(hungry, H, "thanks", g, giver);
                R8GBetween.Eat(hungry, meal);
                OwnHappenings.Stand(giver, hungry.Position, 900);
                OwnBetween.End(H, BetweenOutcome.Kind, hungry, giver, null, null, label.Named("FOOD"));
                OwnBetween.Card(H, g, map, hungry.Position, false, null, hungry.Named("A"), giver.Named("B"), label.Named("FOOD"));
                OwnBetween.Book(H, g, map, hungry.Position, GodActKind.Blessing, giver, hungry.LabelShort.Named("OTHER"), label.Named("FOOD"));
                s.stage = -1;
                return;
            }
            if (!walking && meal != null && !giver.Position.InHorDistOf(hungry.Position, 4f)) OwnBetween.Send(giver, map, hungry.Position, 1f, 2);
            if (now > s.until) s.stage = -1;
            OwnBetween.Wait(s, 120);
        }

        public override string Fire(OwnHappeningsBook b, God g, Map map)
        {
            var (x, y) = Pair(map);
            if (x == null)
            {
                var two = OwnBetween.People(map).Where(OwnBetween.Grown).Take(2).ToList();
                if (two.Count < 2) return "two grown of the colony are needed.";
                x = two[0];
                y = two[1];
            }
            if (y == null) return "nobody free and fed to carry a meal.";
            var meal = R8GBetween.BestMeal(map, y);
            if (meal == null) return "a meal in the stores is needed.";
            return Begin(b, g, map, x, y, meal) ? y.LabelShort + " carries " + meal.LabelNoCount + " to " + x.LabelShort + " in the night." : y.LabelShort + " can't carry it there.";
        }
    }

    /// <summary>
    /// The cat in the stores (OwnHappening.MogMouser): a rat or another small wild beast gets onto the colony's ground, into
    /// the stores most of all; a cat of the colony's goes after it (the game's own hunting) and catches it. The one who keeps
    /// the cat (its master, else one who holds the Keeper of the Threshold, else the cook) and one who would rather it were
    /// kept out of the stores come to look. A cat kept kindly keeps the rats down, her believers say.
    /// </summary>
    public class MogMouser : BetweenKind
    {
        public override OwnHappening H => OwnHappening.MogMouser;

        /// <summary>It bursts when it dies (the game's boomrat and boomalope, a mod's beast of the kind): its death is a blast.</summary>
        public static bool Bursts(Pawn p) => (p?.RaceProps?.deathAction?.workerClass?.Name.IndexOf("Explosion", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;

        /// <summary>A small wild beast on the colony's home ground (not a cat) that a cat may take (OwnHappeningsMath.MouserPrey), in the stores first.</summary>
        public static Pawn Vermin(Map map, out bool inStores)
        {
            inStores = false;
            if (map == null) return null;
            var home = map.areaManager.Home;
            var v = map.mapPawns.AllPawnsSpawned.Where(p => p.RaceProps?.Animal == true && p.Faction == null && !p.Dead && !p.Downed && !PawnGods.IsCat(p)
                                                            && OwnHappeningsMath.MouserPrey(p.BodySize, p.RaceProps.canBePredatorPrey, Bursts(p))
                                                            && home[p.Position] && !p.Position.Fogged(map))
                .OrderByDescending(p => map.zoneManager.ZoneAt(p.Position) is Zone_Stockpile ? 1 : 0).FirstOrDefault();
            if (v != null) inStores = map.zoneManager.ZoneAt(v.Position) is Zone_Stockpile;
            return v;
        }

        /// <summary>The one who keeps the cat: its master, else one who holds her, else the colony's cook; and one to grumble at it.</summary>
        public static (Pawn keeper, Pawn other) Two(Map map, Pawn cat, God g)
        {
            var people = OwnBetween.People(map).Where(p => OwnBetween.Grown(p) && OwnBetween.FreeNow(p)).ToList();
            var master = cat?.playerSettings?.Master;
            var keeper = people.FirstOrDefault(p => p == master) ?? OwnBetween.Believer(people, g)
                         ?? people.OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Cooking)?.Level ?? 0).FirstOrDefault();
            if (keeper == null) return (null, null);
            var other = OwnBetween.Doubter(people.Where(p => p != keeper)) ?? people.Where(p => p != keeper).OrderBy(p => OwnBetween.Opinion(p, keeper)).FirstOrDefault();
            return (keeper, other);
        }

        public override void Hourly(OwnHappeningsBook b, God g, Map map, int now)
        {
            var rat = Vermin(map, out bool stores);
            if (rat == null) return;
            var cat = OwnHappenings.ColonyCat(map, rat.Position);
            var (keeper, other) = cat == null ? (null, null) : Two(map, cat, g);
            var t = OwnHappeningsMath.MouserTrigger(true, stores, cat != null, keeper != null && other != null);
            if (!OwnHappenings.Calls(b, H, t, g, map, now)) return;
            Begin(b, g, map, rat, cat, keeper, other);
        }

        private static bool Begin(OwnHappeningsBook b, God g, Map map, Pawn rat, Pawn cat, Pawn keeper, Pawn other)
        {
            if (rat == null || cat == null || keeper == null || other == null || cat.jobs == null) return false;
            try
            {
                var hunt = JobMaker.MakeJob(JobDefOf.PredatorHunt, rat);
                hunt.killIncappedTarget = true;
                cat.jobs.StartJob(hunt, JobCondition.InterruptForced);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("gods between: the cat in the stores", e);
                return false;
            }
            var s = OwnBetween.Begin(b, OwnHappening.MogMouser, g, map, rat.Position, keeper, other, OwnHappeningsMath.MouserHours + 2f);
            s.c = cat;
            s.thing = rat;
            s.word = rat.KindLabel;
            s.stage = 1;
            s.next = OwnBetween.Now + 120;
            return true;
        }

        public override void Step(OwnHappeningsBook b, BetweenScene s, int now)
        {
            var map = s.map;
            var g = s.God;
            var cat = s.c;
            var rat = s.thing as Pawn;
            if (cat == null || cat.Dead || !cat.Spawned || cat.Map != map)
            {
                s.stage = -1;
                return;
            }
            if (s.stage == 1)
            {
                if (rat != null && rat.Dead)
                {
                    // Caught: the two come to look where it lies.
                    s.at = rat.Corpse?.PositionHeld ?? cat.Position;
                    OwnBetween.Send(s.a, map, s.at, 1.5f, 2);
                    OwnBetween.Send(s.b, map, s.at, 1.5f, 2);
                    s.stage = 2;
                    OwnBetween.Wait(s, 120);
                    return;
                }
                if (rat == null || !rat.Spawned || rat.Map != map || now > s.until)
                {
                    s.stage = -1;
                    return;
                }
                if (cat.CurJobDef != JobDefOf.PredatorHunt)
                {
                    // The cat lost interest: set it after the beast again, a few times at most.
                    if (++s.num > 3)
                    {
                        s.stage = -1;
                        return;
                    }
                    try
                    {
                        var hunt = JobMaker.MakeJob(JobDefOf.PredatorHunt, rat);
                        hunt.killIncappedTarget = true;
                        cat.jobs.StartJob(hunt, JobCondition.InterruptForced);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("gods between: the cat in the stores, again", e);
                        s.stage = -1;
                        return;
                    }
                }
                OwnBetween.Wait(s, 120);
                return;
            }
            if (!OwnBetween.Still(s.a, map) || !OwnBetween.Still(s.b, map))
            {
                s.stage = -1;
                return;
            }
            if (OwnBetween.There(s.a, s.at, 3.5f) && OwnBetween.There(s.b, s.at, 3.5f) && Together.Can(s.a, s.b))
            {
                var what = (s.word ?? "").Named("BEAST");
                OwnBetween.Face(s.a, s.b, 600);
                OwnBetween.Say(s.a, H, "earned", g, s.b, what);
                OwnBetween.Say(s.b, H, "grumble", g, s.a, what);
                OwnBetween.Show(g, map, cat.Position);
                var o = OwnHappeningsMath.Shared(OwnBetween.StanceOf(s.a, g), OwnBetween.StanceOf(s.b, g));
                OwnBetween.End(H, o == BetweenOutcome.None ? BetweenOutcome.Closer : o, s.a, s.b, OwnBetween.Holds(s.a, g) ? g : null, OwnBetween.Holds(s.b, g) ? g : null, what);
                OwnBetween.Card(H, g, map, s.at, false, null, s.a.Named("A"), s.b.Named("B"), what);
                OwnBetween.Book(H, g, map, s.at, GodActKind.Blessing, s.a, s.b.LabelShort.Named("OTHER"), what);
                s.stage = -1;
                return;
            }
            if (now > s.until) s.stage = -1;
            OwnBetween.Wait(s, 120);
        }

        public override string Fire(OwnHappeningsBook b, God g, Map map)
        {
            var rat = Vermin(map, out _);
            if (rat == null) return "a small wild beast on the colony's home ground is needed.";
            var cat = OwnHappenings.ColonyCat(map, rat.Position);
            if (cat == null) return "a cat of the colony's that can reach it is needed.";
            var (keeper, other) = Two(map, cat, g);
            if (keeper == null || other == null) return "two grown of the colony are needed.";
            return Begin(b, g, map, rat, cat, keeper, other) ? cat.LabelShort + " goes after the " + rat.KindLabel + "." : "the cat wouldn't go.";
        }
    }
}
