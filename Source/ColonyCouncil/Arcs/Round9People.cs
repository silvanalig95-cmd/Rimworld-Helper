using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    // Content round 9, the people (docs/content-round-9-people.md; the player's word of 2 December 2026, "do another large
    // content expansion & review & improvement"). Four personal stories' workers, five wishes' workers and the three quirks'
    // words over the head. Each reads what the game and Rimfolk already keep; what a story or a wish needs to remember it keeps
    // in the fields they already save (a story's key and tag, a wish's subjectKey, baseline and targetValue). The rules without
    // game types are in Round9PeopleMath.cs. The one hurt is the evening bout's, through the shared budget, as the sparring
    // story's is; the hunters' and the herd's work is the game's own.

    /// <summary>Helpers the round's stories, wishes and quirks share.</summary>
    public static class R9PLives
    {
        private static WorkTypeDef tailoring, art, cooking;

        /// <summary>The game's tailoring and art work (no DefOf of their own in the game's code): read by name, softly.</summary>
        public static WorkTypeDef Tailoring => tailoring ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Tailoring");

        public static WorkTypeDef Art => art ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Art");

        public static WorkTypeDef Cooking => cooking ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Cooking");

        public static bool Does(Pawn p, WorkTypeDef w) => p?.workSettings != null && w != null && !p.WorkTypeIsDisabled(w) && p.workSettings.WorkIsActive(w);

        /// <summary>The one at home who thinks best of them (opinion both ways, never kin or a family line), at least this well.</summary>
        public static Pawn FondestOf(Pawn p, IEnumerable<Pawn> among, int atLeast, Pawn except = null) =>
            among.Where(o => o != null && o != p && o != except && !o.Dead && Round4Lives.Grown(o) && ArcUtil.Opinion(o, p) >= atLeast)
                .OrderByDescending(o => ArcUtil.Opinion(o, p) + ArcUtil.Opinion(p, o)).FirstOrDefault();

        private static readonly Color Gold = new Color(1f, 0.9f, 0.62f, 0.9f);

        /// <summary>
        /// A few of Quiet Wonders' sparkles round someone at a moment of the round (a coat put on, a newly tamed beast, a piece
        /// set up); the game's own heart over them when Quiet Wonders shows nothing.
        /// </summary>
        public static void Sparkle(Thing t, int count = 4)
        {
            try
            {
                if (t == null || !t.Spawned || t.Map == null || t.Map != Find.CurrentMap) return;
                int shown = 0;
                var at = t.DrawPos + new Vector3(0f, 0f, 0.3f);
                for (int i = 0; i < count; i++)
                    if (QuietWondersFx.Show(t.Map, QWPMath.Sparkle, at + new Vector3(Rand.Range(-0.45f, 0.45f), 0f, Rand.Range(-0.35f, 0.3f)), Gold, Rand.Range(0.9f, 1.2f)))
                        shown++;
                if (shown == 0) FleckMaker.ThrowMetaIcon(t.Position, t.Map, FleckDefOf.Heart);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: a sparkle", e);
            }
        }

        /// <summary>Quiet Wonders' dust where something is set up (a piece of art in the hall); the game's own puff when it shows nothing.</summary>
        public static void SetDown(Thing t)
        {
            try
            {
                if (t == null || !t.Spawned || t.Map == null || t.Map != Find.CurrentMap) return;
                int shown = QuietWondersFx.Scatter(t.Map, QWPMath.BuildDust, t.TrueCenter(), QWPMath.StoneDust, 0.6f);
                if (shown == 0) FleckMaker.ThrowDustPuffThick(t.TrueCenter(), t.Map, 1.2f, new Color(0.8f, 0.75f, 0.68f));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: a piece set down", e);
            }
        }

        // ---------------- The quirks' words over the head ----------------

        /// <summary>
        /// The three quirks of the round, each with its pool and when it fits (Immersion/HabitBubbles.cs calls this with its own
        /// list's Add): a word to the wall they are building, a word to the patient they are tending, and a word about someone's
        /// worn clothes nearby.
        /// </summary>
        public static void Bubbles(Action<string, string, Func<Pawn, int, bool>> add)
        {
            if (add == null) return;
            add("Rimfolk_R9P_Quirk_PatsTheWall", "Rimfolk_Pool_R9P_Wall", (p, hour) => p.Awake() && Building(p));
            add("Rimfolk_R9P_Quirk_TalksThemThrough", "Rimfolk_Pool_R9P_Tend", (p, hour) => p.Awake() && p.CurJobDef == JobDefOf.TendPatient);
            add("Rimfolk_R9P_Quirk_EyeForClothes", "Rimfolk_Pool_R9P_Clothes", (p, hour) => p.Awake() && !p.Drafted && WornNear(p) != null);
        }

        /// <summary>At the game's own building work: raising a frame or mending something.</summary>
        public static bool Building(Pawn p)
        {
            var j = p?.CurJobDef;
            return j != null && (j == JobDefOf.FinishFrame || j == JobDefOf.Repair || p.CurJob?.workGiverDef?.workType == WorkTypeDefOf.Construction);
        }

        /// <summary>Someone of the colony's a few steps away, in the same room, wearing something worn below half.</summary>
        public static Pawn WornNear(Pawn p)
        {
            if (p?.Map == null || !p.Spawned) return null;
            var room = p.GetRoom();
            foreach (var o in p.Map.mapPawns.FreeColonistsSpawned)
            {
                if (o == p || !o.Position.InHorDistOf(p.Position, R9PMath.WornNear) || o.GetRoom() != room || o.apparel == null) continue;
                if (o.apparel.WornApparel.Any(a => a.def.useHitPoints && R9PMath.Worn(a.HitPoints, a.MaxHitPoints))) return o;
            }
            return null;
        }
    }

    // =====================================================================================================
    // Personal stories
    // =====================================================================================================

    /// <summary>
    /// A coat for the winter (Rimfolk_R9P_Arc_WinterCoat): autumn on land with a real winter, a tailor of the colony's, and
    /// someone at home they like who has nothing warm over their clothes and isn't dressed for the cold. They measure them up
    /// (a talk), a bill for the warmest coat the colony can make now is set at the bench for the tailor (any recipe of the game's
    /// or a mod's whose garment covers the body and keeps out the cold, worn over nothing they already have on), it is made,
    /// and the other puts it on. The key keeps the recipe and the newest garment of its kind when the bill was set.
    /// </summary>
    public class R9PArcWorker_Coat : ArcWorker
    {
        private static bool OuterWorn(Pawn o) =>
            o.apparel != null && o.apparel.WornApparel.Any(a => a.def.apparel?.layers != null && a.def.apparel.layers.Contains(ApparelLayerDefOf.Shell)
                                                                  && a.def.apparel.bodyPartGroups != null && a.def.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Torso));

        private static bool Needs(Pawn o) =>
            o != null && !o.Dead && o.Spawned && o.apparel != null && o.RaceProps.Humanlike && R9PMath.NeedsCoat(o.GetStatValue(StatDefOf.ComfyTemperatureMin), OuterWorn(o));

        private static float Warmth(ThingDef d)
        {
            try
            {
                return d.GetStatValueAbstract(StatDefOf.Insulation_Cold, d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null);
            }
            catch
            {
                return 0f;
            }
        }

        private static float Armour(ThingDef d)
        {
            try
            {
                return d.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp, d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null);
            }
            catch
            {
                return 1f;
            }
        }

        /// <summary>
        /// A garment over the body that keeps out the cold, worn over what they have on without taking anything off: clothes,
        /// never armour (the game's armour category, or a garment that stops a blade as armour does).
        /// </summary>
        private static bool Fits(ThingDef d, Pawn o) =>
            d?.apparel != null && !d.IsWithinCategory(ThingCategoryDefOf.ApparelArmor) && Armour(d) < R9PMath.CoatMaxArmour && d.apparel.bodyPartGroups != null && d.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Torso) && d.apparel.layers != null
            && d.apparel.layers.Contains(ApparelLayerDefOf.Shell) && R9PMath.WarmEnough(Warmth(d)) && d.apparel.PawnCanWear(o, false) && d.apparel.CorrectAgeForWearing(o)
            && ApparelUtility.HasPartsToWear(o, d) && o.apparel.WornApparel.All(a => ApparelUtility.CanWearTogether(a.def, d, o.RaceProps.body));

        private static bool Stocked(RecipeDef r, Dictionary<ThingDef, int> stock)
        {
            foreach (var ing in r.ingredients ?? new List<IngredientCount>())
            {
                if (ing?.filter == null) continue;
                if (!ing.filter.AllowedThingDefs.Any(d => d != null && r.IsIngredient(d) && stock.TryGetValue(d, out int n) && n >= ing.CountRequiredOfFor(d, r, null))) return false;
            }
            return true;
        }

        /// <summary>The warmest coat for them the colony can make now at a bench that can take bills, with the stuff in store.</summary>
        public static (Building_WorkTable bench, RecipeDef recipe) Best(Pawn tailor, Pawn o)
        {
            var map = tailor?.Map;
            if (map == null || o == null) return (null, null);
            var stock = Making.Stock(map);
            Building_WorkTable best = null;
            RecipeDef bestRecipe = null;
            float warmest = 0f;
            foreach (var b in map.listerBuildings.allBuildingsColonist)
            {
                if (!(b is Building_WorkTable bench) || !bench.Spawned || bench.def.AllRecipes == null || !bench.CurrentlyUsableForBills()) continue;
                foreach (var r in bench.def.AllRecipes)
                {
                    if (r == null || !r.AvailableNow || r.products.NullOrEmpty() || !r.PawnSatisfiesSkillRequirements(tailor)) continue;
                    var d = r.ProducedThingDef;
                    if (!Fits(d, o) || !Stocked(r, stock)) continue;
                    float w = Warmth(d);
                    if (w <= warmest) continue;
                    warmest = w;
                    best = bench;
                    bestRecipe = r;
                }
            }
            return (best, bestRecipe);
        }

        private static int Newest(Map map, ThingDef d) => map == null || d == null ? -1 : map.listerThings.ThingsOfDef(d).Select(t => t.thingIDNumber).DefaultIfEmpty(-1).Max();

        private static RecipeDef RecipeOf(Arc arc) => R9PMath.ReadCoatKey(arc.key, out string r, out _) ? DefDatabase<RecipeDef>.GetNamedSilentFail(r) : null;

        /// <summary>The coat, made since the bill was set and lying about the colony (not yet worn).</summary>
        public static Apparel Coat(Arc arc)
        {
            var map = arc.pawn?.MapHeld;
            var r = RecipeOf(arc);
            if (map == null || r?.ProducedThingDef == null || !R9PMath.ReadCoatKey(arc.key, out _, out int newest)) return null;
            return map.listerThings.ThingsOfDef(r.ProducedThingDef).OfType<Apparel>().Where(a => a.Spawned && R9PMath.NewerThan(a.thingIDNumber, newest))
                .OrderByDescending(a => a.thingIDNumber).FirstOrDefault();
        }

        private static bool Wearing(Arc arc)
        {
            var r = RecipeOf(arc);
            if (r?.ProducedThingDef == null || arc.other?.apparel == null || !R9PMath.ReadCoatKey(arc.key, out _, out int newest)) return false;
            return arc.other.apparel.WornApparel.Any(a => a.def == r.ProducedThingDef && R9PMath.NewerThan(a.thingIDNumber, newest));
        }

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !Round4Lives.Autumn(map) || !Round4Lives.RealWinter(map)) return null;
            var tailoring = R9PLives.Tailoring ?? WorkTypeDefOf.Crafting;
            if (!R9PLives.Does(p, tailoring) || !R9PMath.CoatTailor(ArcUtil.Level(p, SkillDefOf.Crafting))) return null;
            foreach (var o in home.Where(o => o != p && o.Map == map && ArcUtil.Opinion(p, o) >= R9PMath.CoatOpinion && Needs(o)).OrderByDescending(o => ArcUtil.Opinion(p, o)).Take(3))
            {
                var (bench, recipe) = Best(p, o);
                if (recipe == null) continue;
                return new ArcCandidate
                {
                    other = o, skill = SkillDefOf.Crafting, key = R9PMath.CoatKey(recipe.defName, Newest(map, recipe.ProducedThingDef)), name = recipe.ProducedThingDef.label,
                    weight = People.Passionate(ArcUtil.Skill(p, SkillDefOf.Crafting)) ? 1.3f : 1f
                };
            }
            return null;
        }

        /// <summary>After the measuring: a bill for the coat at the bench, first in its list, for the tailor. After it's made: they put it on.</summary>
        public override void Settle(Arc arc)
        {
            try
            {
                if (arc.stage == 0) Order(arc);
                else if (arc.stage == 1) PutOn(arc);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: a coat for the winter", e);
            }
        }

        private static void Order(Arc arc)
        {
            var p = arc.pawn;
            var r = RecipeOf(arc);
            var map = p?.MapHeld;
            if (r == null || map == null) return;
            var bench = map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>()
                .FirstOrDefault(b => b.Spawned && b.def.AllRecipes != null && b.def.AllRecipes.Contains(r) && b.CurrentlyUsableForBills());
            if (bench == null || bench.BillStack.Bills.Any(b => b.recipe == r && (b as Bill_Production)?.PawnRestriction == p)) return;
            if (!(r.MakeNewBill() is Bill_Production bill)) return;
            bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
            bill.repeatCount = 1;
            if (r.PawnSatisfiesSkillRequirements(p)) bill.SetPawnRestriction(p);
            VarietyThree.First(bench, bill);
            // The newest of its kind now: the coat is whatever is made after this.
            arc.key = R9PMath.CoatKey(r.defName, Newest(map, r.ProducedThingDef));
        }

        /// <summary>The other walks over and puts it on, when they're free to; otherwise the game's own dressing finds it.</summary>
        private static void PutOn(Arc arc)
        {
            var o = arc.other;
            var coat = Coat(arc);
            if (coat == null || o == null || o.CurJobDef == JobDefOf.Wear || !Round4Lives.Free(o) || o.Map != coat.Map || !o.CanReach(coat, PathEndMode.ClosestTouch, Danger.Some)) return;
            coat.SetForbidden(false, false);
            o.jobs?.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Wear, coat), JobTag.Misc);
        }

        /// <summary>Stage 1: made. Stage 2: worn (asked again, hour by hour, while they haven't put it on and are free to).</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.stage == 1) return Coat(arc) != null || Wearing(arc);
            if (arc.stage != 2) return false;
            if (Wearing(arc))
            {
                R9PLives.Sparkle(arc.other);
                return true;
            }
            try
            {
                PutOn(arc);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: the coat put on", e);
            }
            return false;
        }

        /// <summary>Made but never put on, for the lines that end it ([made]).</summary>
        public override IEnumerable<string> LineTags(Arc arc)
        {
            if (arc?.stage == 2 && Coat(arc) != null) yield return "made";
        }

        public override string Broken(Arc arc) => arc.stage < arc.def.LastStage && RecipeOf(arc) == null ? "gone" : null;
    }

    /// <summary>
    /// Nursed through (Rimfolk_R9P_Arc_Nursed): someone grown who doctors for the colony, and someone at home they like (or who
    /// likes them) laid low by an illness the body has to fight off (flu, plague, malaria, an infection: any the game tends and
    /// builds immunity to, a mod's too). Tending them and the others, the long nights until the illness is gone, a talk about it
    /// once they're up, and a first walk outside together. The key is the illness.
    /// </summary>
    public class R9PArcWorker_Nursed : ArcWorker
    {
        private static Hediff Illness(Pawn o)
        {
            if (o?.health?.hediffSet == null) return null;
            foreach (var h in o.health.hediffSet.hediffs)
            {
                var imm = h.TryGetComp<HediffComp_Immunizable>();
                if (R9PMath.NursedIllness(h.def.tendable, imm != null, imm != null && imm.FullyImmune)) return h;
            }
            return null;
        }

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, WorkTypeDefOf.Doctor)) return null;
            int medicine = ArcUtil.Level(p, SkillDefOf.Medicine);
            foreach (var o in home.Where(o => o != p && o.Map == p.Map && R9PMath.NursePair(medicine, ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p))).OrderByDescending(o => ArcUtil.Opinion(p, o)))
            {
                var ill = Illness(o);
                if (ill == null) continue;
                return new ArcCandidate { other = o, skill = SkillDefOf.Medicine, key = ill.def.defName, name = ill.def.label, weight = People.Passionate(ArcUtil.Skill(p, SkillDefOf.Medicine)) ? 1.3f : 1f };
            }
            return null;
        }

        /// <summary>The illness gone: none of it left in them.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            var o = arc.other;
            if (o == null || o.Dead || o.health?.hediffSet == null) return false;
            var d = DefDatabase<HediffDef>.GetNamedSilentFail(arc.key ?? "");
            return d == null || !o.health.hediffSet.HasHediff(d);
        }
    }

    /// <summary>
    /// A piece for the hall (Rimfolk_R9P_Arc_HallPiece): an artist of the colony's, here a while, and the colony's dining room or
    /// rec room with no art in it. They talk over what to make, make something good, and it is set up in the hall (the game's own
    /// install, a blueprint placed along a wall away from the doors); everyone comes to look at it. With the game's own hook off,
    /// enough work at it counts as made, and the piece is set up by the colony's own hands.
    /// </summary>
    public class R9PArcWorker_Hall : ArcWorker
    {
        public static Room Hall(Map map) =>
            map == null ? null : RoomUtil.DiningRooms(map).Concat(RoomUtil.ColonyRooms(map).Where(RoomUtil.IsRecRoom)).FirstOrDefault(r => r != null && !r.PsychologicallyOutdoors && !HasArt(r));

        public static bool HasArt(Room r) => r != null && r.ContainedAndAdjacentThings.Any(t => t.def.IsArt && t.GetRoom() == r);

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R9PLives.Does(p, R9PLives.Art)) return null;
            var skill = ArcUtil.Skill(p, SkillDefOf.Artistic);
            if (skill == null || skill.TotallyDisabled || !R9PMath.HallArtist(skill.Level, People.Passionate(skill), ArcUtil.DaysHere(p))) return null;
            if (Hall(p.Map) == null) return null;
            var other = R9PLives.FondestOf(p, home, 0);
            return other == null ? null : new ArcCandidate { other = other, skill = SkillDefOf.Artistic, weight = People.Passionate(skill) ? 1.2f : 0.9f };
        }

        /// <summary>The piece they made, still waiting in its crate (made as a piece of art the game packs to be set up).</summary>
        private static MinifiedThing Crate(Arc arc) => arc.madeThing != null && !arc.madeThing.Destroyed && arc.madeThing.ParentHolder is MinifiedThing m && m.Spawned ? m : null;

        /// <summary>A free cell along the hall's walls for it: nothing on it, away from the doors, where the game would let it stand.</summary>
        public static IntVec3 Spot(Room hall, ThingDef def, Map map)
        {
            if (hall == null || def == null || map == null) return IntVec3.Invalid;
            foreach (var c in hall.Cells.InRandomOrder().Take(400))
            {
                if (!c.InBounds(map) || !c.Standable(map) || c.GetThingList(map).Count > 0) continue;
                bool wall = false, door = false;
                foreach (var n in GenAdj.CellsAdjacent8Way(new TargetInfo(c, map)))
                {
                    if (!n.InBounds(map)) continue;
                    var e = n.GetEdifice(map);
                    if (e is Building_Door) door = true;
                    else if (e != null && e.def.passability == Traversability.Impassable) wall = true;
                }
                if (!wall || door) continue;
                if (!GenConstruct.CanPlaceBlueprintAt(def, c, Rot4.North, map).Accepted) continue;
                return c;
            }
            return IntVec3.Invalid;
        }

        /// <summary>Once made: a blueprint to set it up in the hall, for the colony's own hands.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage != 1) return;
            try
            {
                var crate = Crate(arc);
                var map = arc.pawn?.MapHeld;
                if (crate == null || map == null || InstallBlueprintUtility.ExistingBlueprintFor(crate) != null) return;
                var c = Spot(Hall(map), crate.InnerThing?.def, map);
                if (!c.IsValid) return;
                GenConstruct.PlaceBlueprintForInstall(crate, c, map, Rot4.North, Faction.OfPlayer);
                arc.tag = "placed";
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: a piece for the hall", e);
            }
        }

        /// <summary>Stage 2: it stands in a room where people gather.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            var t = arc.madeThing;
            if (arc.stage != 2 || t == null || t.Destroyed || !t.Spawned || t.def.category != ThingCategory.Building || !RoomUtil.IsCommonRoom(t.GetRoom())) return false;
            arc.tag = "installed";
            R9PLives.SetDown(t);
            return true;
        }
    }

    /// <summary>
    /// The year in a book (Rimfolk_R9P_Arc_WeatherBook): someone who likes to know things, here a while, starts writing down the
    /// weather, the land and the animals. Days at their studies, a talk with the one longest at the colony about the years
    /// before, a whole season turned and written down, and the book read out at supper; what it shows helps the research in hand.
    /// Its lines read the living land's character of the season (Weather/LandClimate.cs): a wet, dry, warm, cold, snowy or
    /// snowless one has lines of its own. The key is the season the last stage began in.
    /// </summary>
    public class R9PArcWorker_Book : ArcWorker
    {
        private static int SeasonNow(Map map) => map == null ? -1 : R9PMath.SeasonKey(GenLocalDate.Year(map), GenLocalDate.DayOfYear(map) / GenDate.DaysPerQuadrum);

        /// <summary>The one longest at the colony (never kin by design: by the years here), thinking no ill of them.</summary>
        private static Pawn OldestHand(Pawn p, List<Pawn> home) =>
            home.Where(o => o != p && Round4Lives.Grown(o) && ArcUtil.Opinion(o, p) >= 0).OrderByDescending(ArcUtil.DaysHere).FirstOrDefault();

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p)) return null;
            var skill = ArcUtil.Skill(p, SkillDefOf.Intellectual);
            if (skill == null || skill.TotallyDisabled || !R9PMath.BookKeeper(skill.Level, People.Passionate(skill), ArcUtil.DaysHere(p))) return null;
            var other = OldestHand(p, home);
            if (other == null || ArcUtil.DaysHere(other) <= ArcUtil.DaysHere(p)) return null;
            return new ArcCandidate { other = other, skill = SkillDefOf.Intellectual, weight = People.Passionate(skill) ? 1.1f : 0.8f };
        }

        /// <summary>Into the last stage of waiting: the season it began in.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage == 1) arc.key = SeasonNow(arc.pawn?.MapHeld).ToString();
        }

        /// <summary>Stage 2: the season has turned since.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate) =>
            arc.stage == 2 && int.TryParse(arc.key ?? "", out int start) && R9PMath.SeasonTurned(start, SeasonNow(arc.pawn?.MapHeld));

        /// <summary>The living land's character of the season now, for the lines ([wetseason], [dryseason] and so on).</summary>
        public override IEnumerable<string> LineTags(Arc arc)
        {
            var map = arc?.pawn?.MapHeld;
            string tag = null;
            try
            {
                if (map != null && LandClimate.Works(map)) tag = R9PMath.SeasonTag(LandClimate.SeasonNow(map).kind.ToString());
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: the season's character", e);
            }
            if (tag != null) yield return tag;
        }
    }

    // =====================================================================================================
    // Wishes
    // =====================================================================================================

    /// <summary>
    /// An evening bout (Rimfolk_R9P_Wish_Bout): someone who loves fighting up close asks for a bout in the evening with the
    /// colony's best fighter. Promised, the two are called to the colony's own bout in the open on an evening when both are free
    /// and the weather allows (Harm/DrillBouts.cs, the form "spar": pulled blows that only show, one in twenty-five landing for
    /// real through the shared harm budget, shown by word and mark), once a day until it's had; each finished bout teaches them.
    /// With answers not played out, the two practise their own way and it's had at once. other: the partner; baseline: 1 once
    /// had; targetValue: the day of the last call.
    /// </summary>
    public class R9PWishWorker_Bout : WishWorker
    {
        /// <summary>The bout running for a wish (by its id), kept for one game only: the bouts aren't saved either.</summary>
        private static readonly R4LGameCache<int, DrillBout> boutOf = new R4LGameCache<int, DrillBout>();

        private static bool CanFight(Pawn p) => p != null && !p.WorkTagIsDisabled(WorkTags.Violent) && !(ArcUtil.Skill(p, SkillDefOf.Melee)?.TotallyDisabled ?? true);

        private static bool CanBout(Pawn p) =>
            CanFight(p) && PlayOuts.OurPerson(p) && !p.DevelopmentalStage.Juvenile() && Together.Able(p) && Together.FreeTime(p) && PlayOuts.CanJoin(p)
            && PlayOuts.Interruptible(p) && !PlayOuts.NeedsPress(p) && p.GetLord() == null && DrillBouts.Of(p) == null && !OwnHappenings.Held(p);

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !CanFight(pawn)) yield break;
            var mine = ArcUtil.Skill(pawn, SkillDefOf.Melee);
            if (mine == null || !People.Passionate(mine)) yield break;
            var partner = map.mapPawns.FreeColonistsSpawned
                .Where(o => o != pawn && Round4Lives.Grown(o) && CanFight(o)
                            && R9PMath.BoutPair(mine.Level, ArcUtil.Level(o, SkillDefOf.Melee), ArcUtil.Opinion(pawn, o), ArcUtil.Opinion(o, pawn), Round4Lives.Rivals(pawn, o)))
                .OrderByDescending(o => ArcUtil.Level(o, SkillDefOf.Melee)).FirstOrDefault();
            if (partner == null) yield break;
            var c = Candidate(1f, "CC_R9P_Reason_Bout".Translate(pawn.Named("PAWN"), partner.Named("OTHER")).Resolve());
            c.other = partner;
            c.targetValue = -1f;
            yield return c;
        }

        public override bool StillValid(Wish w) => w.other != null && !w.other.Dead && w.other.IsColonist && CanFight(w.other) && !Round4Lives.Rivals(w.Beneficiary, w.other);

        public override LookTargets LookAt(Wish w) => w.other != null && w.other.Spawned ? new LookTargets(w.other) : base.LookAt(w);

        public override string OnPromised(Wish w)
        {
            if (PlayOuts.On && DrillBouts.Job != null && Harm.SystemOn(HarmKinds.Drills.system)) return "CC_R9P_Promise_Bout";
            // Without bouts on the map: the two practise their own way, and it's had.
            ArcUtil.Skill(w.Beneficiary, SkillDefOf.Melee)?.Learn(R9PMath.BoutXpOwn, true);
            ArcUtil.Skill(w.other, SkillDefOf.Melee)?.Learn(R9PMath.BoutXpOwn / 2f, true);
            w.baseline = 1f;
            return "CC_R9P_Promise_BoutOwn";
        }

        public override bool IsFulfilled(Wish w)
        {
            if (w.baseline >= 1f) return true;
            if (!w.promised) return false;
            var cache = boutOf.Now;
            if (cache.TryGetValue(w.id, out var bout) && bout != null)
            {
                if (!bout.over && Find.TickManager.TicksGame - bout.start <= 2 * GenDate.TicksPerHour) return false;
                cache.Remove(w.id);
                if (bout.swings > 0 || bout.hurt != null)
                {
                    if (bout.hurt == null && bout.swings >= HarmMath.DrillSwings * 2)
                    {
                        // together: the two have just finished their bout side by side.
                        ArcUtil.Skill(w.Beneficiary, SkillDefOf.Melee)?.Learn(R9PMath.BoutXpAsker, true);
                        ArcUtil.Skill(w.other, SkillDefOf.Melee)?.Learn(R9PMath.BoutXpPartner, true);
                    }
                    w.baseline = 1f;
                    return true;
                }
            }
            try
            {
                Call(w);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 9: an evening bout", e);
            }
            return false;
        }

        private static void Call(Wish w)
        {
            var a = w.Beneficiary;
            var b = w.other;
            var map = a?.MapHeld;
            if (map == null || b == null || !map.IsPlayerHome || !PlayOuts.On || DrillBouts.Job == null || !Harm.SystemOn(HarmKinds.Drills.system)) return;
            int today = GenLocalDate.Year(map) * 60 + GenLocalDate.DayOfYear(map);
            if (!HarmMath.DrillHour(GenLocalDate.HourOfDay(map)) || !R9PMath.BoutCallDue((int)w.targetValue, today)) return;
            if (PlayOuts.WhyNotNow(map, false) != null || !JoyUtility.EnjoyableOutsideNow(map)) return;
            if (!CanBout(a) || !CanBout(b) || a.Map != b.Map) return;
            var center = PlaySpots.OpenCell(map, a);
            if (!center.IsValid || !DrillBouts.Places(map, center, a, b, new List<IntVec3>(), out var ra, out var rb)) return;
            // apart: the two are called to their places from wherever they are; the bout begins once both stand there.
            if (!DrillBouts.Begin(map, a, b, ra, rb, false, false, false, "spar", HarmKinds.Drills, HarmSixMath.SparBlowChance)) return;
            boutOf.Now[w.id] = DrillBouts.Of(a);
            w.targetValue = today;
        }
    }

    /// <summary>
    /// Shown how to tend a wound (Rimfolk_R9P_Wish_FirstAid): someone grown who can hardly tend a wound, after a fight or with
    /// someone at home hurt, asks the colony's doctor to show them. Promised, a lesson at the doctor's side (the play-out
    /// engine's lesson: Medicine, a few hours); with answers not played out, the doctor shows them there and then (practice at
    /// once). other: the doctor.
    /// </summary>
    public class R9PWishWorker_FirstAid : R4LWishWorker_Visit
    {
        private static bool Hurt(Pawn o) => o?.health?.hediffSet != null && o.health.hediffSet.hediffs.Any(h => h is Hediff_Injury && !h.IsPermanent());

        private static bool AfterAFight(Map map) => map != null && map.storyState.LastThreatBigTick > 0 && Find.TickManager.TicksGame - map.storyState.LastThreatBigTick < GenDate.TicksPerDay * 3;

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn)) yield break;
            var mine = ArcUtil.Skill(pawn, SkillDefOf.Medicine);
            if (mine == null || mine.TotallyDisabled || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)) yield break;
            if (!AfterAFight(map) && !map.mapPawns.FreeColonistsSpawned.Any(o => o != pawn && Hurt(o))) yield break;
            var doctor = map.mapPawns.FreeColonistsSpawned.Where(o => o != pawn && Round4Lives.Grown(o) && R9PMath.FirstAidPair(mine.Level, ArcUtil.Level(o, SkillDefOf.Medicine)))
                .OrderByDescending(o => ArcUtil.Level(o, SkillDefOf.Medicine)).FirstOrDefault();
            if (doctor == null) yield break;
            var c = Candidate(AfterAFight(map) ? 1.2f : 0.8f, "CC_R9P_Reason_FirstAid".Translate(pawn.Named("PAWN"), doctor.Named("OTHER")).Resolve());
            c.other = doctor;
            yield return c;
        }

        public override bool StillValid(Wish w) => w.other != null && !w.other.Dead && w.other.IsColonist && w.Beneficiary?.MapHeld != null;

        public override LookTargets LookAt(Wish w) => w.other != null && w.other.Spawned ? new LookTargets(w.other) : base.LookAt(w);

        protected override string PromiseKey => "CC_R9P_Promise_FirstAid";

        protected override PlayOut Plan(Wish w)
        {
            var ctx = new DilemmaContext { map = w.Beneficiary?.MapHeld, a = w.Beneficiary, b = w.other, skill = SkillDefOf.Medicine };
            var e = new DilemmaEffect_Lesson
            {
                label = "CC_R9P_Play_FirstAid".Translate(w.other.Named("OTHER")).Resolve(),
                teacher = PlayWho.B,
                student = PlayWho.A,
                skill = SkillDefOf.Medicine,
                xpPerHour = R9PMath.FirstAidXpPerHour,
                hours = new IntRange(8, 18),
                duration = new FloatRange(2f, 3f)
            };
            return e.Begin(ctx);
        }

        protected override string Instead(Wish w)
        {
            var s = ArcUtil.Skill(w.Beneficiary, SkillDefOf.Medicine);
            if (s == null || s.TotallyDisabled) return null;
            s.Learn(R9PMath.FirstAidXpOwn, true);
            w.baseline = 1f;
            return "CC_R9P_Promise_FirstAidOwn";
        }
    }

    /// <summary>
    /// The herd in before dark (Rimfolk_R9P_Wish_HerdIn): a hunter of the wild has been seen near the colony (any of the land's
    /// predators, the game's or a mod's), the herd is out, and there's a barn or a pen to bring it into. Someone who handles the
    /// animals asks for it to be brought in. Promised, a work party walks the herd home in the evening (Animals/HerdHome.cs, the
    /// game's own roping); met too when the herd is home of an evening by any other hands.
    /// </summary>
    public class R9PWishWorker_HerdIn : R4LWishWorker_Visit
    {
        private static int PredatorsNear(Map map)
        {
            if (map == null) return 0;
            var center = TemplatePlanner.ColonyCenter(map);
            return map.mapPawns.AllPawnsSpawned.Count(a => a.RaceProps.Animal && a.RaceProps.predator && a.Faction == null && !a.Dead && !a.Position.Fogged(map)
                                                           && a.Position.InHorDistOf(center, R9PMath.PredatorNear));
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R9PLives.Does(pawn, WorkTypeDefOf.Handling)) yield break;
            int near = PredatorsNear(map);
            if (!R9PMath.HerdInWorth(near, HerdHome.Out(map).Count, HerdHome.HasShelter(map))) yield break;
            var c = Candidate(1.1f, "CC_R9P_Reason_HerdIn".Translate(pawn.Named("PAWN")).Resolve());
            yield return c;
        }

        public override bool StillValid(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return map != null && HerdHome.HasShelter(map) && (w.promised || PredatorsNear(map) > 0);
        }

        protected override string PromiseKey => "CC_R9P_Promise_HerdIn";

        /// <summary>The herd home of an evening, by whoever's hands.</summary>
        protected override bool MetOtherwise(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return w.promised && map != null && R9PMath.Dusk(GenLocalDate.HourOfDay(map)) && HerdHome.Out(map).Count == 0;
        }

        protected override PlayOut Plan(Wish w)
        {
            var ctx = new DilemmaContext { map = w.Beneficiary?.MapHeld, a = w.Beneficiary };
            var e = new DilemmaEffect_WorkParty
            {
                label = "CC_R9P_Play_HerdIn".Translate().Resolve(),
                tasks = new List<WorkTask> { WorkTask.Herd },
                count = 2,
                hours = new IntRange(16, 20),
                duration = new FloatRange(1f, 1.5f)
            };
            return e.Begin(ctx);
        }

        /// <summary>Answers not played out: the handlers bring the herd in with their own work; met when it's home of an evening.</summary>
        protected override string Instead(Wish w) => "CC_R9P_Promise_HerdInOwn";
    }

    /// <summary>
    /// A hot meal out to the field (Rimfolk_R9P_Wish_HotMeal): autumn, the crops ripe in the fields, three or more who grow for
    /// the colony, and meals in store for each. A cook asks to take a hot meal out to those at the harvest at midday. Promised,
    /// the cook goes round those working outside, a meal fetched from the stores for each, who eats it there (the play-out
    /// engine's rounds). Only with answers played out on the map.
    /// </summary>
    public class R9PWishWorker_HotMeal : R4LWishWorker_Visit
    {
        private static int Meals(Map map) =>
            map == null ? 0 : map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree).Where(t => t.def.ingestible != null && t.def.ingestible.IsMeal && !t.IsForbidden(Faction.OfPlayer)).Sum(t => t.stackCount);

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (!PlayOuts.On || map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !R9PLives.Does(pawn, R9PLives.Cooking)) yield break;
            int growers = map.mapPawns.FreeColonistsSpawned.Count(o => o != pawn && R9PLives.Does(o, WorkTypeDefOf.Growing));
            if (!R9PMath.HotMealWorth(Round4Lives.Autumn(map), GameCondition_Hail.Crops(map).Count, growers, Meals(map))) yield break;
            yield return Candidate(People.Passionate(ArcUtil.Skill(pawn, SkillDefOf.Cooking)) ? 1.2f : 0.9f, "CC_R9P_Reason_HotMeal".Translate(pawn.Named("PAWN")).Resolve());
        }

        public override bool StillValid(Wish w) => w.promised || Round4Lives.Autumn(w.Beneficiary?.MapHeld);

        protected override string PromiseKey => "CC_R9P_Promise_HotMeal";

        protected override PlayOut Plan(Wish w)
        {
            var ctx = new DilemmaContext { map = w.Beneficiary?.MapHeld, a = w.Beneficiary };
            var e = new DilemmaEffect_Rounds
            {
                label = "CC_R9P_Play_HotMeal".Translate().Resolve(),
                who = PlayWho.A,
                outdoors = true,
                serve = true,
                count = 6,
                hours = new IntRange(11, 14),
                duration = new FloatRange(1f, 1.5f)
            };
            return e.Begin(ctx);
        }

        protected override string Instead(Wish w) => null;
    }

    /// <summary>
    /// A look round the old ruins (Rimfolk_R9P_Wish_Ruins): old walls and wrecks of no one's out on the colony's land, away from
    /// home (the game's ancient remains, a mod's ruins: anything of no one's whose name says it is from the old days), and someone
    /// curious who would like to walk out and look round them. Promised, they walk out by day and spend an hour there; with
    /// answers not played out, they walk out to them. subjectKey: the cell of the ruin; subjectLabel: what it is.
    /// </summary>
    public class R9PWishWorker_Ruins : R4LWishWorker_Visit
    {
        private static bool Ruin(Thing t, Map map) =>
            t is Building b && b.Faction == null && b.Spawned && R9PMath.RuinName(b.def.defName) && !b.def.mineable && !b.Position.Fogged(map) && !b.Position.Roofed(map);

        /// <summary>The nearest ruin out on the land, away from home, they can reach.</summary>
        public static Thing FindRuin(Pawn p)
        {
            var map = p?.Map;
            if (map == null) return null;
            var home = map.areaManager?.Home;
            var center = TemplatePlanner.ColonyCenter(map);
            return map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial)
                .Where(t => Ruin(t, map) && t.Position.InHorDistOf(center, R9PMath.RuinsReach) && (home == null || !NearHome(home, t.Position, map)))
                .OrderBy(t => t.Position.DistanceToSquared(center)).Take(6).FirstOrDefault(t => p.CanReach(t, PathEndMode.Touch, Danger.Some));
        }

        private static bool NearHome(Area home, IntVec3 c, Map map)
        {
            foreach (var n in GenRadial.RadialCellsAround(c, R9PMath.RuinsFromHome, true))
                if (n.InBounds(map) && home[n]) return true;
            return false;
        }

        private static Thing At(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var cells = LifeNewMath.Decode(w.subjectKey);
            if (map == null || cells.Count == 0) return null;
            var c = new IntVec3(cells[0].x, 0, cells[0].z);
            return c.InBounds(map) ? c.GetThingList(map).FirstOrDefault(t => Ruin(t, map)) : null;
        }

        private static bool Curious(Pawn p) =>
            People.Passionate(ArcUtil.Skill(p, SkillDefOf.Intellectual)) || ArcUtil.Feeling(p, "Curiosity") != null || ArcUtil.Feeling(p, "Restless") != null;

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn) || !Curious(pawn)) yield break;
            var ruin = FindRuin(pawn);
            if (ruin == null) yield break;
            var c = Candidate(0.9f, "CC_R9P_Reason_Ruins".Translate(pawn.Named("PAWN"), ruin.def.label.Named("THING")).Resolve());
            c.subjectKey = LifeNewMath.Encode(new[] { (ruin.Position.x, ruin.Position.z) });
            c.subjectLabel = ruin.def.label;
            yield return c;
        }

        public override bool StillValid(Wish w) => At(w) != null;

        public override LookTargets LookAt(Wish w)
        {
            var t = At(w);
            return t != null ? new LookTargets(t) : base.LookAt(w);
        }

        protected override string PromiseKey => "CC_R9P_Promise_Ruins";

        protected override PlayOut Plan(Wish w)
        {
            var t = At(w);
            if (t == null) return null;
            var ctx = new HappeningContext { map = t.Map, a = w.Beneficiary, place = t };
            var e = new DilemmaEffect_Visit
            {
                label = "CC_R9P_Play_Ruins".Translate((w.subjectLabel ?? "").Named("THING")).Resolve(),
                who = PlayWho.A,
                to = PlaySpot.Place,
                hours = new IntRange(8, 17),
                duration = new FloatRange(1f, 1.5f)
            };
            return e.Begin(ctx);
        }

        protected override string Instead(Wish w)
        {
            var t = At(w);
            if (t == null || !Round4Lives.WalkTo(w.Beneficiary, t)) return null;
            w.baseline = 1f;
            return "CC_R9P_Promise_RuinsWalk";
        }
    }
}
