using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// The feasts' two new contests (the content round 10, docs/content-round-10-peoples.md), played in the frame of the feast's
    /// contests (FeastContests.cs: who may take part, when it starts, its look every 250 ticks, its end and its winner, who counts
    /// toward the feast's champion and its prize):
    /// <list type="bullet">
    /// <item>The felling: the colony's woodcutters and the guests each go to a grown tree near the gate (ordinary timber, nothing
    /// sown, in a zone or marked: DilemmaEffect_Felled.Fellable) and fell it with the game's own cutting, then the next; the most
    /// trees felled wins, the first to fell one of equal counts. The logs are the colony's (the game forbids those a guest cut: they
    /// are let go). Quiet Wonders' leaves and earth where a tree comes down, the game's dust without it.</item>
    /// <item>The shearing and milking: two of the colony's and two guests shear or milk the colony's beasts that are ready, with the
    /// game's own work, one beast after another; the most beasts done wins. The wool and the milk are the colony's.</item>
    /// </list>
    /// Nobody is hurt: it is the game's own work. Never one of the colony's drafted, in a break, down or on the player's own order.
    /// What is under way is the session's, as the frame's contests are.
    /// </summary>
    public static class R10PFeasts
    {
        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private sealed class Match
        {
            public ContestKind kind;
            public Map map;
            public int started;
            public readonly List<Pawn> entrants = new List<Pawn>();
            public readonly List<Thing> targets = new List<Thing>();
            public readonly Dictionary<Pawn, Thing> at = new Dictionary<Pawn, Thing>();
            public readonly Dictionary<Pawn, JobDef> job = new Dictionary<Pawn, JobDef>();
            public readonly Dictionary<Pawn, int> done = new Dictionary<Pawn, int>();
            public readonly Dictionary<Pawn, int> firstAt = new Dictionary<Pawn, int>();
            public readonly Dictionary<Thing, IntVec3> stump = new Dictionary<Thing, IntVec3>();
            public int firstId;
        }

        private static readonly Dictionary<int, Match> matches = new Dictionary<int, Match>();
        private static Game matchesGame;

        private static Dictionary<int, Match> Matches
        {
            get
            {
                if (matchesGame != Current.Game)
                {
                    matchesGame = Current.Game;
                    matches.Clear();
                }
                return matches;
            }
        }

        public static bool Ours(ContestKind k) => k == ContestKind.Felling || k == ContestKind.Shearing;

        // ================= Who and what =================

        /// <summary>One who may fell: grown, able to work with the hands; of the colony's, a woodcutter whose faith doesn't forbid it.</summary>
        public static bool CanFell(Pawn p, bool ours) =>
            p != null && !p.DevelopmentalStage.Juvenile() && (p.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) ?? false)
            && (!ours || !p.WorkTypeIsDisabled(WorkTypeDefOf.PlantCutting) && !Beliefs.Forbids(p, Belief.NoTreeCutting) && !Beliefs.Forbids(p, Belief.Indoors));

        /// <summary>One who may shear and milk: grown, able to work with the hands; of the colony's, a handler whose faith allows animal products.</summary>
        public static bool CanShear(Pawn p, bool ours) =>
            p != null && !p.DevelopmentalStage.Juvenile() && (p.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) ?? false)
            && (!ours || !p.WorkTypeIsDisabled(WorkTypeDefOf.Handling) && !Beliefs.Forbids(p, Belief.NoAnimalProducts));

        public static int Skill(Pawn p, ContestKind k) => p?.skills?.GetSkill(k == ContestKind.Felling ? SkillDefOf.Plants : SkillDefOf.Animals)?.Level ?? 0;

        /// <summary>Grown trees of ordinary timber near the gate that nobody has marked, nearest first.</summary>
        public static List<Plant> Trees(Map map, int max)
        {
            var gate = PlaySpots.GateCell(map, null);
            if (map == null || !gate.IsValid || max <= 0) return new List<Plant>();
            return GenRadial.RadialDistinctThingsAround(gate, map, R10PMath.TreeRadius, true).OfType<Plant>()
                .Where(t => DilemmaEffect_Felled.Fellable(t, map) && map.reachability.CanReach(gate, t, PathEndMode.Touch, TraverseParms.For(TraverseMode.PassDoors)))
                .OrderBy(t => t.Position.DistanceToSquared(gate)).Take(max).ToList();
        }

        /// <summary>The beast's wool or milk for this job (the game's own comps).</summary>
        private static CompHasGatherableBodyResource Gatherable(Pawn a, JobDef job) =>
            job == JobDefOf.Shear ? (CompHasGatherableBodyResource)a?.TryGetComp<CompShearable>() : a?.TryGetComp<CompMilkable>();

        private static bool Full(Pawn a, JobDef job) => Gatherable(a, job) is CompHasGatherableBodyResource c && c.ActiveAndFull;

        /// <summary>A beast of the colony's ready to be shorn or milked now (the game's own fullness), up and calm.</summary>
        public static bool Ready(Pawn a) =>
            a != null && a.Spawned && !a.Dead && !a.Downed && !a.InMentalState && a.Awake() && a.Faction == Faction.OfPlayer && (a.RaceProps?.Animal ?? false)
            && (Full(a, JobDefOf.Shear) || Full(a, JobDefOf.Milk));

        public static List<Pawn> Beasts(Map map) => map?.mapPawns.SpawnedColonyAnimals.Where(Ready).ToList() ?? new List<Pawn>();

        /// <summary>The game's own job for a beast: shearing when its wool is grown, else milking.</summary>
        private static JobDef JobFor(Pawn a) => Full(a, JobDefOf.Shear) ? JobDefOf.Shear : JobDefOf.Milk;

        /// <summary>Why the colony can't hold this one at this home now (the colony's own entrants are checked by the frame), or null.</summary>
        public static string WhyNot(ContestKind k, Map home)
        {
            if (k == ContestKind.Felling) return Trees(home, 2).Count < 2 ? FeastWords.P("CC_Feast_CWhy_Trees") : null;
            if (k == ContestKind.Shearing) return Beasts(home).Count < R10PMath.MinBeasts ? FeastWords.P("CC_Feast_CWhy_Beasts") : null;
            return null;
        }

        // ================= Starting one =================

        /// <summary>The contest begins with these of the colony's and these guests: what each is at. Why not, or null; the spot to look at.</summary>
        public static string Start(int plan, ContestKind k, Map map, List<Pawn> ours, List<Pawn> theirs, HashSet<Pawn> entrants, out IntVec3 spot)
        {
            spot = IntVec3.Invalid;
            Stop(plan);
            int perSide = k == ContestKind.Felling ? R10PMath.MaxFellers / 2 : R10PMath.MaxShearers / 2;
            ours = ours.Take(perSide).ToList();
            theirs = theirs.Take(perSide).ToList();
            if (ours.Count == 0 || theirs.Count == 0) return FeastWords.P("CC_Feast_Off_Nobody");
            var m = new Match { kind = k, map = map, started = Now, firstId = Find.UniqueIDsManager.GetNextThingID() };
            m.entrants.AddRange(ours.Concat(theirs));
            if (k == ContestKind.Felling)
            {
                var trees = Trees(map, R10PMath.TreesFor(m.entrants.Count));
                if (trees.Count < 2) return FeastWords.P("CC_Feast_CWhy_Trees");
                m.targets.AddRange(trees.Cast<Thing>());
            }
            else
            {
                var beasts = Beasts(map);
                if (beasts.Count < R10PMath.MinBeasts) return FeastWords.P("CC_Feast_CWhy_Beasts");
                m.targets.AddRange(beasts.Cast<Thing>());
            }
            foreach (var t in m.targets) m.stump[t] = t.Position;
            Matches[plan] = m;
            foreach (var x in m.entrants) entrants.Add(x);
            Assign(m);
            if (!m.at.Keys.Any(x => x.Faction == Faction.OfPlayer) || !m.at.Keys.Any(x => x.Faction != Faction.OfPlayer))
            {
                Stop(plan);
                return FeastWords.P("CC_Feast_Off_Nobody");
            }
            spot = m.targets[0].Position;
            return null;
        }

        /// <summary>One of the contest's free to be sent now: up, awake, not drafted or in a break, and (the colony's) on nothing of the player's.</summary>
        private static bool Free(Pawn x, Map map)
        {
            if (x == null || !x.Spawned || x.Map != map || x.Dead || x.Downed || x.InMentalState || x.Drafted || !x.Awake() || PeoplesReview.Held(x)) return false;
            var duty = x.mindState?.duty?.def;
            if (duty != null && duty.defName.StartsWith("ExitMap")) return false;
            return x.Faction != Faction.OfPlayer || PlayOuts.Interruptible(x) || x.CurJob?.def?.joyKind != null;
        }

        /// <summary>Those at nothing go to the nearest tree or beast nobody else is at, with the game's own job.</summary>
        private static void Assign(Match m)
        {
            var taken = new HashSet<Thing>(m.at.Values);
            foreach (var x in m.entrants)
            {
                if (m.at.ContainsKey(x) || !Free(x, m.map)) continue;
                var t = m.targets.Where(o => Open(m, o) && !taken.Contains(o) && x.CanReserveAndReach(o, PathEndMode.Touch, Danger.Some))
                    .OrderBy(o => o.Position.DistanceToSquared(x.Position)).FirstOrDefault();
                if (t == null) continue;
                var job = JobMaker.MakeJob(m.kind == ContestKind.Felling ? JobDefOf.CutPlant : JobFor(t as Pawn), t);
                // together: they walk to the tree or the beast and work it with the game's own job, tools and sound.
                x.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
                if (x.CurJob?.def != job.def || x.CurJob.targetA.Thing != t) continue;
                m.at[x] = t;
                m.job[x] = job.def;
                taken.Add(t);
            }
        }

        /// <summary>A tree still standing, a beast still ready.</summary>
        private static bool Open(Match m, Thing t) =>
            m.kind == ContestKind.Felling ? t != null && t.Spawned && !t.Destroyed : Ready(t as Pawn);

        // ================= Going on =================

        /// <summary>
        /// The look (every 250 ticks): trees down and beasts done counted to whoever was at them, the logs let go to the colony, the
        /// next sent off. True once it is over (nothing left, nobody at work, or <paramref name="timeUp"/>), with its winner.
        /// </summary>
        public static bool Step(int plan, bool timeUp, out Pawn winner, out int count)
        {
            winner = null;
            count = 0;
            if (!Matches.TryGetValue(plan, out var m)) return true;
            int now = Now;
            foreach (var kv in m.at.ToList())
            {
                var x = kv.Key;
                var t = kv.Value;
                bool open = m.kind == ContestKind.Felling ? Open(m, t) : Ready(t as Pawn) && Full(t as Pawn, JobOf(m, x));
                if (!open)
                {
                    m.at.Remove(x);
                    // Done: the tree is down, the beast shorn or milked (not only gone down or wandered off).
                    bool done = m.kind == ContestKind.Felling || (Gatherable(t as Pawn, JobOf(m, x))?.Fullness ?? 1f) < 0.5f;
                    if (!done) continue;
                    m.done[x] = (m.done.TryGetValue(x, out int n) ? n : 0) + 1;
                    if (!m.firstAt.ContainsKey(x)) m.firstAt[x] = now - m.started;
                    if (m.kind == ContestKind.Felling) Felled(m, t);
                    // What a guest's hands made (logs, wool, milk) is the colony's: the game forbids it to the colony.
                    Spoils(m, m.stump.TryGetValue(t, out var stump) ? stump : IntVec3.Invalid, x.Spawned ? x.Position : IntVec3.Invalid);
                    continue;
                }
                // Called away, or the job lost: free for the next.
                if (!Worked(x, t)) m.at.Remove(x);
            }
            bool left = m.targets.Any(t => Open(m, t));
            int limit = m.kind == ContestKind.Felling ? R10PMath.FellTicks : R10PMath.ShearTicks;
            if (!timeUp && left && now - m.started < limit)
            {
                Assign(m);
                if (m.at.Count > 0 || now - m.started < GenDate.TicksPerHour) return false;
            }
            var who = m.entrants.Where(x => m.done.ContainsKey(x)).ToList();
            int best = R10PMath.Winner(who.Select(x => m.done[x]).ToList(), who.Select(x => m.firstAt.TryGetValue(x, out int a) ? a : -1).ToList());
            if (best >= 0)
            {
                winner = who[best];
                count = m.done[winner];
                // together: said where the work ended, among those who took part.
                if (winner.Spawned) Outsiders.Say(winner, m.kind == ContestKind.Felling ? "feastfellwin" : "feastshearwin", null);
            }
            return true;
        }

        private static JobDef JobOf(Match m, Pawn x) => m.job.TryGetValue(x, out var j) ? j : null;

        private static bool Worked(Pawn x, Thing t) => x != null && x.Spawned && x.CurJob != null && x.CurJob.targetA.Thing == t
                                                       && (x.CurJobDef == JobDefOf.CutPlant || x.CurJobDef == JobDefOf.Shear || x.CurJobDef == JobDefOf.Milk);

        /// <summary>A tree down: Quiet Wonders' leaves and earth where it fell, the game's dust without it.</summary>
        private static void Felled(Match m, Thing t)
        {
            var map = m.map;
            if (map == null || !m.stump.TryGetValue(t, out var at)) return;
            if (!QWSweep.Felled(map, at, t as Plant)) FleckMaker.ThrowDustPuff(at, map, 1f);
        }

        /// <summary>The logs, wool or milk made since the contest began, lying by the stump or the one who did it, let go to the colony.</summary>
        private static void Spoils(Match m, params IntVec3[] near)
        {
            var map = m.map;
            if (map == null) return;
            foreach (var at in near)
            {
                if (!at.IsValid) continue;
                foreach (var c in GenRadial.RadialCellsAround(at, 2.9f, true))
                {
                    if (!c.InBounds(map)) continue;
                    foreach (var log in c.GetThingList(map).ToList())
                        if (log.def.category == ThingCategory.Item && log.thingIDNumber >= m.firstId && log.IsForbidden(Faction.OfPlayer))
                            log.SetForbidden(false, false);
                }
            }
        }

        // ================= Its end =================

        /// <summary>Whatever is under way stops: the guests put down their tools; the colony's own finish the tree or the beast they are at.</summary>
        public static void Stop(int plan)
        {
            if (!Matches.TryGetValue(plan, out var m)) return;
            Matches.Remove(plan);
            try
            {
                foreach (var kv in m.at)
                {
                    var x = kv.Key;
                    if (x.Faction != Faction.OfPlayer && Worked(x, kv.Value)) x.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("feasts: the felling or the shearing let go", e);
            }
        }

        /// <summary>For the dev tools: what is under way.</summary>
        public static string Describe() =>
            Matches.Count == 0 ? "none" : string.Join("; ", Matches.Values.Select(m => m.kind + ": " + string.Join(", ", m.entrants.Select(x => x.LabelShort + " " + (m.done.TryGetValue(x, out int n) ? n : 0)))));
    }
}
