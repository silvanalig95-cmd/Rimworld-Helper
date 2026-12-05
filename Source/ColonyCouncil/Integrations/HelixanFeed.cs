using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// Helixans going to corpses to feed (the rules: HelixanFeedMath). Alpha Genes' corpse feeding gene puts a hediff on
    /// its carrier that rots every corpse within five cells and feeds them from it, but only where they happen to stand;
    /// nothing sends them there. With this, one of the colony's own who carries it and gets hungry walks to the nearest
    /// corpse the colony doesn't need (raiders', strangers', wild animals', anything already rotting; none marked to strip;
    /// outside the home area first, where the smell troubles fewer people) and stays beside it until fed, Alpha Genes' own comp doing the
    /// feeding. With none in reach they eat as usual. The setting "Helixans feed at corpses (Alpha Genes)" turns it off.
    /// </summary>
    public static class HelixanFeed
    {
        public static bool On => RimfolkPatches.On && (ColonyCouncilMod.Settings?.helixanFeed ?? true) && Hediff != null && Job != null;

        private static HediffDef hediff;
        private static JobDef job;
        private static bool looked;

        private static HediffDef Hediff
        {
            get
            {
                Look();
                return hediff;
            }
        }

        public static JobDef Job
        {
            get
            {
                Look();
                return job;
            }
        }

        private static void Look()
        {
            if (looked) return;
            looked = true;
            hediff = DefDatabase<HediffDef>.GetNamedSilentFail(HelixanFeedMath.HediffName);
            job = DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_HelixanFeed");
        }

        /// <summary>Those a corpse didn't feed (their thing id), until when: they eat as usual meanwhile.</summary>
        private static readonly Dictionary<int, int> notFedUntil = new Dictionary<int, int>();

        /// <summary>One who carries Alpha Genes' corpse feeding (its hediff, which does the feeding).</summary>
        public static bool Feeds(Pawn p) => Hediff != null && p?.health?.hediffSet != null && p.health.hediffSet.HasHediff(Hediff);

        /// <summary>A corpse didn't feed them: ordinary food for a day.</summary>
        public static void NotFed(Pawn p)
        {
            if (p == null) return;
            notFedUntil[p.thingIDNumber] = Find.TickManager.TicksGame + GenDate.TicksPerDay;
        }

        /// <summary>The colony eats people: a fresh body is meat for its butcher.</summary>
        private static bool ColonyEatsPeople()
        {
            try
            {
                var ideo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
                return ideo != null && HelixanFeedMath.EatsPeople(ideo.PreceptsListForReading.Select(x => x?.def?.defName));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Someone of the colony's, or close to one of the colony (a direct relation to someone of it still alive: kin, a partner, a bond).</summary>
        private static bool Close(Pawn dead)
        {
            var rels = dead?.relations?.DirectRelations;
            if (rels == null) return false;
            foreach (var r in rels)
                if (r?.otherPawn != null && !r.otherPawn.Dead && r.otherPawn.Faction == Faction.OfPlayer)
                    return true;
            return false;
        }

        /// <summary>A corpse the colony doesn't need (HelixanFeedMath.MayFeedOn).</summary>
        public static bool MayFeedOn(Corpse c, bool eatsPeople)
        {
            var dead = c?.InnerPawn;
            if (dead?.RaceProps == null) return false;
            bool humanlike = dead.RaceProps.Humanlike;
            bool ours = humanlike && dead.Faction == Faction.OfPlayer;
            bool guest = (dead.guest != null && dead.guest.HostFaction == Faction.OfPlayer && !dead.IsPrisoner) || dead.IsQuestLodger();
            bool fresh = c.GetRotStage() == RotStage.Fresh;
            return HelixanFeedMath.MayFeedOn(dead.RaceProps.IsFlesh, humanlike, ours, guest, Close(dead), fresh, eatsPeople);
        }

        /// <summary>No corpse the colony needs lies near enough to rot while they feed at this one.</summary>
        private static bool Guarded(Corpse c, List<Thing> all, bool eatsPeople)
        {
            foreach (var t in all)
                if (t != c && t is Corpse o && o.Spawned && HelixanFeedMath.Near(o.Position.x - c.Position.x, o.Position.z - c.Position.z) && !MayFeedOn(o, eatsPeople))
                    return true;
            return false;
        }

        /// <summary>
        /// The feeding for someone hungry, or null: one of the colony's own who carries the gene, up and free to go, with a
        /// corpse the colony doesn't need in reach inside their allowed area (outside the home area first).
        /// </summary>
        public static Job JobFor(Pawn p)
        {
            if (!On || p?.Map == null || !p.Spawned || p.Downed || p.Drafted || p.InMentalState || p.IsPrisoner || p.Faction != Faction.OfPlayer) return null;
            if (p.RaceProps == null || !p.RaceProps.Humanlike || p.DevelopmentalStage.Baby() || !Feeds(p)) return null;
            if (notFedUntil.TryGetValue(p.thingIDNumber, out int until) && Find.TickManager.TicksGame < until) return null;
            var map = p.Map;
            var all = map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse);
            if (all == null || all.Count == 0) return null;
            bool eatsPeople = ColonyEatsPeople();
            var home = map.areaManager?.Home;
            bool Fits(Thing t, bool outsideOnly)
            {
                if (!(t is Corpse c) || !c.Spawned || c.IsBurning() || c.Position.Fogged(map) || !c.Position.InAllowedArea(p)) return false;
                if (outsideOnly && home != null && home[c.Position]) return false;
                // One the player has marked to strip: its gear would rot away with it.
                if (map.designationManager?.DesignationOn(c, DesignationDefOf.Strip) != null) return false;
                return MayFeedOn(c, eatsPeople) && !Guarded(c, all, eatsPeople);
            }
            var traverse = TraverseParms.For(p, Danger.Some);
            var req = ThingRequest.ForGroup(ThingRequestGroup.Corpse);
            var found = GenClosest.ClosestThingReachable(p.Position, map, req, PathEndMode.Touch, traverse, HelixanFeedMath.MostWalk, t => Fits(t, true))
                        ?? GenClosest.ClosestThingReachable(p.Position, map, req, PathEndMode.Touch, traverse, HelixanFeedMath.MostWalk, t => Fits(t, false));
            return found == null ? null : JobMaker.MakeJob(Job, found);
        }

        /// <summary>The corpse's gas, seen while they feed: Quiet Wonders' vapour in a dull green, else the game's smoke.</summary>
        public static void Mist(Map map, Thing corpse)
        {
            if (map == null || corpse == null || !corpse.Spawned) return;
            var at = corpse.DrawPos;
            if (!QuietWondersFx.Show(map, "QW_Vapor", at, new Color(0.34f, 0.36f, 0.2f, 0.5f), 0.8f)) FleckMaker.ThrowSmoke(at, map, 0.6f);
        }
    }

    /// <summary>
    /// A helixan beside a corpse while Alpha Genes' gene feeds them from it: up to it, then waiting there facing it, the
    /// corpse's gas rising, until they are fed, it is gone, or two hours have passed; when their food hasn't risen at all
    /// after a while, the corpse isn't feeding them and they eat as usual for a day.
    /// </summary>
    public class JobDriver_HelixanFeed : JobDriver
    {
        private int waited;
        private float startFood = 1f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref waited, "waited");
            Scribe_Values.Look(ref startFood, "startFood", 1f);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => pawn.Drafted);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            var feed = ToilMaker.MakeToil("HelixanFeed");
            feed.initAction = () =>
            {
                waited = 0;
                startFood = pawn.needs?.food?.CurLevelPercentage ?? 1f;
            };
            feed.tickIntervalAction = delta =>
            {
                var corpse = job.targetA.Thing;
                if (corpse != null) pawn.rotationTracker.FaceCell(corpse.Position);
                waited += delta;
                if (!pawn.IsHashIntervalTick(250, delta)) return;
                HelixanFeed.Mist(pawn.Map, corpse);
                var end = HelixanFeedMath.Stop(pawn.needs?.food?.CurLevelPercentage ?? 1f, startFood, waited);
                if (end == HelixanFeedEnd.Go) return;
                if (end == HelixanFeedEnd.NotFed) HelixanFeed.NotFed(pawn);
                EndJobWith(end == HelixanFeedEnd.Fed ? JobCondition.Succeeded : JobCondition.Incompletable);
            };
            feed.defaultCompleteMode = ToilCompleteMode.Never;
            feed.handlingFacing = true;
            yield return feed;
        }
    }

    /// <summary>
    /// Someone of the colony's looking for food (JobGiver_GetFood) who carries Alpha Genes' corpse feeding: a corpse the
    /// colony doesn't need in reach stands before the meal the game found (HelixanFeed.JobFor); with none, the game's own
    /// choice stands.
    /// </summary>
    [HarmonyPatch(typeof(JobGiver_GetFood), "TryGiveJob")]
    public static class Patch_HelixanFeedHungry
    {
        private static bool broken;

        public static void Postfix(JobGiver_GetFood __instance, Pawn pawn, ref Job __result)
        {
            if (broken || pawn?.RaceProps == null || !pawn.RaceProps.Humanlike || pawn.Faction != Faction.OfPlayer || !HelixanFeed.On) return;
            try
            {
                if (__result == null && !Patch_PetHuntsHungry.Wants(__instance, pawn)) return;
                var feed = HelixanFeed.JobFor(pawn);
                if (feed != null) __result = feed;
            }
            catch (Exception e)
            {
                broken = true;
                CouncilLog.ErrorOnce("helixans feeding at corpses", e);
            }
        }
    }
}
