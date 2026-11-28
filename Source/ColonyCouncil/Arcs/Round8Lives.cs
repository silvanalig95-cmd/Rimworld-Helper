using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    // Content round 8, the colonists' own lives (docs/content-round-8-lives.md; the player's word of 28 November 2026,
    // "content round then please"). Four personal stories' workers, five wishes' workers, one ambition's goal and the three
    // quirks' words over the head. Each reads what the game and Rimfolk already keep; what a story or a wish needs to remember
    // it keeps in the fields they already save (a story's key and tag, a wish's subjectKey, baseline and targetValue). The
    // rules without game types are in Round8LivesMath.cs. The one hurt is the sparring bout's, through the shared budget.

    /// <summary>Helpers the round's stories, wishes and quirks share.</summary>
    public static class R8LLives
    {
        private static WorkTypeDef cooking;

        /// <summary>The game's cooking work (no DefOf of its own in the game's code).</summary>
        public static WorkTypeDef Cooking => cooking ??= DefDatabase<WorkTypeDef>.GetNamedSilentFail("Cooking");

        public static bool Does(Pawn p, WorkTypeDef w) => p?.workSettings != null && w != null && !p.WorkTypeIsDisabled(w) && p.workSettings.WorkIsActive(w);

        /// <summary>Wild game on the land: animals of nobody's, not hunters themselves, where the colony can see them.</summary>
        public static int WildGame(Map map)
        {
            if (map == null) return 0;
            int n = 0;
            foreach (var a in map.mapPawns.AllPawnsSpawned)
                if (a.RaceProps.Animal && a.Faction == null && !a.RaceProps.predator && !a.Position.Fogged(map) && ++n >= 50) break;
            return n;
        }

        /// <summary>The one at home who thinks best of them (opinion, never kin or a family line), at least this well.</summary>
        public static Pawn FondestOf(Pawn p, IEnumerable<Pawn> among, int atLeast, Pawn except = null) =>
            among.Where(o => o != null && o != p && o != except && !o.Dead && Round4Lives.Grown(o) && ArcUtil.Opinion(o, p) >= atLeast)
                .OrderByDescending(o => ArcUtil.Opinion(o, p) + ArcUtil.Opinion(p, o)).FirstOrDefault();

        /// <summary>A short walk to a cell, the game's own job (answers not played out on the map).</summary>
        public static bool WalkToCell(Pawn p, IntVec3 c)
        {
            if (!c.IsValid || !Round4Lives.Free(p) || !c.InBounds(p.Map) || !p.CanReach(c, PathEndMode.OnCell, Danger.Some)) return false;
            return p.jobs != null && p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, c), JobTag.Misc);
        }

        private static readonly R4LGameCache<int, (int hour, bool water)> waterOf = new R4LGameCache<int, (int hour, bool water)>();

        /// <summary>Shallow water near the colony's middle, open to the sky (the play-outs' own water place), looked for once an hour.</summary>
        public static bool WaterNear(Map map, Pawn p)
        {
            if (map == null) return false;
            int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
            var cache = waterOf.Now;
            if (cache.TryGetValue(map.uniqueID, out var k) && k.hour == hour) return k.water;
            bool water = PlaySpots.WaterCell(map, p).IsValid;
            if (cache.Count > 20) cache.Clear();
            cache[map.uniqueID] = (hour, water);
            return water;
        }

        // ---------------- The quirks' words over the head ----------------

        /// <summary>
        /// The three quirks of the round, each with its pool and when it fits (Immersion/HabitBubbles.cs calls this with its
        /// own list's Add): a word over a fresh kill, a mark left at the rock face while mining, and the morning's word on the
        /// weather out in the open.
        /// </summary>
        public static void Bubbles(Action<string, string, Func<Pawn, int, bool>> add)
        {
            if (add == null) return;
            add("Rimfolk_R8L_Quirk_WordOverKill", "Rimfolk_Pool_R8L_Kill", (p, hour) => p.Awake() && NearFreshKill(p));
            add("Rimfolk_R8L_Quirk_MarksTheRock", "Rimfolk_Pool_R8L_Rock", (p, hour) => p.Awake() && p.CurJobDef == JobDefOf.Mine);
            add("Rimfolk_R8L_Quirk_ReadsTheSky", "Rimfolk_Pool_R8L_Sky",
                (p, hour) => p.Awake() && hour >= 5 && hour < 10 && p.Spawned && p.Map != null && !p.Position.Roofed(p.Map));
        }

        /// <summary>A wild animal's body lying fresh beside them (the game's own corpse, a few hours dead).</summary>
        public static bool NearFreshKill(Pawn p)
        {
            if (p?.Map == null || !p.Spawned) return false;
            int now = Find.TickManager.TicksGame;
            foreach (var t in GenRadial.RadialDistinctThingsAround(p.Position, p.Map, R8LMath.KillNear, true))
            {
                if (!(t is Corpse c) || c.InnerPawn == null || !c.InnerPawn.RaceProps.Animal || c.InnerPawn.Faction != null) continue;
                if (R8LMath.FreshKill((now - c.timeOfDeath) / (float)GenDate.TicksPerHour)) return true;
            }
            return false;
        }
    }

    // =====================================================================================================
    // Personal stories
    // =====================================================================================================

    /// <summary>
    /// The first hunt (Rimfolk_R8L_Arc_FirstHunt): someone grown the colony sets to hunt who is still poor with a bow or a gun,
    /// a hunter at home much better who thinks well of them, and game on the land. Days out with the hunter (a mentorship,
    /// practice at shooting), a talk about the land and the tracks, their own first kill (the game's record), and a supper of
    /// it. The other is the hunter.
    /// </summary>
    public class R8LArcWorker_FirstHunt : ArcWorker
    {
        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var hunting = WorkTypeDefOf.Hunting;
            var shooting = SkillDefOf.Shooting;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R8LLives.Does(p, hunting) || p.WorkTagIsDisabled(WorkTags.Violent)) return null;
            var mine = ArcUtil.Skill(p, shooting);
            if (mine == null || mine.TotallyDisabled || !R8LMath.GameEnough(R8LLives.WildGame(p.Map))) return null;
            var hunter = home.Where(o => o != p && Round4Lives.Grown(o) && R8LLives.Does(o, hunting) && R8LMath.HuntPair(mine.Level, ArcUtil.Level(o, shooting))
                                         && ArcUtil.Opinion(o, p) >= 0)
                .OrderByDescending(o => ArcUtil.Level(o, shooting)).FirstOrDefault();
            if (hunter == null) return null;
            return new ArcCandidate { other = hunter, skill = SkillDefOf.Shooting, weight = People.Passionate(mine) ? 1.3f : 1f };
        }
    }

    /// <summary>
    /// The seam (Rimfolk_R8L_Arc_Seam): someone grown who mines for the colony, and a seam of ore showing in the rock near them
    /// (any resource rock, the game's or a mod's: a few blocks of one kind together, where the colony can see them). Days at
    /// the rock face (the game's record of cells mined), then the seam is marked for the game's own mining and dug out, and
    /// they tell someone about it. The key is the ore and the seam's cells; {NAME} is what it yields.
    /// </summary>
    public class R8LArcWorker_Seam : ArcWorker
    {
        private static bool Ore(ThingDef d) => d?.building != null && d.building.isResourceRock && d.building.mineableThing != null && d.mineable;

        /// <summary>The nearest seam they can reach: one ore's blocks together, up to a dozen, none marked for mining yet.</summary>
        public static (ThingDef ore, List<IntVec3> cells) FindSeam(Pawn p)
        {
            var map = p?.Map;
            if (map == null) return (null, null);
            var dm = map.designationManager;
            // Each seam looked at once, and only a few of them (a path is worked out for each).
            var tried = new HashSet<IntVec3>();
            int looked = 0;
            foreach (var c in GenRadial.RadialCellsAround(p.Position, R8LMath.SeamReach, true))
            {
                if (!c.InBounds(map) || tried.Contains(c) || c.Fogged(map)) continue;
                var e = c.GetEdifice(map);
                if (e == null || !Ore(e.def) || dm.DesignationAt(c, DesignationDefOf.Mine) != null) continue;
                var cells = Cluster(map, c, e.def);
                tried.UnionWith(cells);
                if (cells.Count < R8LMath.SeamMinCells) continue;
                if (++looked > 6) break;
                if (!p.CanReach(c, PathEndMode.Touch, Danger.Some)) continue;
                return (e.def, cells);
            }
            return (null, null);
        }

        private static List<IntVec3> Cluster(Map map, IntVec3 start, ThingDef ore)
        {
            var list = new List<IntVec3> { start };
            var seen = new HashSet<IntVec3> { start };
            for (int i = 0; i < list.Count && list.Count < R8LMath.SeamMaxCells; i++)
                foreach (var n in GenAdj.CellsAdjacentCardinal(list[i], Rot4.North, IntVec2.One))
                {
                    if (list.Count >= R8LMath.SeamMaxCells || !n.InBounds(map) || !seen.Add(n) || n.Fogged(map) || n.GetEdifice(map)?.def != ore) continue;
                    list.Add(n);
                }
            return list;
        }

        private static List<IntVec3> Cells(Arc arc) =>
            R8LMath.ReadSeamKey(arc.key, out _, out string cells) ? LifeNewMath.Decode(cells).Select(c => new IntVec3(c.x, 0, c.z)).ToList() : new List<IntVec3>();

        private static ThingDef OreOf(Arc arc) => R8LMath.ReadSeamKey(arc.key, out string def, out _) ? DefDatabase<ThingDef>.GetNamedSilentFail(def) : null;

        /// <summary>The seam's blocks still standing in the rock.</summary>
        private static int Left(Arc arc)
        {
            var map = arc.pawn?.MapHeld;
            var ore = OreOf(arc);
            return map == null || ore == null ? 0 : Cells(arc).Count(c => c.InBounds(map) && c.GetEdifice(map)?.def == ore);
        }

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R8LLives.Does(p, WorkTypeDefOf.Mining) || ArcUtil.Level(p, SkillDefOf.Mining) < R8LMath.SeamMinMining) return null;
            var (ore, cells) = FindSeam(p);
            if (ore == null) return null;
            var lands = Lands.Of(p.Map);
            bool rocky = lands.Contains("mountains") || lands.Contains("hills") || lands.Contains("caves") || lands.Contains("canyon") || lands.Contains("cliffs");
            return new ArcCandidate
            {
                other = R8LLives.FondestOf(p, home, 0),
                skill = SkillDefOf.Mining,
                key = R8LMath.SeamKey(ore.defName, LifeNewMath.Encode(cells.Select(c => (c.x, c.z)))),
                name = ore.building.mineableThing.label,
                weight = rocky ? 1.3f : 1f
            };
        }

        /// <summary>After the days at the rock face: the seam's blocks are marked for the game's own mining.</summary>
        public override void Settle(Arc arc)
        {
            if (arc.stage != 0) return;
            var map = arc.pawn?.MapHeld;
            var ore = OreOf(arc);
            if (map == null || ore == null) return;
            var dm = map.designationManager;
            foreach (var c in Cells(arc))
                if (c.InBounds(map) && c.GetEdifice(map)?.def == ore && dm.DesignationAt(c, DesignationDefOf.Mine) == null)
                    dm.AddDesignation(new Designation(c, DesignationDefOf.Mine));
        }

        /// <summary>The seam dug out: half its blocks or more gone from the rock.</summary>
        public override bool CustomGate(Arc arc, ArcGate gate) => arc.stage == 1 && R8LMath.SeamOut(Left(arc), Cells(arc).Count);

        public override string Broken(Arc arc) => arc.stage < arc.def.LastStage && OreOf(arc) == null ? "gone" : null;
    }

    /// <summary>
    /// A dish from home (Rimfolk_R8L_Arc_DishFromHome): someone grown who cooks for the colony, good enough at it and here long
    /// enough to miss where they came from, with a stove or a fire to cook at. They talk about the dish, cook their way back to
    /// it (the game's record of meals cooked), and serve it at a supper for everyone. The other is the one fondest of them,
    /// whom they tell first (the story only leans on them).
    /// </summary>
    public class R8LArcWorker_Dish : ArcWorker
    {
        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            var map = p?.Map;
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !R8LLives.Does(p, R8LLives.Cooking)) return null;
            if (!R8LMath.DishCook(ArcUtil.Level(p, SkillDefOf.Cooking), ArcUtil.DaysHere(p))) return null;
            if (!Avail.ColonyHas(map, d => Avail.IsWorkstationFor(d, SkillDefOf.Cooking))) return null;
            return new ArcCandidate { other = R8LLives.FondestOf(p, home, 0), skill = SkillDefOf.Cooking, weight = People.Passionate(ArcUtil.Skill(p, SkillDefOf.Cooking)) ? 1.2f : 0.9f };
        }
    }

    /// <summary>
    /// Sparring partners (Rimfolk_R8L_Arc_Sparring): someone grown who loves fighting hand to hand and isn't a master yet asks
    /// someone better at it to spar. Two evening bouts out in the open (the colony's own bouts, Harm/DrillBouts.cs: pulled
    /// blows that only show, one in twenty-five landing for real, through the shared harm budget and shown by the hurt one's
    /// word and a mark over them), or, with answers not played out on the map, practice at fighting by the game's own means;
    /// then a level gained, and the two are friends for it. A fight between them ends it.
    /// </summary>
    public class R8LArcWorker_Sparring : ArcWorker
    {
        /// <summary>The bout running for a story (by the colonist), kept for one game only: the bouts aren't saved either.</summary>
        private static readonly R4LGameCache<int, DrillBout> boutOf = new R4LGameCache<int, DrillBout>();

        private static bool CanFight(Pawn p) => p != null && !p.WorkTagIsDisabled(WorkTags.Violent) && !(ArcUtil.Skill(p, SkillDefOf.Melee)?.TotallyDisabled ?? true);

        /// <summary>Free for an evening's bout: up and about, at their free time, nothing that matters more, not held.</summary>
        private static bool CanBout(Pawn p) =>
            CanFight(p) && PlayOuts.OurPerson(p) && !p.DevelopmentalStage.Juvenile() && Together.Able(p) && Together.FreeTime(p) && PlayOuts.CanJoin(p)
            && PlayOuts.Interruptible(p) && !PlayOuts.NeedsPress(p) && p.GetLord() == null && DrillBouts.Of(p) == null && !OwnHappenings.Held(p);

        public override ArcCandidate Candidate(Pawn p, List<Pawn> home)
        {
            if (!Round4Lives.Grown(p) || !Round4Lives.AtHome(p) || !CanFight(p) || ArcUtil.Psychopath(p)) return null;
            var mine = ArcUtil.Skill(p, SkillDefOf.Melee);
            if (mine == null || !People.Passionate(mine)) return null;
            var partner = home.Where(o => o != p && Round4Lives.Grown(o) && CanFight(o) && !ArcUtil.Psychopath(o)
                                          && R8LMath.SparPair(mine.Level, ArcUtil.Level(o, SkillDefOf.Melee), ArcUtil.Opinion(p, o), ArcUtil.Opinion(o, p), Round4Lives.Rivals(p, o)))
                .OrderByDescending(o => ArcUtil.Opinion(p, o) + ArcUtil.Level(o, SkillDefOf.Melee) * 3 + Rand.Value * 10f).FirstOrDefault();
            return partner == null ? null : new ArcCandidate { other = partner, skill = SkillDefOf.Melee, key = R8LMath.SparKey(0, -1), weight = 1f };
        }

        /// <summary>
        /// The bouts: each evening (once a day) the two are called to a bout in the open when both are free; a finished bout
        /// teaches them both a little, one cut short by a real blow is told as such ([blow]). Two had, the stage moves on.
        /// </summary>
        public override bool CustomGate(Arc arc, ArcGate gate)
        {
            if (arc.stage != 1 || arc.pawn == null || arc.other == null) return false;
            R8LMath.ReadSparKey(arc.key, out int bouts, out int day);
            int id = arc.pawn.thingIDNumber;
            var cache = boutOf.Now;
            if (cache.TryGetValue(id, out var bout) && bout != null)
            {
                // Still going; one the bouts' own list let go of without an end (two hours on) is over all the same.
                if (!bout.over && Find.TickManager.TicksGame - bout.start <= 2 * GenDate.TicksPerHour) return false;
                cache.Remove(id);
                // A bout that never got going (one of them called away before a blow was traded) isn't counted.
                if (bout.swings > 0 || bout.hurt != null) bouts++;
                if (bout.hurt != null) arc.tag = "blow";
                else if (bout.swings >= HarmMath.DrillSwings * 2)
                {
                    // together: the two have just finished their bout side by side.
                    ArcUtil.Skill(arc.pawn, SkillDefOf.Melee)?.Learn(R8LMath.SparXpLearner, true);
                    ArcUtil.Skill(arc.other, SkillDefOf.Melee)?.Learn(R8LMath.SparXpPartner, true);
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
                CouncilLog.ErrorOnce("round 8: the sparring bout", e);
            }
            return false;
        }

        private static void Call(Arc arc, int bouts, int day)
        {
            var a = arc.pawn;
            var b = arc.other;
            var map = a.MapHeld;
            if (map == null || !map.IsPlayerHome || !PlayOuts.On || DrillBouts.Job == null || !Harm.SystemOn(HarmKinds.Drills.system)) return;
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

        public override string Broken(Arc arc) => arc.stage < arc.def.LastStage && ArcLives.FoughtSince(arc, arc.pawn, arc.other) ? "fight" : null;
    }

    // =====================================================================================================
    // Wishes
    // =====================================================================================================

    /// <summary>
    /// A day at the water (Rimfolk_R8L_Wish_Water): a hot summer day, someone grown at home, and shallow water near the colony
    /// open to the sky (the coast, a lake, a river, a mod's waters). Promised, an afternoon at the water with whoever is free
    /// (a gathering of the play-outs at their water place); with answers not played out, they walk down to the water.
    /// </summary>
    public class R8LWishWorker_Water : R4LWishWorker_Visit
    {
        private static bool Summer(Map map)
        {
            var s = GenLocalDate.Season(map);
            return s == Season.Summer || s == Season.PermanentSummer;
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn)) yield break;
            float temp = map.mapTemperature.OutdoorTemp;
            if (!R8LMath.WaterDay(Summer(map), temp >= 30f, temp) || !R8LLives.WaterNear(map, pawn)) yield break;
            yield return Candidate(temp >= 30f ? 1.2f : 0.9f, "CC_R8L_Reason_Water".Translate(pawn.Named("PAWN")).Resolve());
        }

        public override bool StillValid(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            return map != null && (w.promised || (map.mapTemperature.OutdoorTemp >= R8LMath.WaterMinTemp - 4f && R8LLives.WaterNear(map, w.Beneficiary)));
        }

        protected override string PromiseKey => "CC_R8L_Promise_Water";

        protected override PlayOut Plan(Wish w)
        {
            var ctx = new DilemmaContext { map = w.Beneficiary?.MapHeld, a = w.Beneficiary };
            var e = new DilemmaEffect_Gathering
            {
                label = "CC_R8L_Play_Water".Translate().Resolve(),
                target = DilemmaTarget.Colony,
                organizer = PlayWho.A,
                spots = new List<PlaySpot> { PlaySpot.Water },
                hours = new IntRange(11, 17),
                duration = new FloatRange(1.5f, 2f)
            };
            return e.Begin(ctx);
        }

        protected override string Instead(Wish w)
        {
            var p = w.Beneficiary;
            if (p?.Map == null || !R8LLives.WalkToCell(p, PlaySpots.WaterCell(p.Map, p))) return null;
            w.baseline = 1f;
            return "CC_R8L_Promise_WaterWalk";
        }
    }

    /// <summary>
    /// To see the newcomers (Rimfolk_R8L_Wish_Newcomers): animals from other lands have come onto the colony's land (the living
    /// land's newcomers, Nature/NewcomerArrivals.cs), one of them is in sight and no hunter of others, and someone keen on
    /// animals would like to go and look. Promised, they walk out to where it is and watch it a while; with answers not played
    /// out, they walk out to it. subjectKey: the kind; subjectLabel: its name.
    /// </summary>
    public class R8LWishWorker_Newcomers : R4LWishWorker_Visit
    {
        private static bool Fine(Pawn a, string kind, Map map) =>
            a != null && !a.Dead && a.Spawned && a.Map == map && a.Faction == null && a.RaceProps.Animal && !a.RaceProps.predator && !a.InMentalState
            && !a.Position.Fogged(map) && a.kindDef?.defName == kind;

        /// <summary>One of the kind on the land now, the nearest to the colony's middle.</summary>
        public static Pawn OneOf(Map map, string kind)
        {
            if (map == null || kind.NullOrEmpty()) return null;
            var center = TemplatePlanner.ColonyCenter(map);
            return map.mapPawns.AllPawnsSpawned.Where(a => Fine(a, kind, map) && a.Position.InHorDistOf(center, R8LMath.NewcomerReach))
                .OrderBy(a => a.Position.DistanceToSquared(center)).FirstOrDefault();
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            var book = NewcomerBook.Of(map);
            if (map == null || book == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !Round4Lives.AtHome(pawn)) yield break;
            if (!People.Passionate(pawn.skills?.GetSkill(SkillDefOf.Animals)) && ArcUtil.Feeling(pawn, "Curiosity") == null) yield break;
            foreach (var k in book.Kinds)
            {
                if (k == null || !k.animal || k.state == NewcomerState.Gone) continue;
                var a = OneOf(map, k.def);
                if (a == null) continue;
                string label = a.kindDef.GetLabelPlural();
                var c = Candidate(1f, "CC_R8L_Reason_Newcomers".Translate(pawn.Named("PAWN"), label.Named("KIND")).Resolve());
                c.subjectKey = k.def;
                c.subjectLabel = label;
                yield return c;
                yield break;
            }
        }

        public override bool StillValid(Wish w) => OneOf(w.Beneficiary?.MapHeld, w.subjectKey) != null;

        public override LookTargets LookAt(Wish w)
        {
            var a = OneOf(w.Beneficiary?.MapHeld, w.subjectKey);
            return a != null ? new LookTargets(a) : base.LookAt(w);
        }

        protected override string PromiseKey => "CC_R8L_Promise_Newcomers";

        protected override PlayOut Plan(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            var a = OneOf(map, w.subjectKey);
            if (a == null) return null;
            var ctx = new HappeningContext { map = map, a = w.Beneficiary, place = a };
            var e = new DilemmaEffect_Visit
            {
                label = "CC_R8L_Play_Newcomers".Translate((w.subjectLabel ?? "").Named("KIND")).Resolve(),
                who = PlayWho.A,
                to = PlaySpot.Place,
                hours = new IntRange(8, 18),
                duration = new FloatRange(1f, 1.5f)
            };
            return e.Begin(ctx);
        }

        protected override string Instead(Wish w)
        {
            var a = OneOf(w.Beneficiary?.MapHeld, w.subjectKey);
            if (a == null || !Round4Lives.WalkTo(w.Beneficiary, a)) return null;
            w.baseline = 1f;
            return "CC_R8L_Promise_NewcomersWalk";
        }
    }

    /// <summary>
    /// Meat put up for the winter (Rimfolk_R8L_Wish_Preserve): autumn on land with a real winter, plenty of raw meat in store,
    /// and one of the colony's benches can make a food of it that keeps (any recipe of the game's or a mod's whose product
    /// keeps a month or never rots: pemmican, a mod's jerky or tins). A cook asks; promised (or done by themselves), a bill for
    /// it at the bench. Met when that much more of it is in store. subjectKey: the recipe; baseline: what was in store;
    /// targetValue: how many more.
    /// </summary>
    public class R8LWishWorker_Preserve : WishWorker
    {
        private static readonly R4LGameCache<int, (int hour, List<(Building_WorkTable bench, RecipeDef recipe)> list)> knownOf =
            new R4LGameCache<int, (int hour, List<(Building_WorkTable bench, RecipeDef recipe)> list)>();

        private static bool Keeps(ThingDef d)
        {
            if (d?.ingestible == null || !d.IsNutritionGivingIngestible || d.IsDrug || d.IsCorpse || d.category != ThingCategory.Item) return false;
            var rot = d.GetCompProperties<CompProperties_Rottable>();
            return R8LMath.Keeps(rot != null, rot?.daysToRotStart ?? 0f);
        }

        private static bool FromMeat(RecipeDef r) => r.ingredients != null && r.ingredients.Any(i => i?.filter != null && i.filter.AllowedThingDefs.Any(d => d != null && d.IsMeat));

        private static int Meat(Map map)
        {
            int n = 0;
            foreach (var kv in map.resourceCounter.AllCountedAmounts)
                if (kv.Key != null && kv.Key.IsMeat) n += kv.Value;
            return n;
        }

        private static bool Stocked(RecipeDef r, Dictionary<ThingDef, int> stock)
        {
            foreach (var ing in r.ingredients ?? new List<IngredientCount>())
            {
                if (ing?.filter == null) continue;
                if (!ing.filter.AllowedThingDefs.Any(d => d != null && r.IsIngredient(d) && stock.TryGetValue(d, out int n) && n >= ing.CountRequiredOfFor(d, r, null))) return false;
            }
            return true;
        }

        private static List<(Building_WorkTable bench, RecipeDef recipe)> Options(Map map)
        {
            int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
            var known = knownOf.Now;
            if (known.TryGetValue(map.uniqueID, out var k) && k.hour == hour) return k.list;
            var list = new List<(Building_WorkTable, RecipeDef)>();
            var stock = Making.Stock(map);
            var seen = new HashSet<RecipeDef>();
            foreach (var b in map.listerBuildings.allBuildingsColonist)
            {
                if (!(b is Building_WorkTable bench) || !bench.Spawned || bench.def.AllRecipes == null || !bench.CurrentlyUsableForBills()) continue;
                foreach (var r in bench.def.AllRecipes)
                {
                    if (r == null || seen.Contains(r) || !r.AvailableNow || r.products.NullOrEmpty() || !Keeps(r.ProducedThingDef) || !FromMeat(r) || !Stocked(r, stock)) continue;
                    seen.Add(r);
                    list.Add((bench, r));
                }
            }
            if (known.Count > 20) known.Clear();
            known[map.uniqueID] = (hour, list);
            return list;
        }

        private static RecipeDef Recipe(Wish w) => DefDatabase<RecipeDef>.GetNamedSilentFail(w.subjectKey ?? "");

        private static Building_WorkTable Bench(Map map, RecipeDef r, bool usable = true) =>
            map == null || r == null ? null
                : map.listerBuildings.allBuildingsColonist.OfType<Building_WorkTable>().FirstOrDefault(b => b.Spawned && b.def.AllRecipes != null && b.def.AllRecipes.Contains(r) && (!usable || b.CurrentlyUsableForBills()));

        private static int Have(Map map, ThingDef d) => map == null || d == null ? 0 : map.resourceCounter.GetCount(d);

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !R8LLives.Does(pawn, R8LLives.Cooking)) yield break;
            if (!R8LMath.PreserveWorth(Round4Lives.Autumn(map), Round4Lives.RealWinter(map), Meat(map))) yield break;
            var options = Options(map);
            if (options.Count == 0) yield break;
            // One food that keeps, picked at random; of the recipes that make it, the smallest batch (pemmican, not the bulk).
            var food = options.Select(o => o.recipe.ProducedThingDef).Distinct().RandomElement();
            var pick = options.Where(o => o.recipe.ProducedThingDef == food).OrderBy(o => o.recipe.products[0].count).First();
            var d = pick.recipe.ProducedThingDef;
            float weight = People.Passionate(pawn.skills?.GetSkill(SkillDefOf.Cooking)) ? 1.2f : 0.9f;
            var c = Candidate(weight, "CC_R8L_Reason_Preserve".Translate(pawn.Named("PAWN"), d.label.Named("THING"), pick.bench.LabelNoCount.Named("BENCH")).Resolve());
            c.thingDef = d;
            c.subjectKey = pick.recipe.defName;
            c.subjectLabel = d.label;
            c.baseline = Have(map, d);
            c.targetValue = Math.Max(1, pick.recipe.products[0].count) * 2;
            yield return c;
        }

        public override bool IsFulfilled(Wish wish) => R8LMath.PreserveDone(Have(wish.Beneficiary?.MapHeld, wish.thingDef), (int)wish.baseline, (int)wish.targetValue);

        public override bool StillValid(Wish wish)
        {
            var map = wish.Beneficiary?.MapHeld;
            return Recipe(wish) != null && Bench(map, Recipe(wish), false) != null && (Round4Lives.Autumn(map) || Round4Lives.Winter(map));
        }

        public override float Progress(Wish wish) => wish.targetValue <= 0f ? -1f : UnityEngine.Mathf.Clamp01((Have(wish.Beneficiary?.MapHeld, wish.thingDef) - wish.baseline) / wish.targetValue);

        public override string ProgressText(Wish wish) =>
            "CC_R8L_Wish_Preserve_Progress".Translate(UnityEngine.Mathf.Max(0, Have(wish.Beneficiary?.MapHeld, wish.thingDef) - (int)wish.baseline), (int)wish.targetValue).Resolve();

        public override LookTargets LookAt(Wish wish)
        {
            var bench = Bench(wish.Beneficiary?.MapHeld, Recipe(wish), false);
            return bench != null ? new LookTargets(bench) : base.LookAt(wish);
        }

        public override string OnPromised(Wish wish) => Order(wish, false) ? "CC_R8L_Promise_Preserve" : null;

        public override string TrySelfHelp(Wish wish) => Order(wish, true) ? "CC_R8L_SelfHelp_Preserve" : null;

        /// <summary>A bill at the bench, first in its list: for anyone who cooks; done by themselves, for them when they can.</summary>
        private static bool Order(Wish wish, bool own)
        {
            var r = Recipe(wish);
            var p = wish.Beneficiary;
            var bench = Bench(p?.MapHeld, r);
            if (r == null || bench == null) return false;
            if (bench.BillStack.Bills.Any(b => b.recipe == r)) return true;
            try
            {
                if (!(r.MakeNewBill() is Bill_Production bill)) return false;
                bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                bill.repeatCount = R8LMath.PreserveCount;
                if (own && p != null && !p.Dead && p.IsColonist && r.PawnSatisfiesSkillRequirements(p)) bill.SetPawnRestriction(p);
                VarietyThree.First(bench, bill);
                return true;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("round 8: meat put up for the winter", e);
                return false;
            }
        }
    }

    /// <summary>
    /// Mended before the cold (Rimfolk_R8L_Wish_Mend): autumn on land with a real winter, and five or more of the colony's
    /// buildings in its home area damaged. A builder asks; promised, a work party of the game's own repairs, with the gaps in the
    /// roofs patched. Met when two in three of those it named are whole again. subjectKey: their cells; targetValue: how many.
    /// </summary>
    public class R8LWishWorker_Mend : WishWorker
    {
        private static bool Hurt(Thing t) =>
            t is Building b && b.Spawned && b.def.useHitPoints && !b.def.IsFrame && b.Faction == Faction.OfPlayer && (b.def.building?.repairable ?? true)
            && R8LMath.Damaged(b.HitPoints, b.MaxHitPoints);

        private static List<Thing> DamagedNow(Map map) => map == null ? new List<Thing>() : map.listerBuildingsRepairable.RepairableBuildings(Faction.OfPlayer).Where(Hurt).ToList();

        private static List<IntVec3> Cells(Wish w) => LifeNewMath.Decode(w.subjectKey).Select(c => new IntVec3(c.x, 0, c.z)).ToList();

        private static int Left(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) return 0;
            return Cells(w).Count(c => c.InBounds(map) && c.GetThingList(map).Any(Hurt));
        }

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn) || !R8LLives.Does(pawn, WorkTypeDefOf.Construction)) yield break;
            if (!Round4Lives.Autumn(map) || !Round4Lives.RealWinter(map)) yield break;
            var hurt = DamagedNow(map);
            if (!R8LMath.MendWorth(true, true, hurt.Count)) yield break;
            var cells = hurt.Take(40).Select(t => (t.Position.x, t.Position.z)).Distinct().ToList();
            float weight = People.Passionate(pawn.skills?.GetSkill(SkillDefOf.Construction)) ? 1.2f : 0.9f;
            var c = Candidate(weight, "CC_R8L_Reason_Mend".Translate(pawn.Named("PAWN"), cells.Count.Named("COUNT")).Resolve());
            c.subjectKey = LifeNewMath.Encode(cells);
            c.targetValue = cells.Count;
            yield return c;
        }

        public override bool IsFulfilled(Wish wish) => R8LMath.Mended(Left(wish), (int)wish.targetValue);

        public override bool StillValid(Wish wish)
        {
            var map = wish.Beneficiary?.MapHeld;
            return map != null && Cells(wish).Count > 0 && (Round4Lives.Autumn(map) || Round4Lives.Winter(map));
        }

        public override float Progress(Wish wish) => wish.targetValue <= 0f ? -1f : 1f - Left(wish) / wish.targetValue;

        public override string ProgressText(Wish wish) => "CC_R8L_Wish_Mend_Progress".Translate(Left(wish)).Resolve();

        public override LookTargets LookAt(Wish wish)
        {
            var map = wish.Beneficiary?.MapHeld;
            var t = map == null ? null : Cells(wish).Where(c => c.InBounds(map)).SelectMany(c => c.GetThingList(map)).FirstOrDefault(Hurt);
            return t != null ? new LookTargets(t) : base.LookAt(wish);
        }

        public override string OnPromised(Wish wish)
        {
            if (!PlayOuts.On) return "CC_R8L_Promise_MendOwn";
            var ctx = new DilemmaContext { map = wish.Beneficiary?.MapHeld, a = wish.Beneficiary };
            var e = new DilemmaEffect_WorkParty
            {
                label = "CC_R8L_Play_Mend".Translate().Resolve(),
                tasks = new List<WorkTask> { WorkTask.Repair, WorkTask.Roof },
                count = 3,
                hours = new IntRange(7, 16),
                duration = new FloatRange(2.5f, 3f)
            };
            try
            {
                return e.Begin(ctx) != null ? "CC_R8L_Promise_Mend" : "CC_R8L_Promise_MendOwn";
            }
            catch (Exception ex)
            {
                CouncilLog.ErrorOnce("round 8: mended before the cold", ex);
                return null;
            }
        }
    }

    /// <summary>
    /// Wild herbs gathered (Rimfolk_R8L_Wish_Herbs): ripe wild plants whose harvest is medicine growing on the colony's land,
    /// out of its fields (wild healroot, or a mod's wild medicinal plant: any plant the game harvests as medicine), and someone
    /// who doctors asks for them to be gathered. Promised (or done by themselves), each is marked for the game's own harvest.
    /// Met when seven in ten are in and the colony's hands brought in half as many harvests. subjectKey: the cells;
    /// targetValue: how many; baseline: the colony's harvests when it was asked.
    /// </summary>
    public class R8LWishWorker_Herbs : WishWorker
    {
        private static bool Herb(Plant p) =>
            p != null && !p.Destroyed && p.def.plant != null && !p.def.plant.IsTree && p.def.plant.harvestedThingDef != null && p.def.plant.harvestedThingDef.IsMedicine
            && p.HarvestableNow && p.LifeStage == PlantLifeStage.Mature;

        private static bool Wild(Plant p, Map map) => p.Spawned && !(p.Position.GetZone(map) is Zone_Growing) && p.Position.GetEdifice(map) == null && !p.Position.Fogged(map);

        private static List<IntVec3> Cells(Wish w) => LifeNewMath.Decode(w.subjectKey).Select(c => new IntVec3(c.x, 0, c.z)).ToList();

        private static IEnumerable<Plant> StillRipe(Wish w)
        {
            var map = w.Beneficiary?.MapHeld;
            if (map == null) yield break;
            foreach (var c in Cells(w))
                if (c.InBounds(map) && c.GetPlant(map) is Plant p && Herb(p))
                    yield return p;
        }

        private static float Harvested(Map map) => map == null ? 0f : map.mapPawns.FreeColonists.Sum(p => p.records?.GetValue(RecordDefOf.PlantsHarvested) ?? 0f);

        public override IEnumerable<WishCandidate> CandidatesFor(Pawn pawn)
        {
            var map = HomeMap(pawn);
            if (map == null || !map.IsPlayerHome || !Round4Lives.Grown(pawn)) yield break;
            if (!R8LLives.Does(pawn, WorkTypeDefOf.Doctor) && !People.Passionate(pawn.skills?.GetSkill(SkillDefOf.Medicine))) yield break;
            var dm = map.designationManager;
            var center = TemplatePlanner.ColonyCenter(map);
            var herbs = map.listerThings.ThingsInGroup(ThingRequestGroup.HarvestablePlant).OfType<Plant>()
                .Where(p => Herb(p) && Wild(p, map) && dm.DesignationOn(p, DesignationDefOf.HarvestPlant) == null && dm.DesignationOn(p, DesignationDefOf.CutPlant) == null)
                .OrderBy(p => p.Position.DistanceToSquared(center)).Take(20).ToList();
            if (!R8LMath.HerbsWorth(herbs.Count)) yield break;
            var what = herbs[0].def.plant.harvestedThingDef;
            var c = Candidate(People.Passionate(pawn.skills?.GetSkill(SkillDefOf.Medicine)) ? 1.2f : 0.9f,
                "CC_R8L_Reason_Herbs".Translate(pawn.Named("PAWN"), herbs[0].def.label.Named("PLANT"), herbs.Count.Named("COUNT")).Resolve());
            c.thingDef = what;
            c.subjectLabel = herbs[0].def.label;
            c.subjectKey = LifeNewMath.Encode(herbs.Select(p => (p.Position.x, p.Position.z)));
            c.targetValue = herbs.Count;
            c.baseline = Harvested(map);
            yield return c;
        }

        /// <summary>Brought in by the colony's hands: half as many harvests since it was asked as the plants it named, at least.</summary>
        private static bool BroughtIn(Wish wish) => Harvested(wish.Beneficiary?.MapHeld) - wish.baseline >= Cells(wish).Count / 2f;

        public override bool IsFulfilled(Wish wish) => R8LMath.HerbsIn(StillRipe(wish).Count(), Cells(wish).Count) && BroughtIn(wish);

        /// <summary>The herbs gone with nobody bringing them in (eaten by the deer, a fire, a blight): let go without blame.</summary>
        public override bool StillValid(Wish wish) => Cells(wish).Count > 0 && (!R8LMath.HerbsIn(StillRipe(wish).Count(), Cells(wish).Count) || BroughtIn(wish));

        public override float Progress(Wish wish) => wish.targetValue <= 0f ? -1f : 1f - StillRipe(wish).Count() / wish.targetValue;

        public override string ProgressText(Wish wish) => "CC_R8L_Wish_Herbs_Progress".Translate(StillRipe(wish).Count()).Resolve();

        public override LookTargets LookAt(Wish wish)
        {
            var p = StillRipe(wish).FirstOrDefault();
            return p != null ? new LookTargets(p) : base.LookAt(wish);
        }

        public override string OnPromised(Wish wish) => Mark(wish) ? "CC_R8L_Promise_Herbs" : null;

        public override string TrySelfHelp(Wish wish) => Mark(wish) ? "CC_R8L_SelfHelp_Herbs" : null;

        /// <summary>Each ripe herb still standing marked for the game's own harvest.</summary>
        private static bool Mark(Wish wish)
        {
            int marked = 0;
            foreach (var p in StillRipe(wish).ToList())
            {
                var dm = p.Map.designationManager;
                if (dm.DesignationOn(p, DesignationDefOf.HarvestPlant) == null)
                {
                    dm.RemoveAllDesignationsOn(p);
                    dm.AddDesignation(new Designation(p, DesignationDefOf.HarvestPlant));
                }
                marked++;
            }
            return marked > 0;
        }
    }

    // =====================================================================================================
    // Ambitions
    // =====================================================================================================

    /// <summary>
    /// Hands for the herd (Rimfolk_R8L_Amb_Handlers): two of the colony's grown people who can handle animals (Animals 6 or
    /// more), as Goal_SkillDepth counts them; pitched only for a colony with a herd to handle (three of its own animals or more).
    /// </summary>
    public class R8LGoal_Handlers : Goal_SkillDepth
    {
        public int animals = 3;

        public override bool Possible(Map map) => map != null && map.mapPawns.SpawnedColonyAnimals.Count >= animals && base.Possible(map);
    }
}
