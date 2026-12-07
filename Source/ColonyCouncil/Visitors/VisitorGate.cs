using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    [DefOf]
    public static class VisitorGateDefOf
    {
        public static JobDef Rimfolk_ChildWatchVisitor;

        static VisitorGateDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(VisitorGateDefOf));
        }
    }

    /// <summary>
    /// While they wait at the gate (content round B1, proposal 3, the player's go of 6 December 2026): a visitor held only
    /// by the colony's open letter about them (a peoples' event's group, a stranger) does something of their own near their
    /// spot (IdleGroup.Answer, in the idle hours), and now and then one of the colony's people comes over. A grown-up of a
    /// curious or sociable nature walks over to talk, about the thing the visitor came on where the talk has words for it
    /// (the outsiders' talk: a talk that goes well leaves the two a pair in the outsiders' book, as any chat does); a child
    /// walks over and stands watching, and the visitor says a word to them. A colonist who keeps away from strangers (shy, or
    /// who already dislikes them) never comes over, and one idle close by walks off. Once an hour (NpcMind's hour), cheap.
    /// </summary>
    public static class VisitorGate
    {
        private static readonly Dictionary<int, int> lastCome = new Dictionary<int, int>();
        private static Game game;

        private static int Now => Find.TickManager.TicksGame;

        private static void Fresh()
        {
            if (game == Current.Game) return;
            game = Current.Game;
            lastCome.Clear();
        }

        /// <summary>The visitors held for the colony's answer, each with the question that holds them, on the home maps.</summary>
        private static List<(Pawn x, DilemmaContext ctx)> Waiting()
        {
            var found = new List<(Pawn, DilemmaContext)>();
            var letters = Find.LetterStack?.LettersListForReading;
            if (letters == null) return found;
            var seen = new HashSet<int>();
            foreach (var l in letters)
            {
                if (!(l is ChoiceLetter_Dilemma d) || d.resolved || d.ctx == null) continue;
                var who = new List<Pawn>();
                if (d.ctx.stranger != null) who.Add(d.ctx.stranger);
                if (d.ctx is HappeningContext h && h.group != null) who.AddRange(h.group);
                foreach (var x in who)
                    if (x != null && seen.Add(x.thingIDNumber) && x.Spawned && x.Map != null && x.Map.IsPlayerHome && !x.Dead && !x.Downed
                        && x.Faction != Faction.OfPlayer && !x.IsPrisoner && VisitorTrade.HeldOnlyByLetter(x, out var ctx))
                        found.Add((x, ctx));
            }
            return found;
        }

        /// <summary>The hour: for each visitor held for the answer, now and then one of the colony's people comes over.</summary>
        internal static void Hour(int now)
        {
            if (!IdleHours.On) return;
            Fresh();
            try
            {
                foreach (var (x, ctx) in Waiting())
                {
                    if (MapFacts.DangerOf(x.Map) != StoryDanger.None || !x.Awake()) continue;
                    KeepAway(x);
                    if (lastCome.TryGetValue(x.thingIDNumber, out int last) && !VisitorGateMath.Waited(last, now, GenDate.TicksPerHour)) continue;
                    if (!Rand.Chance(VisitorGateMath.ComeChance)) continue;
                    if (ComeOver(x, ctx))
                    {
                        if (lastCome.Count > 200) lastCome.Clear();
                        lastCome[x.thingIDNumber] = now;
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("visitors waiting at the gate", e);
            }
        }

        /// <summary>What the colonist who comes over asks about: the event's subjects, else what has been going on lately.</summary>
        private static string Topic(DilemmaContext ctx) =>
            VisitorGateMath.TopicOf(ctx is HappeningContext h && h.incident != null ? EventSubjects.Of(h.incident)?.subjects : null);

        private static bool ComeOver(Pawn x, DilemmaContext ctx)
        {
            var map = x.Map;
            var near = map.mapPawns.FreeColonistsSpawned.Where(c => c.Position.InHorDistOf(x.Position, VisitorGateMath.ComeRange) && !c.Downed && c.Awake()
                                                                    && !c.InMentalState && !c.Drafted).ToList();
            if (near.Count == 0) return false;
            // A child of the colony, free: walks over and watches, a share of the time.
            var children = near.Where(c => c.DevelopmentalStage == DevelopmentalStage.Child && PlayOuts.Interruptible(c) && !KeepsAway(c, x)).ToList();
            if (children.Count > 0 && Rand.Chance(VisitorGateMath.ChildShare) && Watch(children.RandomElement(), x)) return true;
            // A grown-up of a curious or sociable nature: by how likely they are to start a talk with a stranger.
            string topic = Topic(ctx);
            var grown = near.Where(c => c.DevelopmentalStage.Adult()).Select(c => (c, w: Weight(c, x))).Where(t => t.w > 0f).ToList();
            for (int i = 0; i < 3 && grown.Count > 0; i++)
            {
                var pick = grown.RandomElementByWeight(t => t.w);
                grown.Remove(pick);
                if (OutsiderTalk.ComeOver(pick.c, x, topic)) return true;
            }
            return false;
        }

        /// <summary>How readily a grown-up of the colony goes over: none for one who keeps away from strangers.</summary>
        private static float Weight(Pawn c, Pawn x)
        {
            float w = OutsiderTalk.CuriousChance(c, x, out bool shy);
            if (VisitorGateMath.KeepsAway(shy, c.relations?.OpinionOf(x) ?? 0)) return 0f;
            return w;
        }

        private static bool KeepsAway(Pawn c, Pawn x)
        {
            OutsiderTalk.CuriousChance(c, x, out bool shy);
            return VisitorGateMath.KeepsAway(shy, c.relations?.OpinionOf(x) ?? 0);
        }

        /// <summary>A child walks over and stands watching them a while; the visitor says a word to the child as they get there.</summary>
        private static bool Watch(Pawn child, Pawn x)
        {
            if (VisitorGateDefOf.Rimfolk_ChildWatchVisitor == null || !child.CanReach(x, PathEndMode.Touch, Danger.None)) return false;
            if (!AnimalTempers.CellNear(child, x.Position, 3, out var cell, c => !c.InHorDistOf(x.Position, 1.5f))) return false;
            var job = AnimalTempers.Linger(VisitorGateDefOf.Rimfolk_ChildWatchVisitor, cell, x, VisitorGateMath.ChildWatchTicks, x);
            // together: the visitor's word to the child once the child stands beside them (IdleHours.Say through Speech.Say).
            AnimalArrivals.On(job, () =>
            {
                if (x.Spawned && child.Spawned && x.Awake()) IdleHours.Say(x, "answerchild", child);
            });
            child.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
            if (child.CurJob == job) return true;
            AnimalArrivals.Forget(job);
            return false;
        }

        /// <summary>A colonist who keeps away from strangers, idling close to the waiting visitor, walks off somewhere else.</summary>
        private static void KeepAway(Pawn x)
        {
            var map = x.Map;
            foreach (var c in map.mapPawns.FreeColonistsSpawned)
            {
                if (!c.Position.InHorDistOf(x.Position, VisitorGateMath.AwayRange) || c.Downed || c.Drafted || !c.Awake()) continue;
                var j = c.CurJobDef;
                if (j != JobDefOf.Wait_Wander && j != JobDefOf.GotoWander) continue;
                if (!KeepsAway(c, x)) continue;
                if (!CellFinder.TryFindRandomCellNear(c.Position, map, 14, cell => cell.Standable(map) && !cell.InHorDistOf(x.Position, 10f)
                                                                                    && c.CanReach(cell, PathEndMode.OnCell, Danger.None), out var away)) continue;
                var go = JobMaker.MakeJob(JobDefOf.GotoWander, away);
                go.locomotionUrgency = LocomotionUrgency.Walk;
                c.jobs.StartJob(go, JobCondition.InterruptForced, null, false, true);
                return;
            }
        }

        // ---------------- The report ----------------

        /// <summary>What a visitor held for the colony's answer is doing when they only stand about: waiting for it.</summary>
        internal static string Report(Pawn p)
        {
            var j = p?.CurJobDef;
            if (j != JobDefOf.Wait_Wander && j != JobDefOf.GotoWander && j != JobDefOf.Wait && j != JobDefOf.StandAndBeSociallyActive && j != JobDefOf.Wait_MaintainPosture) return null;
            return VisitorTrade.HeldOnlyByLetter(p, out _) ? "CC_Gate_Report_Waiting".Translate().Resolve() : null;
        }
    }
}
