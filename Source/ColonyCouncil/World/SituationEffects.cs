using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    // Effects for world situations. They are DilemmaEffects, so they sit in a def's effects lists next to the dilemma
    // and event effects (DilemmaEffect_Thought, _Consume, _Loot, _Learn, _RaidLater, _Inspiration...), which all work
    // in a situation too. These know about the situation they belong to: its flags, its people, the colony's part.

    /// <summary>The effects' shared helpers.</summary>
    public static class SituationEffectUtil
    {
        public static WorldSituation Of(DilemmaContext ctx) => WorldSituations.Instance?.Get((ctx as SituationContext)?.situationId ?? -1);

        public static Map MapOf(DilemmaContext ctx) => ctx?.map ?? HappeningTracker.HomeMap();
    }

    /// <summary>
    /// A world situation's effect: like any DilemmaEffect, plus <see cref="requires"/> and <see cref="forbids"/>, a flag
    /// the situation must have (or must not have) for it to happen, so one ending can pay off what the colony did.
    /// </summary>
    public abstract class WorldEffect : DilemmaEffect
    {
        public override bool ChanceEach => false;

        /// <summary>The situation's flags allow it (whatever its chance): for telling what it does.</summary>
        protected bool Allowed(DilemmaContext ctx)
        {
            if (requires.NullOrEmpty() && forbids.NullOrEmpty()) return true;
            var s = SituationEffectUtil.Of(ctx);
            if (!requires.NullOrEmpty() && (s == null || !s.Has(requires))) return false;
            return forbids.NullOrEmpty() || s == null || !s.Has(forbids);
        }

        public string requires;
        public string forbids;

        protected bool Gate(DilemmaContext ctx)
        {
            if (chance < 1f && !Rand.Chance(chance)) return false;
            if (requires.NullOrEmpty() && forbids.NullOrEmpty()) return true;
            var s = SituationEffectUtil.Of(ctx);
            if (!requires.NullOrEmpty() && (s == null || !s.Has(requires))) return false;
            if (!forbids.NullOrEmpty() && s != null && s.Has(forbids)) return false;
            return true;
        }
    }

    /// <summary>Which peoples a goodwill change reaches.</summary>
    public enum SituationPeople
    {
        /// <summary>The people it's about ({FACTION}).</summary>
        Faction,
        /// <summary>The second people ({ENEMY}).</summary>
        Enemy,
        Both,
        /// <summary>Every people at peace with the colony that has a town nearby.</summary>
        Neighbors,
        /// <summary>Every people at war with {FACTION} (the warlord's hunters).</summary>
        Hunters
    }

    /// <summary>Goodwill that never turns a people hostile: a loss stops at -60.</summary>
    public class WorldEffect_Goodwill : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx == null || !Allowed(ctx)) return;
            var h = ctx as HappeningContext;
            switch (who)
            {
                case SituationPeople.Faction: sheet.Goodwill(ctx.faction, amount); break;
                case SituationPeople.Enemy: sheet.Goodwill(h?.enemy, amount); break;
                case SituationPeople.Both: sheet.Goodwill(ctx.faction, amount); sheet.Goodwill(h?.enemy, amount); break;
                case SituationPeople.Neighbors: sheet.Add(ImpactKind.Goodwill, amount >= 0 ? 1 : -1, "CC_Impact_GoodwillNeighbors".Translate(ImpactMath.Signed(amount)).Resolve()); break;
                case SituationPeople.Hunters: sheet.Add(ImpactKind.Goodwill, amount >= 0 ? 1 : -1, "CC_Impact_GoodwillHunters".Translate(ImpactMath.Signed(amount)).Resolve()); break;
            }
        }

        public int amount;
        public SituationPeople who = SituationPeople.Faction;

        public override void Apply(DilemmaContext ctx)
        {
            if (!Gate(ctx)) return;
            var h = ctx as HappeningContext;
            var list = new List<Faction>();
            switch (who)
            {
                case SituationPeople.Faction: list.Add(ctx.faction); break;
                case SituationPeople.Enemy: list.Add(h?.enemy); break;
                case SituationPeople.Both: list.Add(ctx.faction); list.Add(h?.enemy); break;
                case SituationPeople.Neighbors:
                    list.AddRange(Find.FactionManager.AllFactionsListForReading.Where(f => !f.IsPlayer && !f.Hidden && !f.defeated && f.HasGoodwill
                                                                                          && !f.HostileTo(Faction.OfPlayer) && WorldSituationWorker.NearestTown(f, SituationEffectUtil.MapOf(ctx)) != null));
                    break;
                case SituationPeople.Hunters:
                    if (ctx.faction != null)
                        list.AddRange(Find.FactionManager.AllFactionsListForReading.Where(f => !f.IsPlayer && !f.Hidden && !f.defeated && f.HasGoodwill && f != ctx.faction
                                                                                              && f.HostileTo(ctx.faction) && !f.HostileTo(Faction.OfPlayer)));
                    break;
            }
            foreach (var f in list.Where(f => f != null).Distinct()) WorldSituationWorker.Goodwill(f, amount, GoodwillWhy.WorldEvent);
            // An ending's letter says what it gave (WorldSituations.Moved).
            if (amount == 0) return;
            string signed = ImpactMath.Signed(amount);
            if (who == SituationPeople.Neighbors) WorldSituations.Moved("CC_WS_Moved_GoodwillNeighbors".Translate(signed).Resolve());
            else if (who == SituationPeople.Hunters) WorldSituations.Moved("CC_WS_Moved_GoodwillHunters".Translate(signed).Resolve());
            else
                foreach (var f in list.Where(f => f != null).Distinct())
                    WorldSituations.Moved("CC_WS_Moved_Goodwill".Translate(signed, f.Name).Resolve());
        }
    }

    /// <summary>
    /// What the ending this answer leads to will do, on the answer's card (nothing happens now): the goodwill it gives the
    /// event's people and the prosperity it moves, said with <see cref="when"/> ("When the hauler convoy reaches Laestelia
    /// Wells"). For an answer whose flag makes <see cref="ending"/> the one the event comes to (the great caravan's hill road
    /// told: "safe"), so the player sees the effect it has later as well as now (the player, 15 November 2026: "there was no
    /// real effect from it?").
    /// </summary>
    public class WorldEffect_Foretold : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var e = SituationEffectUtil.Of(ctx)?.def?.Ending(ending);
            if (ctx == null || e?.effects == null || when.NullOrEmpty()) return;
            string w = ctx.Format(when).CapitalizeFirst();
            string place = (ctx as SituationContext)?.placeName;
            foreach (var eff in e.effects)
            {
                if (eff is WorldEffect_Goodwill g && g.who == SituationPeople.Faction && ctx.faction != null && g.amount != 0)
                    sheet.Add(ImpactKind.Goodwill, g.amount > 0 ? 1 : -1, "CC_Impact_Foretold_Goodwill".Translate(w, ImpactMath.Signed(g.amount), ctx.faction.Name).Resolve(),
                        "CC_Impact_Foretold_GoodwillBrief".Translate(ImpactMath.Signed(g.amount), ctx.faction.Name).Resolve(), "goodwill-later|" + ending);
                else if (eff is WorldEffect_Fortune f && !f.enemy && RegionBook.FortunesOn && Mathf.Abs(f.amount) > 0.01f && !place.NullOrEmpty())
                    sheet.Add(ImpactKind.Other, f.amount > 0 ? 1 : -1, "CC_Impact_Foretold_Fortune".Translate(w, ImpactMath.Signed(f.amount), place).Resolve(),
                        "CC_Impact_Foretold_FortuneBrief".Translate(ImpactMath.Signed(f.amount), place).Resolve(), "fortune-later|" + ending);
            }
        }

        /// <summary>The ending's key ("safe").</summary>
        public string ending;

        /// <summary>When that comes, in the event's words, with its placeholders ("when {NAME} reaches {PLACE}").</summary>
        [MustTranslate] public string when;

        public override void Apply(DilemmaContext ctx)
        {
            // Nothing now: the ending does it when it comes.
        }
    }

    /// <summary>Sets (or clears) a flag on the situation, for the beats, modifiers and endings that read it.</summary>
    public class WorldEffect_Flag : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            // A note the event keeps for how it ends: what it leads to is told when it comes.
        }

        public string flag;
        public bool clear;

        public override void Apply(DilemmaContext ctx)
        {
            var s = SituationEffectUtil.Of(ctx);
            if (s == null || flag.NullOrEmpty() || !Gate(ctx)) return;
            if (clear) s.Clear(flag);
            else s.Set(flag);
        }
    }

    /// <summary>
    /// Medicine out of the stores: any kind, the plainest first. Unavailable without enough. With <see cref="by"/>
    /// Outsiders, handed over on the map (Couriers.TakeFor).
    /// </summary>
    public class WorldEffect_Medicine : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx != null) sheet.Goods(-1, "CC_WS_Medicine".Translate().Resolve(), Need(ctx), "medicine");
        }

        /// <summary>How many (0: the beat's {COUNT}).</summary>
        public int count;
        public GoodsBy by;

        private int Need(DilemmaContext ctx) => Mathf.Max(1, count > 0 ? count : ctx.count);

        private static IEnumerable<Thing> Stock(Map map) =>
            map == null ? Enumerable.Empty<Thing>() : map.listerThings.ThingsInGroup(ThingRequestGroup.Medicine)
                .Where(t => t.def.IsMedicine && t.Spawned && !t.IsForbidden(Faction.OfPlayer) && t.IsInAnyStorage());

        public static int Have(Map map) => Stock(map).Sum(t => t.stackCount);

        public override string Unavailable(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            return Have(map) < Need(ctx) ? "CC_Dilemma_NotEnough".Translate(Need(ctx), "CC_WS_Medicine".Translate()).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            int left = Need(ctx);
            if (by == GoodsBy.Outsiders && Couriers.TakeFor(ctx, "medicine", null, left)) return;
            foreach (var t in Stock(map).OrderBy(t => t.MarketValue).ToList())
            {
                if (left <= 0) break;
                int take = Mathf.Min(left, t.stackCount);
                t.SplitOff(take).Destroy();
                left -= take;
            }
        }
    }

    /// <summary>
    /// Silver for the colony from the situation's people ({COUNT} times <see cref="factor"/>, or <see cref="count"/>):
    /// handed over by their visitor if here, else carried in by a courier (Couriers/), else left where traders drop goods.
    /// </summary>
    public class WorldEffect_Silver : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx == null || !Allowed(ctx)) return;
            int n = Mathf.RoundToInt((count > 0 ? count : ctx.count) * factor);
            if (n > 0) sheet.Silver(n);
        }

        public int count;
        public float factor = 1f;
        /// <summary>
        /// Sent from afar by their courier, never handed over by the one at the gate (who is the one handed over for the
        /// reward, or has nothing to pay with).
        /// </summary>
        public bool fromAfar;
        /// <summary>The second people ({ENEMY}) pay, not the first: a smuggler of theirs, their hunters' share.</summary>
        public bool enemy;

        public override void Apply(DilemmaContext ctx)
        {
            if (!Gate(ctx)) return;
            int n = Mathf.RoundToInt((count > 0 ? count : ctx.count) * factor);
            var from = enemy ? (ctx as HappeningContext)?.enemy : Couriers.PeopleOf(ctx);
            Couriers.PaySilver(SituationEffectUtil.MapOf(ctx), IntVec3.Invalid, n, from, fromAfar ? null : ctx.stranger);
        }
    }

    /// <summary>
    /// People of the situation's people (or of nobody's) join the colony: refugees, a family, a prospector. They walk
    /// in from the edge of the map, as adults of the colony's era where the people's own kind won't do. With
    /// <see cref="family"/> they are a real family, as the event's text says: a couple who share a name, and with three
    /// or more their children. With <see cref="animal"/> the dog or goat the text speaks of comes with them, tame.
    /// </summary>
    public class WorldEffect_Join : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx == null || !Allowed(ctx)) return;
            string n = DilemmaImpact.Range(count.min, count.max);
            sheet.Add(ImpactKind.People, 1, (family ? "CC_Impact_WorldJoinFamily" : "CC_Impact_WorldJoin").Translate(n).Resolve(), "CC_Impact_WorldJoinBrief".Translate(n).Resolve(), "worldjoin");
            if (!animal.NullOrEmpty()) sheet.Add(ImpactKind.People, 1, "CC_Impact_WorldJoinAnimal".Translate().Resolve(), "", "worldjoinanimal");
        }

        public IntRange count = new IntRange(1, 1);
        public FloatRange ages = new FloatRange(18f, 50f);
        /// <summary>A family: at least two, a couple sharing a name, any more their children.</summary>
        public bool family;
        /// <summary>An animal that comes with them: "dog", "goat", or a PawnKindDef's defName.</summary>
        public string animal;
        /// <summary>Only the children waiting at the gate join (the orphans); whoever brought them goes home, and nobody new is made.</summary>
        public bool onlyChildren;

        private static readonly string[] Dogs = { "LabradorRetriever", "Husky", "YorkshireTerrier" };

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null || !Gate(ctx)) return;
            // The family waiting at the gate with the letter (Visitors/) are the ones taken in, with their animal.
            var waiting = Visitors.TakeIn(ctx, !animal.NullOrEmpty(), onlyChildren);
            var met = waiting.FirstOrDefault(p => p.RaceProps.Humanlike);
            if (met != null)
            {
                if (ctx is SituationContext sx && sx.stranger == null) sx.stranger = met;
                if (!animal.NullOrEmpty() && !waiting.Any(p => p.RaceProps.Animal)) Bring(met, map);
                return;
            }
            if (onlyChildren) return;
            var f = ctx.faction != null && !ctx.faction.defeated ? ctx.faction : null;
            var kind = f != null ? Arrivals.PersonKind(f) : null;
            if (kind == null || Avail.IsPreIndustrial && Peoples.TechOf(f) > TechLevel.Medieval) kind = Arrivals.JoinerKind();
            int n = count.RandomInRange;
            if (family) n = Mathf.Max(2, n);
            Pawn first = null, second = null;
            string lastName = null;
            for (int i = 0; i < n; i++)
            {
                bool child = family && i >= 2;
                Pawn p;
                try
                {
                    // A family that walks together shares a name; parents old enough for the children they bring.
                    var age = !family ? ages : child ? ChildAges() : n > 2 ? new FloatRange(32f, 45f) : new FloatRange(22f, 45f);
                    Gender? gender = family && i == 1 && first != null ? (first.gender == Gender.Male ? Gender.Female : Gender.Male) : (Gender?)null;
                    p = Arrivals.Make(kind, f, age, gender, lastName, child && ModsConfig.BiotechActive, first);
                }
                catch (System.Exception e)
                {
                    CouncilLog.ErrorOnce("world event joiner", e);
                    return;
                }
                if (p == null) continue;
                if (i == 0 && p.Name is NameTriple nt && (family || Rand.Chance(0.6f))) lastName = nt.Last;
                if (!Arrivals.Join(p, map, first != null && first.Spawned ? first.Position : (IntVec3?)null))
                {
                    Arrivals.Discard(p);
                    continue;
                }
                if (family) Relate(p, first, second, i);
                if (first == null) first = p;
                else if (second == null) second = p;
                if (ctx is SituationContext sc && sc.stranger == null) sc.stranger = p;
            }
            if (first != null && !animal.NullOrEmpty()) Bring(first, map);
        }

        /// <summary>Children young enough to be the couple's: real children with Biotech, else teenagers.</summary>
        private static FloatRange ChildAges() => ModsConfig.BiotechActive ? new FloatRange(4f, 12f) : new FloatRange(14f, 17f);

        private static void Relate(Pawn p, Pawn first, Pawn second, int i)
        {
            try
            {
                if (i == 1 && first != null) p.relations?.AddDirectRelation(PawnRelationDefOf.Spouse, first);
                else if (i >= 2)
                {
                    if (first != null) p.relations?.AddDirectRelation(PawnRelationDefOf.Parent, first);
                    if (second != null) p.relations?.AddDirectRelation(PawnRelationDefOf.Parent, second);
                }
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("world event family", e);
            }
        }

        /// <summary>The animal the text speaks of, tame and the colony's, beside the first of them.</summary>
        private void Bring(Pawn first, Map map)
        {
            try
            {
                PawnKindDef kind = null;
                if (animal == "dog") kind = Dogs.Select(d => DefDatabase<PawnKindDef>.GetNamedSilentFail(d)).FirstOrDefault(k => k != null);
                else if (animal == "goat") kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Goat");
                else kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(animal);
                if (kind?.RaceProps == null || !kind.RaceProps.Animal) return;
                var a = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer));
                if (a == null) return;
                if (a.Name == null || a.Name.Numerical) a.Name = PawnBioAndNameGenerator.GeneratePawnName(a, NameStyle.Full);
                if (!Arrivals.Spawn(a, map, first.Spawned ? first.Position : (IntVec3?)null)) Arrivals.Discard(a);
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("world event animal", e);
            }
        }
    }

    /// <summary>
    /// One of the game's own incidents, now: a trader caravan or visitors from the situation's people, a herd passing,
    /// a wanderer. Skipped when the game says it can't happen right now.
    /// </summary>
    public class WorldEffect_Incident : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var def = DefDatabase<IncidentDef>.GetNamedSilentFail(incident ?? "");
            if (def == null || ctx == null || !Allowed(ctx)) return;
            sheet.Add(ImpactKind.People, 0, "CC_Impact_Incident".Translate(def.label).Resolve(), "CC_Impact_IncidentBrief".Translate(def.label).Resolve());
        }

        public string incident;
        /// <summary>From the situation's people (their caravan, their visitors); with <see cref="enemy"/>, the second people.</summary>
        public bool withFaction;
        public bool enemy;
        /// <summary>When that people can't come, anyone may.</summary>
        public bool anyFaction;

        public override void Apply(DilemmaContext ctx)
        {
            var def = DefDatabase<IncidentDef>.GetNamedSilentFail(incident ?? "");
            var map = SituationEffectUtil.MapOf(ctx);
            if (def == null || map == null || !Gate(ctx)) return;
            var f = !withFaction ? null : enemy ? (ctx as HappeningContext)?.enemy : ctx.faction;
            if (withFaction && (f == null || f.defeated || f.HostileTo(Faction.OfPlayer)))
            {
                if (!anyFaction) return;
                f = null;
            }
            try
            {
                var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                // Only a people the game would send this way itself (a trader caravan needs caravan traders, and the weather has to suit them).
                if (f != null && def.Worker is IncidentWorker_PawnsArrive arrive && !arrive.FactionCanBeGroupSource(f, parms, false))
                {
                    if (!anyFaction) return;
                    f = null;
                }
                parms.faction = f;
                if (def.Worker.CanFireNow(parms) && def.Worker.TryExecute(parms)) return;
                if (f != null && anyFaction)
                {
                    parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                    if (def.Worker.CanFireNow(parms)) def.Worker.TryExecute(parms);
                }
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("world event incident " + incident, e);
            }
        }
    }

    /// <summary>One of Rimfolk's own events, now, if it can happen (its own season, people and cooldown rules apply).</summary>
    public class WorldEffect_Event : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var def = DefDatabase<IncidentDef>.GetNamedSilentFail(incident ?? "");
            if (def == null || ctx == null || !def.HasModExtension<HappeningExtension>() || !Allowed(ctx)) return;
            sheet.Add(ImpactKind.Other, 0, "CC_Impact_Incident".Translate(def.label).Resolve(), "CC_Impact_IncidentBrief".Translate(def.label).Resolve());
        }

        public string incident;

        public override void Apply(DilemmaContext ctx)
        {
            var def = DefDatabase<IncidentDef>.GetNamedSilentFail(incident ?? "");
            var map = SituationEffectUtil.MapOf(ctx);
            if (def == null || map == null || !def.HasModExtension<HappeningExtension>() || !Gate(ctx)) return;
            try
            {
                var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                if (def.Worker.CanFireNow(parms)) Find.Storyteller.TryFire(new FiringIncident(def, null, parms), false);
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("world event follow-up " + incident, e);
            }
        }
    }

    /// <summary>
    /// Takes goods out of the stores and pays for them: {COUNT} of {THING} (or the given ones) at <see cref="price"/>
    /// times their worth. The buyers' courier brings the silver and takes the goods in one visit (Couriers/); with
    /// <see cref="later"/>, they come for the goods now and the silver comes when the situation ends; with
    /// <see cref="toVisitor"/>, the buyer waiting at the gate takes them and pays then and there.
    /// </summary>
    public class WorldEffect_Sell : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var d = ctx == null ? null : Def(ctx);
            if (d == null) return;
            int n = Need(ctx);
            sheet.Goods(-1, d, n);
            int silver = Mathf.RoundToInt(n * d.BaseMarketValue * price);
            if (silver > 0) sheet.Silver(silver);
        }

        public ThingDef thing;
        public int count;
        public float price = 1f;
        /// <summary>The silver comes when the situation ends, not now (a cart sent to a fair).</summary>
        public bool later;
        /// <summary>
        /// The buyer is the one at the gate (the beat's X: a smith with a cart, a merchant house's agent): a colonist
        /// carries the goods out to them and they hand over the price. When they've gone, as without it.
        /// </summary>
        public bool toVisitor;

        private ThingDef Def(DilemmaContext ctx) => thing ?? ctx.thing;

        private int Need(DilemmaContext ctx) => Mathf.Max(1, count > 0 ? count : ctx.count);

        public override string Unavailable(DilemmaContext ctx)
        {
            var d = Def(ctx);
            if (d == null) return "CC_WS_NothingToSell".Translate();
            return VarietyUtil.InStores(SituationEffectUtil.MapOf(ctx), d) < Need(ctx) ? "CC_Dilemma_NotEnough".Translate(Need(ctx), d.label).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var d = Def(ctx);
            var map = SituationEffectUtil.MapOf(ctx);
            if (d == null || map == null) return;
            int n = Need(ctx);
            int silver = Mathf.RoundToInt(n * d.BaseMarketValue * price);
            var s = SituationEffectUtil.Of(ctx);
            var buyers = Couriers.PeopleOf(ctx);
            if (later && s != null)
            {
                if (!Couriers.TakeFromStores(map, d, n, buyers)) return;
                s.AddNum("owed", silver);
            }
            else if (!(toVisitor && ToVisitor(ctx, map, d, n, silver))) Couriers.Sell(map, d, n, silver, buyers, IntVec3.Invalid);
        }

        /// <summary>The goods go out to the buyer at the gate as an errand (PlayOut/), and they pay in person. False: they aren't here.</summary>
        private static bool ToVisitor(DilemmaContext ctx, Map map, ThingDef d, int n, int silver)
        {
            var x = ctx.stranger;
            if (!Visitors.On || !PlayOuts.On || !Couriers.InPerson(x, map) || VarietyUtil.InStores(map, d) < n) return false;
            try
            {
                if (ctx.map == null) ctx.map = map;
                // The errand takes them from the stores itself if it can't happen.
                new DilemmaEffect_CarryOut { what = d.defName, count = n, steward = false, who = PlayWho.A, to = PlaySpot.Stranger }.Apply(ctx);
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("sale to the visitor", e);
                return false;
            }
            Couriers.PaySilver(map, IntVec3.Invalid, silver, x.Faction, x);
            return true;
        }
    }

    /// <summary>Thoughts for the colonists the situation hurt (the warlord's raids), or for everyone else.</summary>
    public class WorldEffect_Thought : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var s = SituationEffectUtil.Of(ctx);
            var map = SituationEffectUtil.MapOf(ctx);
            if (thought == null || map == null || !Allowed(ctx)) return;
            var hurt = s?.sufferers.Where(p => p != null && !p.Dead && p.IsColonist).ToList() ?? new List<Pawn>();
            IEnumerable<Pawn> all = sufferers ? hurt : IncidentWorker_Happening.Colonists(map).Where(p => !others || !hurt.Contains(p));
            var who = all.Where(p => (onlyTrait.NullOrEmpty() || (p.story?.traits != null && onlyTrait.Any(p.story.traits.HasTrait)))
                                     && (exceptTrait.NullOrEmpty() || p.story?.traits == null || !exceptTrait.Any(p.story.traits.HasTrait))).ToList();
            if (who.Count > 0) sheet.Thought(who, DilemmaImpact.Who(ctx, DilemmaTarget.Colony, who, this), thought, _ => null);
        }

        public ThoughtDef thought;
        /// <summary>Only those it hurt; with <see cref="others"/>, everyone it didn't.</summary>
        public bool sufferers;
        public bool others;

        public override void Apply(DilemmaContext ctx)
        {
            var s = SituationEffectUtil.Of(ctx);
            var map = SituationEffectUtil.MapOf(ctx);
            if (thought == null || map == null || !Gate(ctx)) return;
            var hurt = s?.sufferers.Where(p => p != null && !p.Dead && p.IsColonist).ToList() ?? new List<Pawn>();
            IEnumerable<Pawn> who;
            if (sufferers) who = hurt;
            else
            {
                who = IncidentWorker_Happening.Colonists(map);
                if (others) who = who.Where(p => !hurt.Contains(p));
            }
            foreach (var p in who.ToList())
            {
                if (!onlyTrait.NullOrEmpty() && (p.story?.traits == null || !onlyTrait.Any(p.story.traits.HasTrait))) continue;
                if (!exceptTrait.NullOrEmpty() && p.story?.traits != null && exceptTrait.Any(p.story.traits.HasTrait)) continue;
                CouncilGameComponent.GiveThought(p, thought);
            }
        }
    }

    /// <summary>Another world situation may follow this one (a locust year can bring a famine).</summary>
    public class WorldEffect_Follow : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            // Another world event may follow: told when it comes (no countdown).
        }

        public string situation;

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            var inst = WorldSituations.Instance;
            if (map == null || inst == null || situation.NullOrEmpty() || !Gate(ctx)) return;
            if (inst.Running.Count() >= WorldSituations.MaxActive) return;
            inst.TryStart(map, d => d.defName == situation, false);
        }
    }

    /// <summary>Ripe crops in the open are marked for harvest (before the swarm or the frost gets them).</summary>
    public class WorldEffect_Harvest : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null || !Allowed(ctx)) return;
            int n = GameCondition_Hail.Crops(map).Count(p => p.Growth >= minGrowth && p.HarvestableNow);
            if (n > 0) sheet.Play("CC_Impact_Harvest".Translate(n).Resolve(), "CC_Impact_HarvestBrief".Translate().Resolve());
        }

        public float minGrowth = 0.6f;

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null || !Gate(ctx)) return;
            foreach (var p in GameCondition_Hail.Crops(map))
            {
                if (p.Growth < minGrowth || !p.HarvestableNow || map.designationManager.DesignationOn(p, DesignationDefOf.HarvestPlant) != null) continue;
                map.designationManager.AddDesignation(new Designation(p, DesignationDefOf.HarvestPlant));
            }
        }
    }

    /// <summary>
    /// Silver paid out of the stores: {COUNT} times <see cref="factor"/>, rounded to tens (no quartermaster's discount,
    /// so the price in the letter is the price paid). Unavailable without enough. With <see cref="by"/> Outsiders (paid
    /// to someone: a seller, a messenger), handed over on the map (Couriers.TakeFor).
    /// </summary>
    public class WorldEffect_Pay : DilemmaEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (ctx != null) sheet.Silver(-Amount(ctx.count, factor));
        }

        public float factor = 1f;
        public GoodsBy by;

        public static int Amount(int count, float factor) => Mathf.Max(10, Mathf.RoundToInt(count * factor / 10f) * 10);

        public override string Unavailable(DilemmaContext ctx)
        {
            int need = Amount(ctx.count, factor);
            var map = SituationEffectUtil.MapOf(ctx);
            // The silver no answer given already promised (PlayCarry.Have), from where it is taken (the review of casting, second part).
            return (map == null ? 0 : PlayCarry.Have(map, "silver", ThingDefOf.Silver)) < need ? "CC_Dilemma_NotEnough".Translate(need, ThingDefOf.Silver.label).ToString() : null;
        }

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null) return;
            int left = Amount(ctx.count, factor);
            if (by == GoodsBy.Outsiders && Couriers.TakeFor(ctx, "silver", null, left)) return;
            foreach (var t in map.listerThings.ThingsOfDef(ThingDefOf.Silver).Where(t => t.Spawned && !t.IsForbidden(Faction.OfPlayer)).ToList())
            {
                if (left <= 0) break;
                int take = Mathf.Min(left, t.stackCount);
                t.SplitOff(take).Destroy();
                left -= take;
            }
        }
    }

    /// <summary>
    /// More of a situation's text, by key, for what its worker writes beyond the def's own lists: a warlord's
    /// nicknames, the letter for a raid he leads, a line under the start letter. Keys are the worker's to name.
    /// </summary>
    public class SituationText : DefModExtension
    {
        public List<SituationLines> lines = new List<SituationLines>();

        public List<string> Get(string key) => lines.FirstOrDefault(l => l.key == key)?.texts;
    }

    public class SituationLines
    {
        public string key;
        [MustTranslate] public List<string> texts = new List<string>();
    }

    /// <summary>
    /// Things of the colony's era worth about <see cref="value"/> silver (scaled by the colony's wealth): from the
    /// situation's people, carried in by a courier (Couriers/), else left where traders drop their goods. With
    /// <see cref="by"/> Home, something the colony found or brought back itself: there at once.
    /// </summary>
    public class WorldEffect_Loot : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null || !Allowed(ctx)) return;
            float f = LivingEvents.WealthFactor(map);
            sheet.Add(ImpactKind.Goods, 1, "CC_Impact_Loot".Translate(DilemmaImpact.Range(Mathf.RoundToInt(value.min * f), Mathf.RoundToInt(value.max * f))).Resolve(),
                "CC_Impact_LootBrief".Translate().Resolve(), "loot");
        }

        public FloatRange value = new FloatRange(300f, 600f);
        public bool fancy;
        /// <summary>Sent by drop pod in an industrial colony (a gift from afar); else carried to where traders drop their goods.</summary>
        public bool pod;
        public GoodsBy by = GoodsBy.Outsiders;

        public override void Apply(DilemmaContext ctx)
        {
            var map = SituationEffectUtil.MapOf(ctx);
            if (map == null || !Gate(ctx)) return;
            var things = Loot.Make(value.RandomInRange * LivingEvents.WealthFactor(map), fancy);
            // Pods stay pods (an industrial colony's gift from afar); anything else from outside is carried in.
            if (by == GoodsBy.Outsiders && !(pod && !Avail.IsPreIndustrial) && Couriers.Deliver(map, things, Couriers.PeopleOf(ctx), DropCellFinder.TradeDropSpot(map), ctx.stranger)) return;
            Loot.Deliver(things, map, pod ? IntVec3.Invalid : DropCellFinder.TradeDropSpot(map), pod);
        }
    }

    /// <summary>A thought for one of the situation's people: A, B (a doctor, a slayer) or everyone who isn't them.</summary>
    public class WorldEffect_ThoughtFor : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var p = b ? ctx?.b : ctx?.a;
            if (thought == null || p == null || p.Dead || !p.IsColonist || !Allowed(ctx)) return;
            sheet.Thought(new List<Pawn> { p }, p.LabelShort, thought, _ => null);
        }

        public ThoughtDef thought;
        public bool b;

        public override void Apply(DilemmaContext ctx)
        {
            var p = b ? ctx.b : ctx.a;
            if (thought == null || p == null || p.Dead || !p.IsColonist || !Gate(ctx)) return;
            CouncilGameComponent.GiveThought(p, thought);
        }
    }

    /// <summary>Experience for A (or B): what they learned from the situation (a healer's teaching, a hard winter's work).</summary>
    public class WorldEffect_Learn : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            var p = b ? ctx?.b : ctx?.a;
            var rec = skill != null ? p?.skills?.GetSkill(skill) : null;
            if (rec == null || rec.TotallyDisabled || !Allowed(ctx)) return;
            DilemmaImpact.Xp(sheet, p.LabelShort, p.thingIDNumber.ToString(), skill, xp, false);
        }

        public SkillDef skill;
        public float xp = 1000f;
        public bool b;

        public override void Apply(DilemmaContext ctx)
        {
            var p = b ? ctx.b : ctx.a;
            var rec = skill != null ? p?.skills?.GetSkill(skill) : null;
            if (rec == null || rec.TotallyDisabled || !Gate(ctx)) return;
            rec.Learn(xp, true);
        }
    }

    /// <summary>Silver the colony is owed when the situation ends (a share of a silver strike, a cart's takings): paid then, and told as {COUNT}.</summary>
    public class WorldEffect_Owe : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            if (SituationEffectUtil.Of(ctx) == null || !Allowed(ctx)) return;
            float f = wealthScaled ? LivingEvents.WealthFactor(SituationEffectUtil.MapOf(ctx)) : 1f;
            int lo = Mathf.Max(10, Mathf.RoundToInt(amount.min * f / 10f) * 10), hi = Mathf.Max(10, Mathf.RoundToInt(amount.max * f / 10f) * 10);
            sheet.Add(ImpactKind.Goods, 1, "CC_Impact_Owed".Translate(DilemmaImpact.Range(lo, hi)).Resolve(), "CC_Impact_OwedBrief".Translate().Resolve(), "owed");
        }

        public IntRange amount = new IntRange(200, 400);
        public bool wealthScaled = true;

        public override void Apply(DilemmaContext ctx)
        {
            var s = SituationEffectUtil.Of(ctx);
            if (s == null || !Gate(ctx)) return;
            float v = amount.RandomInRange * (wealthScaled ? LivingEvents.WealthFactor(SituationEffectUtil.MapOf(ctx)) : 1f);
            s.AddNum("owed", Mathf.Max(10, Mathf.RoundToInt(v / 10f) * 10));
        }
    }

    /// <summary>
    /// How it ended moves a people's fortunes at once (World/Region/RegionFortunes.cs): <see cref="amount"/> points of
    /// prosperity at the world event's own town ({PLACE}) and half at the people's other towns in detail, with the world
    /// event named as the cause: a war won or lost, a great work finished or left half built, a caravan robbed on the
    /// road. With <see cref="enemy"/>, the second people's towns ({ENEMY}), all at half. Told by the ending's words.
    /// </summary>
    public class WorldEffect_Fortune : WorldEffect
    {
        public override void Describe(DilemmaContext ctx, ImpactSheet sheet)
        {
            // An ending's move, told in the ending's own words; nothing for an answer's sheet.
        }

        public float amount;
        public bool enemy;

        public override void Apply(DilemmaContext ctx)
        {
            var s = SituationEffectUtil.Of(ctx);
            if (s == null || !Gate(ctx)) return;
            var people = enemy ? s.ctx.enemy : s.ctx.faction;
            if (people == null) return;
            int at = !enemy && s.place.kind == RefKind.Town ? s.place.id : -1;
            RegionFortunes.Move(people, at, amount, Texts.WithThe(s.ctx.name, s.def.label));
            // An ending's letter says what it moved (WorldSituations.Moved): at its own town, else at its people's towns.
            if (!RegionBook.FortunesOn || Mathf.Abs(amount) < 0.01f) return;
            string signed = ImpactMath.Signed(amount);
            WorldSituations.Moved(at >= 0 && !s.ctx.placeName.NullOrEmpty()
                ? "CC_WS_Moved_Fortune".Translate(signed, s.ctx.placeName).Resolve()
                : "CC_WS_Moved_FortuneTowns".Translate(signed, people.Name).Resolve());
        }
    }
}
