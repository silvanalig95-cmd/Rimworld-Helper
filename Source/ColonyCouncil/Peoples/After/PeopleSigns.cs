using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// The peoples' moments shown (docs/content-B1-proposals.md, proposal 9): one sign for each answer's key moment that had
    /// none beyond the walk, when it happens on the map (the bell rung at a grave with a sound and a light rising, a name
    /// read or a tree planted at one, a lantern or a lamp lit after dark, the glass read, a gift handed over, a stray
    /// home, a wreck taken apart, the order's litters), Quiet Wonders' effects by name with the game's own as the fallback;
    /// and colonists near enough to see it stop and look up a few seconds, with a Doing line. A moment that waits for its
    /// visitor to stand at the place, or for the dark, is checked on the answers' own pass (PlayOutTracker, every 250 ticks)
    /// and only while one waits; none is kept with the game (a moment loaded halfway is let go).
    /// </summary>
    public static class PeopleSigns
    {
        private static int Now => Find.TickManager.TicksGame;

        public const string WatchJobName = "Rimfolk_After_Watch";

        private static JobDef watchJob;

        public static JobDef WatchJob => watchJob ??= DefDatabase<JobDef>.GetNamedSilentFail(WatchJobName);

        // ================= Looking up =================

        /// <summary>The Doing line of each look-up under way, by its job (unsaved: after a load, the job's own words).</summary>
        private static readonly Dictionary<int, string> reports = new Dictionary<int, string>();

        public static string Report(Job job) => job != null && reports.TryGetValue(job.loadID, out var r) ? r : null;

        /// <summary>The Doing line of a watch set going elsewhere (the onlookers at a people's work, PeopleOnlook).</summary>
        public static void SetReport(Job job, string line)
        {
            if (job == null || line.NullOrEmpty()) return;
            if (reports.Count > 60) reports.Clear();
            reports[job.loadID] = line;
        }

        /// <summary>Free to stop and look: up, awake, undrafted, in no ritual or party, at nothing that can't be put down a moment.</summary>
        private static bool Free(Pawn p)
        {
            if (p == null || !p.Spawned || p.Dead || p.Downed || p.Drafted || p.InMentalState || !p.Awake() || p.InBed() || p.GetLord() != null) return false;
            var job = p.CurJob;
            // Not from a meal, a patient's feeding or the like (PlayOuts.Interruptible), only from what can be put down.
            return job == null || (job.def.casualInterruptible && !job.playerForced && job.def != WatchJob && PlayOuts.Interruptible(p));
        }

        /// <summary>
        /// Colonists near <paramref name="at"/> who can see it (or those of <paramref name="among"/> within reach) stop and look
        /// a few seconds, three at most, with <paramref name="key"/> as their Doing line. Returns how many did.
        /// </summary>
        public static int LookUp(Map map, LocalTargetInfo at, string key, IEnumerable<Pawn> among = null, float radius = PeopleAfterMath.WatchRadius)
        {
            var def = WatchJob;
            if (def == null || map == null || !at.IsValid) return 0;
            try
            {
                var c = at.Cell;
                var who = (among ?? map.mapPawns.FreeColonistsSpawned)
                    .Where(p => p != null && p.Map == map && p.IsColonist && Free(p) && p.Position.InHorDistOf(c, radius) && (among != null || GenSight.LineOfSight(p.Position, c, map, true)))
                    .Where(p => !(at.Thing is Pawn t) || t != p)
                    .OrderBy(p => p.Position.DistanceToSquared(c)).Take(PeopleAfterMath.MaxWatchers).ToList();
                string line = key.Translate().Resolve();
                foreach (var p in who)
                {
                    var job = JobMaker.MakeJob(def, at);
                    job.count = PeopleAfterMath.WatchTicks(Rand.Value);
                    job.expiryInterval = job.count + 120;
                    reports[job.loadID] = line;
                    bool resume = p.CurJob != null && p.CurJob.def.suspendable;
                    p.jobs.StartJob(job, JobCondition.InterruptForced, null, resume);
                }
                if (reports.Count > 60) reports.Clear();
                return who.Count;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the peoples' moments: looking up", e);
                return 0;
            }
        }

        // ================= The signs =================

        /// <summary>A light rising from a grave: Quiet Wonders' memory lights, or the game's soft glow.</summary>
        private static void Lights(Map map, IntVec3 cell)
        {
            var at = cell.ToVector3Shifted();
            if (!QWPeople.Rung(map, at)) FleckMaker.ThrowLightningGlow(at, map, 0.9f);
        }

        /// <summary>The bell rung once at a grave: its sound, and a light rising.</summary>
        public static void Bell(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid) return;
            SoundDefOf.TinyBell?.PlayOneShot(SoundInfo.InMap(new TargetInfo(cell, map)));
            Lights(map, cell);
        }

        /// <summary>A lantern or a lamp's light at <paramref name="at"/>: Quiet Wonders' lantern light, or the game's fire glow.</summary>
        private static void Lamp(Map map, Vector3 at)
        {
            if (!QWSweep.LanternLight(map, at)) FleckMaker.ThrowFireGlow(at, map, 1f);
        }

        /// <summary>The glass read: Quiet Wonders' spark and the vials' glow, or the game's sparks and glow.</summary>
        private static void Glass(Map map, Vector3 at)
        {
            if (!QWSweep.Glass(map, at))
            {
                FleckMaker.ThrowMicroSparks(at, map);
                FleckMaker.ThrowLightningGlow(at, map, 0.7f);
            }
        }

        // ================= Moments waiting =================

        private sealed class Moment
        {
            public string kind;
            public Map map;
            public Pawn x;
            public IntVec3 cell;
            public int until;
        }

        private static readonly List<Moment> moments = new List<Moment>();

        public static void Forget()
        {
            moments.Clear();
            reports.Clear();
            gifts.Clear();
            PeopleOnlook.Forget();
            PeopleMourn.Forget();
            PeopleFaces.Forget();
        }

        /// <summary>An answer given: its moment, if it has one, waits for its visitor at the place, or for the dark.</summary>
        public static void Answered(HappeningContext hc, int option)
        {
            string kind = PeopleAfterMath.MomentOf(hc?.incident?.defName, option);
            if (kind == null || hc.map == null || hc.stranger == null) return;
            var cell = PeopleAfterMath.AtPlace(kind) ? hc.place?.Position ?? IntVec3.Invalid : IntVec3.Invalid;
            if (PeopleAfterMath.AtPlace(kind) && !cell.IsValid) return;
            moments.Add(new Moment { kind = kind, map = hc.map, x = hc.stranger, cell = cell, until = Now + PeopleAfterMath.MomentHours * GenDate.TicksPerHour });
        }

        /// <summary>The answers' pass (PlayOutTracker, every 250 ticks): each moment whose visitor stands at the place, or whose dark has come, is shown once.</summary>
        public static void Tick(int now)
        {
            PeopleOnlook.Tick(now);
            if (moments.Count == 0) return;
            for (int i = moments.Count - 1; i >= 0; i--)
            {
                var m = moments[i];
                var x = m.x;
                if (now > m.until || x == null || x.Dead || !x.Spawned || x.Map != m.map)
                {
                    if (now > m.until || x == null || x.Dead || x.Map != null && x.Map != m.map) moments.RemoveAt(i);
                    continue;
                }
                if (PeopleAfterMath.AtPlace(m.kind) && !x.Position.InHorDistOf(m.cell, PeopleAfterMath.MomentRadius)) continue;
                if (PeopleAfterMath.AfterDark(m.kind) && m.map.skyManager.CurSkyGlow >= PeopleAfterMath.DarkGlow) continue;
                moments.RemoveAt(i);
                try
                {
                    Show(m);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("the peoples' moments: " + m.kind, e);
                }
            }
        }

        private static void Show(Moment m)
        {
            var map = m.map;
            switch (m.kind)
            {
                case PeopleAfterMath.MomentBell:
                    Bell(map, m.cell);
                    LookUp(map, m.cell, "CC_After_Watch_Bell");
                    PeopleMourn.AtGrave(map, m.cell);
                    break;
                case PeopleAfterMath.MomentRoll:
                    Lights(map, m.cell);
                    LookUp(map, m.cell, "CC_After_Watch_Roll");
                    PeopleMourn.AtGrave(map, m.cell);
                    break;
                case PeopleAfterMath.MomentTree:
                    Lights(map, m.cell);
                    if (!QWSweep.Soil(map, m.cell, 0.6f)) FleckMaker.ThrowDustPuff(m.cell, map, 0.6f);
                    LookUp(map, m.cell, "CC_After_Watch_Tree");
                    PeopleMourn.AtGrave(map, m.cell);
                    break;
                case PeopleAfterMath.MomentLantern:
                    Lamp(map, m.x.DrawPos);
                    LookUp(map, m.x, "CC_After_Watch_Lantern");
                    break;
                case PeopleAfterMath.MomentLamp:
                    Lamp(map, m.x.DrawPos);
                    LookUp(map, m.x, "CC_After_Watch_Lamp");
                    break;
                case PeopleAfterMath.MomentGlass:
                    Glass(map, m.x.DrawPos);
                    LookUp(map, m.x, "CC_After_Watch_Glass");
                    break;
            }
        }

        // ================= Moments in the events' own code =================

        /// <summary>The plans handing a gift to a visitor (an answer's carry): sparkles at the hand-over (unsaved).</summary>
        private static readonly HashSet<PlayOut> gifts = new HashSet<PlayOut>();

        /// <summary>The carrying the answer just set going is a gift (PeopleAfterMath, "gift").</summary>
        public static void Gifts(List<PlayOut> plays)
        {
            if (plays == null) return;
            foreach (var p in plays)
                if (p != null && p.kind == PlayKind.Carry) gifts.Add(p);
            if (gifts.Count > 20) gifts.RemoveWhere(p => p.state == PlayState.Done);
        }

        /// <summary>A gift handed to a visitor (PlayGroups.HandOver): sparkles round them, or the game's heart, and those near look up.</summary>
        public static void HandedOver(PlayOut p, Pawn to)
        {
            if (p == null || to == null || !to.Spawned || !gifts.Contains(p)) return;
            try
            {
                if (QuietWondersFx.On && to.Map == Find.CurrentMap) QWPeople.Granted(to, false);
                else FleckMaker.ThrowMetaIcon(to.Position, to.Map, FleckDefOf.Heart);
                LookUp(to.Map, to, "CC_After_Watch_Gift");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the peoples' moments: a gift", e);
            }
        }

        /// <summary>One of the dead laid in a grave the Bell's undertakers dug (Callers.Buried): the bell rung over it, and those near look up.</summary>
        public static void Buried(string def, Map map, Building_Grave grave)
        {
            if (def != "Rimfolk_Evt_BellForTheDead" || map == null || grave == null || !grave.Spawned) return;
            try
            {
                Bell(map, grave.Position);
                LookUp(map, grave, "CC_After_Watch_Bell");
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the peoples' moments: the bell over a grave", e);
            }
        }

        /// <summary>A stray brought home (DilemmaEffect_StrayBack): the game's heart over it, and those near look up.</summary>
        public static void StrayHome(Pawn animal)
        {
            if (animal == null || !animal.Spawned) return;
            FleckMaker.ThrowMetaIcon(animal.Position, animal.Map, FleckDefOf.Heart);
            LookUp(animal.Map, animal, "CC_After_Watch_Stray");
        }

        /// <summary>A moment the event's code already shows (a mast raised, a rod set, a wreck taken apart): those near look up.</summary>
        public static void Seen(Map map, IntVec3 cell, string key)
        {
            if (map == null || !cell.IsValid) return;
            LookUp(map, cell, key);
        }

        /// <summary>The Wheel's wreck stripped (WheelWreck.Stripped): pieces flying from the last of it, and those near look up.</summary>
        public static void WreckStripped(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid) return;
            if (!QWSweep.Wreck(map, cell, ThingDefOf.Steel, 1f))
            {
                FleckMaker.ThrowMicroSparks(cell.ToVector3Shifted(), map);
                FleckMaker.ThrowDustPuff(cell, map, 1f);
            }
            LookUp(map, cell, "CC_After_Watch_Wreck");
        }
    }

    /// <summary>
    /// A colonist stops a few seconds to look at a moment of the peoples' (PeopleSigns.LookUp), facing it; or, as one of the
    /// onlookers at a people's work (PeopleOnlook, target B the place to stand), walks over, stands watching the worker a
    /// while for recreation, and goes once the work is done.
    /// </summary>
    public class JobDriver_AfterWatch : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (job.targetB.IsValid && pawn.Map != null) pawn.Map.pawnDestinationReservationManager.Reserve(pawn, job, job.targetB.Cell);
            return true;
        }

        public override string GetReport() => PeopleSigns.Report(job) ?? base.GetReport();

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.Downed || pawn.InMentalState || pawn.Drafted);
            bool onlook = PeopleOnlook.Is(job);
            if (onlook)
            {
                this.FailOn(() => pawn.Map != null && MapFacts.DangerOf(pawn.Map) != StoryDanger.None);
                this.FailOn(() => !(job.targetA.Thing is Pawn w) || !w.Spawned || w.Dead || w.Downed || w.Map != pawn.Map);
                yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            }
            var stay = ToilMaker.MakeToil("AfterWatch");
            stay.initAction = () =>
            {
                pawn.pather?.StopDead();
                if (onlook) PeopleOnlook.Arrived(pawn, job);
            };
            stay.tickIntervalAction = delta =>
            {
                var t = job.targetA;
                if (t.HasThing)
                {
                    if (!t.Thing.Spawned || t.Thing.Map != pawn.Map)
                    {
                        EndJobWith(JobCondition.Succeeded);
                        return;
                    }
                    pawn.rotationTracker.FaceTarget(t.Thing);
                }
                else if (t.IsValid) pawn.rotationTracker.FaceCell(t.Cell);
                if (onlook && PeopleOnlook.Watching(pawn, job, delta)) EndJobWith(JobCondition.Succeeded);
            };
            stay.defaultCompleteMode = ToilCompleteMode.Delay;
            stay.defaultDuration = Math.Max(60, job.count);
            stay.handlingFacing = true;
            if (onlook)
            {
                stay.socialMode = RandomSocialMode.Normal;
                stay.AddFinishAction(() => PeopleOnlook.Ended(job));
            }
            yield return stay;
        }
    }
}
