using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    [DefOf]
    public static class GuestStandDefOf
    {
        public static JobDef Rimfolk_GuestCover;

        static GuestStandDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(GuestStandDefOf));
        }
    }

    /// <summary>A guest who fell standing with the colony: buried in one of the colony's graves, their people remember it.</summary>
    public class FallenGuest : IExposable
    {
        public int pawnId;
        public Faction faction;
        public string name;
        public int tick = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId");
            Scribe_References.Look(ref faction, "faction");
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref tick, "tick", -1);
        }
    }

    /// <summary>
    /// Armed guests stand when raiders come (content round B1, proposal 4, the player's go of 6 December 2026): the peoples'
    /// event visitors, the game's own visitor groups and a trade caravan's guards (the player's answer). Decided once a raid
    /// for each group, by the camps' own rule (NpcGiveTakeMath.BraveChance: someone brave and armed among them, not while
    /// cowards are half of them or their stay has turned sour), and only against raiders who are their enemies too. Those who
    /// stand, the grown who carry arms and will fight (in a caravan only its guards), go after the raiders as the game's own
    /// fighters hunt enemies (their duty for the raid; they stay in their own group throughout, so the caravan still leaves
    /// with its goods and the visit goes on afterwards); the rest take cover under a roof. Shown by one spoken line and a
    /// message naming who stood. When the raid is over they go back to their visit: their people noted ("aid"), each
    /// colonist who fought beside one of them left a pair in the outsiders' book and glad of it. A guest who fell in it and
    /// is buried in one of the colony's graves is remembered by their people ("mourned"). Every 250 ticks of a fight at home
    /// (Sched.RareFightSides), and nothing at all without one; Rimfolk's own visits stand by VisitorBrave.
    /// </summary>
    public static class GuestStand
    {
        public static bool On => NpcMind.On;

        private sealed class Stand
        {
            public Lord lord;
            public Faction faction;
            public Map map;
            public readonly List<Pawn> standers = new List<Pawn>();
            public readonly HashSet<(Pawn c, Pawn x)> beside = new HashSet<(Pawn, Pawn)>();
        }

        private static readonly Dictionary<int, Stand> stands = new Dictionary<int, Stand>();
        /// <summary>The groups decided for the raid now on (a group that did not stand is not asked again until it is over).</summary>
        private static readonly HashSet<int> decided = new HashSet<int>();
        private static Game game;

        private static int Now => Find.TickManager.TicksGame;

        /// <summary>True on the first look in a game just started or loaded.</summary>
        private static bool Fresh()
        {
            if (game == Current.Game) return false;
            game = Current.Game;
            stands.Clear();
            decided.Clear();
            return true;
        }

        // ---------------- Which groups ----------------

        /// <summary>
        /// A group that may stand: the game's own visitors and the peoples' event visitors at their spot, or a trade caravan
        /// at its trading spot; never Hospitality's guests, Rimfolk's own visits (VisitorBrave), or a people at odds with the colony.
        /// </summary>
        private static bool Eligible(Lord lord, out bool caravan)
        {
            caravan = false;
            var f = lord?.faction;
            if (f == null || f.IsPlayer || f.HostileTo(Faction.OfPlayer) || f.HasGoodwill && f.PlayerGoodwill < 0) return false;
            var t = lord.LordJob?.GetType();
            if (t == typeof(LordJob_VisitColony) || t == typeof(LordJob_VisitOnErrand)) return lord.CurLordToil is LordToil_DefendPoint;
            if (t == typeof(LordJob_TradeWithColony))
            {
                caravan = true;
                // The game's toil at the trading spot is internal to it: known by its name.
                return lord.CurLordToil is LordToil_DefendPoint || lord.CurLordToil?.GetType().Name == "LordToil_DefendTraderCaravan";
            }
            return false;
        }

        private static bool Guard(Pawn p) => p.GetTraderCaravanRole() == TraderCaravanRole.Guard;

        /// <summary>Theirs to decide: up, of the group, not held by one of Rimfolk's stories (an open letter about them is fine).</summary>
        private static bool Free(Pawn p) =>
            p != null && p.Spawned && !p.Dead && !p.Downed && p.RaceProps.Humanlike && !p.InMentalState && !p.IsQuestLodger()
            && (!VisitorTrade.HeldByStory(p) || VisitorTrade.HeldOnlyByLetter(p, out _));

        // ---------------- The look ----------------

        /// <summary>Every 250 ticks while a fight is on at home (and to stand down after one).</summary>
        internal static void Look()
        {
            bool loaded = Fresh();
            if (!On && stands.Count == 0 && !loaded) return;
            try
            {
                foreach (var map in Find.Maps)
                {
                    if (!map.IsPlayerHome) continue;
                    // After a load: those who stood before it (their duty is saved with them) stand on, or stand down below
                    // if the raid ended meanwhile (or the setting is off now).
                    if (loaded) Resume(map);
                    bool threat = MapFacts.ThreatOn(map);
                    if (!threat && !stands.Values.Any(s => s.map == map)) continue;
                    foreach (var lord in map.lordManager.lords.ToList())
                    {
                        bool real = threat && On && lord.faction != null && CampHarm.RealThreatOn(map, lord.faction);
                        if (stands.TryGetValue(lord.loadID, out var s))
                        {
                            if (real && Eligible(lord, out _)) Keep(s);
                            else Over(s);
                            continue;
                        }
                        if (!real)
                        {
                            decided.Remove(lord.loadID);
                            continue;
                        }
                        if (!Eligible(lord, out bool caravan)) continue;
                        if (!decided.Add(lord.loadID)) continue;
                        Decide(lord, caravan, map);
                    }
                }
                // A group gone from its map (left, or ended) while it stood.
                foreach (var s in stands.Values.ToList())
                    if (s.map?.lordManager == null || !s.map.lordManager.lords.Contains(s.lord)) Over(s);
                if (decided.Count > 200) decided.Clear();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guests' stand", e);
            }
        }

        /// <summary>The groups on the map whose guests stood before the load, taken up again as stands.</summary>
        private static void Resume(Map map)
        {
            foreach (var lord in map.lordManager.lords)
            {
                if (stands.ContainsKey(lord.loadID) || !Eligible(lord, out _)) continue;
                var already = lord.ownedPawns.Where(p => p.mindState?.duty?.def == DutyDefOf.HuntEnemiesIndividual && Free(p)).ToList();
                if (already.Count == 0) continue;
                var again = new Stand { lord = lord, faction = lord.faction, map = map };
                again.standers.AddRange(already);
                stands[lord.loadID] = again;
                decided.Add(lord.loadID);
            }
        }

        // ---------------- Deciding ----------------

        private static void Decide(Lord lord, bool caravan, Map map)
        {
            var f = lord.faction;
            var up = lord.ownedPawns.Where(Free).ToList();
            var grown = up.Where(p => !p.DevelopmentalStage.Juvenile()).ToList();
            if (grown.Count == 0) return;
            // Only raiders who are their enemies too: none of their own people's friends.
            if (!map.mapPawns.AllPawnsSpawned.Any(p => !p.Downed && !p.Dead && p.Faction != null && p.Faction != f && p.Faction.HostileTo(Faction.OfPlayer) && p.Faction.HostileTo(f)))
                return;
            bool fighting = GuestStandMath.FightingCalling(Peoples.CallingOf(f));
            bool Armed(Pawn p) => LordToil_VisitStand.Fights(p) && (!caravan || Guard(p));
            int brave = grown.Count(p => Armed(p) && GuestStandMath.Brave(NpcGiveTake.Brave(p), fighting, caravan && Guard(p)));
            int armed = grown.Count(Armed);
            int cowards = grown.Count(NpcGiveTake.Coward);
            // Their stay's mood stands in for a camp's temper with the colony: a sour stay never, a content one more likely.
            var mood = NpcMind.MoodOf(grown[0]);
            float tension = mood == NpcMood.Low ? 50f : 0f;
            int warm = mood == NpcMood.Content ? 2 : 0;
            if (!Rand.Chance(NpcGiveTakeMath.BraveChance(brave, cowards, armed, grown.Count, tension, warm))) return;
            var standers = grown.Where(p => GuestStandMath.Stands(true, LordToil_VisitStand.Fights(p), NpcGiveTake.Coward(p), caravan, Guard(p))).ToList();
            if (standers.Count == 0) return;
            var s = new Stand { lord = lord, faction = f, map = map };
            foreach (var p in standers)
            {
                Hunt(lord, p);
                s.standers.Add(p);
            }
            stands[lord.loadID] = s;
            // The rest take cover under a roof until it is over.
            foreach (var p in up.Where(p => !standers.Contains(p))) Cover(p);
            var hero = standers.FirstOrDefault(NpcGiveTake.Brave) ?? standers.RandomElement();
            NpcGiveTake.Say(hero, "brave", 1f);
            // together: the guests take up arms beside the colony against the raiders on the map.
            Notify.Message("CC_GuestStand_Stand".Translate(Names(standers).Named("NAMES"), (f.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                new LookTargets(standers), MessageTypeDefOf.NeutralEvent, Importance.Notable);
        }

        private static string Names(List<Pawn> ps) => ps.Select(p => p.LabelShort).ToCommaList(true);

        /// <summary>Their duty for the raid: the game's own hunting of enemies, from their spot.</summary>
        private static void Hunt(Lord lord, Pawn p)
        {
            var at = lord.CurLordToil?.FlagLoc ?? IntVec3.Invalid;
            p.mindState.duty = new PawnDuty(DutyDefOf.HuntEnemiesIndividual, at.IsValid ? at : p.Position);
            p.jobs?.EndCurrentJob(JobCondition.InterruptForced);
        }

        /// <summary>Under a roof and between walls near them, until the raid is over (or a few hours at most).</summary>
        private static void Cover(Pawn p)
        {
            if (GuestStandDefOf.Rimfolk_GuestCover == null || p.jobs == null) return;
            var map = p.Map;
            if (!CellFinder.TryFindRandomCellNear(p.Position, map, (int)GuestStandMath.CoverRange,
                    c => c.Roofed(map) && c.Standable(map) && c.GetFirstPawn(map) == null && c.GetRoom(map) is Room r && !r.PsychologicallyOutdoors && !r.IsPrisonCell
                         && !KeepOut.KeptFrom(p, c) && p.CanReach(c, PathEndMode.OnCell, Danger.Deadly), out var cell)) return;
            var job = JobMaker.MakeJob(GuestStandDefOf.Rimfolk_GuestCover, cell);
            job.count = GuestStandMath.CoverHours * GenDate.TicksPerHour;
            job.locomotionUrgency = LocomotionUrgency.Jog;
            p.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
        }

        // ---------------- While it lasts ----------------

        private static void Keep(Stand s)
        {
            foreach (var p in s.standers.ToList())
            {
                if (p.Dead)
                {
                    Fell(s, p);
                    s.standers.Remove(p);
                    continue;
                }
                // Downed, the game takes them out of their group: kept, should they die of it.
                if (!GuestStandMath.KeptStanding(p.Downed, p.Spawned && p.Map == s.map, p.GetLord() == s.lord))
                {
                    s.standers.Remove(p);
                    continue;
                }
                if (p.Downed) continue;
                // The group's own toil may hand out duties again: theirs for the raid is kept.
                if (p.mindState?.duty?.def != DutyDefOf.HuntEnemiesIndividual) Hunt(s.lord, p);
                // The colony's fighters close to them fought beside them.
                foreach (var c in s.map.mapPawns.FreeColonistsSpawned)
                    if (!c.Downed && c.Position.InHorDistOf(p.Position, GuestStandMath.FoughtBesideRange) && Fighting(c) && s.beside.Count < 60)
                        s.beside.Add((c, p));
            }
        }

        private static bool Fighting(Pawn c)
        {
            if (c.Drafted) return true;
            var d = c.CurJobDef;
            return d == JobDefOf.AttackMelee || d == JobDefOf.AttackStatic || d == JobDefOf.Wait_Combat;
        }

        /// <summary>One of them fell: kept until the colony buries them (or a month), and named to the colony.</summary>
        private static void Fell(Stand s, Pawn p)
        {
            var t = VisitorTracker.Instance;
            if (t?.fallen == null || s.faction == null || t.fallen.Any(x => x.pawnId == p.thingIDNumber)) return;
            t.fallen.Add(new FallenGuest { pawnId = p.thingIDNumber, faction = s.faction, name = p.LabelShort, tick = Now });
            while (t.fallen.Count > GuestStandMath.MaxFallen) t.fallen.RemoveAt(0);
        }

        // ---------------- Over ----------------

        private static void Over(Stand s)
        {
            stands.Remove(s.lord?.loadID ?? -1);
            decided.Remove(s.lord?.loadID ?? -1);
            try
            {
                // The dead, and the downed who may yet die of it (only a grave of the colony's names them, within the month).
                foreach (var p in s.standers.Where(p => GuestStandMath.Fallen(p.Dead, p.Downed)).ToList()) Fell(s, p);
                var back = s.standers.Where(p => !p.Dead && p.Spawned && p.GetLord() == s.lord).ToList();
                if (back.Count > 0 && s.lord?.CurLordToil != null)
                {
                    // Back to their visit: the group's own duties again.
                    s.lord.CurLordToil.UpdateAllDuties();
                    foreach (var p in back)
                        if (!p.Downed) p.jobs?.EndCurrentJob(JobCondition.InterruptForced);
                }
                if (s.faction == null) return;
                var by = back.FirstOrDefault(NpcGiveTake.Brave) ?? back.FirstOrDefault() ?? s.standers.FirstOrDefault();
                if (by != null)
                    // apart: told to the colony; the guests go back to their visit.
                    Notify.Message("CC_GuestStand_Over".Translate(by.Named("X"), (s.faction.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                        new LookTargets(by), MessageTypeDefOf.PositiveEvent, Importance.Notable);
                FactionMemory.Note(s.faction, "aid", null, GuestStandMath.AidWeight);
                var glad = new HashSet<Pawn>();
                foreach (var (c, x) in s.beside)
                {
                    if (c == null || x == null || c.Dead) continue;
                    // apart: remembered after the fight by both sides, in the outsiders' book (no words of their own).
                    Outsiders.Remember(c, x, OutsiderAct.Chat, "CC_GuestStand_Note".Translate(c.LabelShort.Named("PAWN"), x.LabelShort.Named("OTHER")).Resolve(),
                        GuestStandMath.FoughtRegard, GuestStandMath.FoughtWarmth, setLast: false, knowing: 2f);
                    if (glad.Count < 6 && glad.Add(c)) CouncilGameComponent.GiveThought(c, CampDefOf.Council_Camp_StoodWithUs);
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guests' stand over", e);
            }
        }

        // ---------------- The fallen, buried ----------------

        /// <summary>Once an hour: a guest who fell standing with the colony, now in one of its graves, is remembered by their people.</summary>
        internal static void Hourly(int now)
        {
            var t = VisitorTracker.Instance;
            if (t?.fallen == null || t.fallen.Count == 0) return;
            try
            {
                t.fallen.RemoveAll(x => x == null || x.faction == null || !GuestStandMath.StillWaiting(x.tick, now, GenDate.TicksPerDay));
                foreach (var map in Find.Maps)
                {
                    if (!map.IsPlayerHome || t.fallen.Count == 0) continue;
                    foreach (var g in map.listerBuildings.allBuildingsColonist.OfType<Building_Grave>())
                    {
                        var inner = g.HasCorpse ? g.Corpse?.InnerPawn : null;
                        if (inner == null) continue;
                        var x = t.fallen.FirstOrDefault(v => v.pawnId == inner.thingIDNumber);
                        if (x == null) continue;
                        t.fallen.Remove(x);
                        FactionMemory.Note(x.faction, "mourned", x.name);
                        // apart: told to the colony; the grave is on the map.
                        Notify.Message("CC_GuestStand_Buried".Translate(x.name.Named("NAME"), (x.faction.Name ?? "?").Named("FACTION")).Resolve().CapitalizeFirst(),
                            new LookTargets(g), MessageTypeDefOf.PositiveEvent, Importance.Notable);
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("guests' stand: the fallen", e);
            }
        }
    }

    /// <summary>
    /// A guest taking cover from a raid (GuestStand): to a cell under a roof and between walls, at a jog, and waiting there
    /// until no fight is left on the map (or the job's count, a few hours). The group's own duty takes over after.
    /// </summary>
    public class JobDriver_GuestCover : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (job.targetA.IsValid && pawn.Map != null) pawn.Map.pawnDestinationReservationManager.Reserve(pawn, job, job.targetA.Cell);
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.Downed || pawn.InMentalState);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
            var wait = ToilMaker.MakeToil("GuestCover");
            wait.tickIntervalAction = delta =>
            {
                if (pawn.IsHashIntervalTick(250, delta) && (pawn.Map == null || !MapFacts.ThreatOn(pawn.Map))) EndJobWith(JobCondition.Succeeded);
            };
            wait.defaultCompleteMode = ToilCompleteMode.Delay;
            wait.defaultDuration = Math.Max(600, job.count);
            yield return wait;
        }
    }
}
