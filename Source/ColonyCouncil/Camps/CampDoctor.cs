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
    /// The colony's doctor for a camp's hurt, paid in silver (NPC mind 3, point 11: camps use the colony's things, "its
    /// doctor for silver"). One of a camp's people hurt, with no healer of their own up to it (Camp.Healer), lies down in
    /// their camp bed (or on the ground by their fire, in a camp with no bed for them) and asks; the colony is told. A
    /// doctor of the colony's walks over at their Doctor work (WorkGiver_TendCamper) and tends them with the colony's plainest medicine from its home area, and for each tend the
    /// camp pays (NpcShopMath.DoctorFee: the medicine's worth and a fee by the doctor's skill), the silver set down beside
    /// the doctor: from the one tended, their trader or the coin the camp brought for the road. Asks are kept a while
    /// (NpcShopMath.DoctorAskHours) and not saved: after a load the hurt ask again.
    /// </summary>
    public static class CampDoctor
    {
        private static readonly Dictionary<int, (Pawn p, int at)> asked = new Dictionary<int, (Pawn, int)>();
        private static Game game;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static void Fresh()
        {
            if (game == Current.Game) return;
            game = Current.Game;
            asked.Clear();
        }

        /// <summary>They asked for the colony's doctor a while ago, and are still hurt and with their camp.</summary>
        public static bool Asked(Pawn p)
        {
            Fresh();
            if (p == null || !asked.TryGetValue(p.thingIDNumber, out var a)) return false;
            if (Now - a.at > NpcShopMath.DoctorAskHours * GenDate.TicksPerHour || p.Dead || !p.Spawned || !(p.health?.HasHediffsNeedingTend() ?? false)
                || CampTracker.CampOf(p) == null)
            {
                asked.Remove(p.thingIDNumber);
                return false;
            }
            return true;
        }

        /// <summary>Those on this map who asked and still wait for the colony's doctor.</summary>
        public static List<Pawn> Patients(Map map)
        {
            Fresh();
            var list = new List<Pawn>();
            if (map == null || asked.Count == 0) return list;
            foreach (var a in asked.Values.ToList())
                if (a.p != null && a.p.Map == map && Asked(a.p))
                    list.Add(a.p);
            return list;
        }

        /// <summary>Lying for the doctor: in their camp bed, or on the ground (their ask's lying down).</summary>
        public static bool Lying(Pawn p) => p != null && (p.InBed() || p.CurJobDef == JobDefOf.LayDown && p.GetPosture() != PawnPosture.Standing);

        private static JobDef groundTend;

        /// <summary>The colony's doctor's tending of one lying on the ground by their fire (JobDriver_TendCamperGround).</summary>
        public static JobDef GroundTend => groundTend ??= DefDatabase<JobDef>.GetNamedSilentFail("Rimfolk_TendCamperGround");

        /// <summary>One of the colony's people who can doctor and has the work on.</summary>
        private static bool Doctor(Pawn c) =>
            c != null && !c.Downed && !c.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && (c.workSettings?.WorkIsActive(WorkTypeDefOf.Doctor) ?? false);

        /// <summary>
        /// The hurt one of a camp with no healer of their own up to it: to their camp bed, or on the ground by their fire when
        /// the camp has none for them (furs on the ground, the player's answer of 6 December 2026: "Yes"), asking for the
        /// colony's doctor (the colony told once in a while), when the colony has a doctor and the camp has coin to pay. Null
        /// otherwise.
        /// </summary>
        internal static Job AskJob(Camp camp, Pawn pawn)
        {
            if (!NpcMind.On || camp == null || pawn?.Map == null || pawn.Downed || camp.phase != CampPhase.Living || camp.Hostile) return null;
            if (camp.HurtOwn != pawn || camp.Healer(pawn) != null) return null;
            var map = pawn.Map;
            try
            {
                if (!map.mapPawns.FreeColonistsSpawned.Any(Doctor)) return null;
                // Their camp bed, else (a camp with none, or none free) on the ground by their fire, as they sleep there.
                var bed = camp.BedFor(pawn);
                if (bed != null && !pawn.CanReserveAndReach(bed, PathEndMode.OnCell, Danger.Some, bed.SleepingSlotsCount, 0)) bed = null;
                var ground = IntVec3.Invalid;
                if (bed == null)
                {
                    // Where they lie already, by the fire, they stay.
                    var here = pawn.Position;
                    if (here.InHorDistOf(camp.FireCell, 6f) && here != camp.FireCell && here.Standable(map) && here.GetEdifice(map) == null) ground = here;
                    else if (!CellFinder.TryFindRandomCellNear(camp.FireCell, map, 4, c => c.Standable(map) && c != camp.FireCell && c.GetFirstPawn(map) == null
                                                                                           && c.GetEdifice(map) == null && pawn.CanReach(c, PathEndMode.OnCell, Danger.Some), out ground))
                        return null;
                }
                if (!Asked(pawn))
                {
                    // Coin for it first: their own, else the camp's (their trader's purse, the coin for the road).
                    bool coin = pawn == camp.trader ? RimMarketStall.SilverIn(pawn) >= VisitorTradeMath.LeastSilver : camp.CoinFor(pawn);
                    if (!coin) return null;
                    if (asked.Count > 100) asked.Clear();
                    asked[pawn.thingIDNumber] = (pawn, Now);
                    Notify.Message((bed != null ? "CC_CampDoctor_Asked" : "CC_CampDoctor_AskedGround").Translate(pawn.Named("PAWN"), (pawn.Faction?.Name ?? "?").Named("FACTION")).Resolve(),
                        new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, Importance.Notable);
                }
                if (bed != null) return JobMaker.MakeJob(JobDefOf.LayDown, bed);
                // On the ground: lying there a while for the doctor, then asked again.
                var lie = JobMaker.MakeJob(JobDefOf.LayDown, ground);
                lie.expiryInterval = GenDate.TicksPerHour * 2;
                lie.checkOverrideOnExpire = false;
                return lie;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a camp asks for the colony's doctor", e);
                return null;
            }
        }

        /// <summary>The colony's plainest medicine in its home area the doctor can take: herbal before industrial, the nearest of those.</summary>
        internal static Thing MedicineFor(Pawn doctor, Pawn patient)
        {
            var map = doctor?.Map;
            var home = map?.areaManager.Home;
            if (home == null) return null;
            Thing best = null;
            float bestValue = float.MaxValue, bestD = float.MaxValue;
            foreach (var m in map.listerThings.ThingsInGroup(ThingRequestGroup.Medicine))
            {
                if (m == null || !m.Spawned || !m.def.IsMedicine || !home[m.Position] || m.IsForbidden(doctor)) continue;
                float v = m.def.BaseMarketValue;
                float d = m.Position.DistanceToSquared(patient.Position);
                if (v > bestValue || v == bestValue && d >= bestD) continue;
                if (!doctor.CanReserveAndReach(m, PathEndMode.ClosestTouch, Danger.Some, 10, 1)) continue;
                best = m;
                bestValue = v;
                bestD = d;
            }
            return best;
        }

        /// <summary>
        /// A tend of the colony's doctor paid for: the fee by the medicine and the doctor's skill, from the one tended (coin
        /// from their camp first when they have too little), the silver set down beside the doctor, and the colony told.
        /// </summary>
        internal static void Pay(Pawn doctor, Pawn patient, ThingDef medicine)
        {
            var camp = CampTracker.CampOf(patient);
            var map = doctor.Map;
            if (camp == null || map == null || patient.inventory == null) return;
            int skill = doctor.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
            int fee = NpcShopMath.DoctorFee(medicine?.BaseMarketValue ?? 0f, skill);
            if (RimMarketStall.SilverIn(patient) < fee && patient != camp.trader) camp.CoinFor(patient);
            int paid = Math.Min(fee, RimMarketStall.SilverIn(patient));
            if (paid <= 0)
            {
                Notify.Message("CC_CampDoctor_Unpaid".Translate(patient.Named("PAWN"), doctor.Named("DOCTOR")).Resolve(),
                    new LookTargets(patient), MessageTypeDefOf.NeutralEvent, Importance.Notable);
                return;
            }
            patient.inventory.RemoveCount(ThingDefOf.Silver, paid);
            var coin = ThingMaker.MakeThing(ThingDefOf.Silver);
            coin.stackCount = paid;
            GenPlace.TryPlaceThing(coin, doctor.Position, map, ThingPlaceMode.Near);
            if (VisualTouches.On && !QuietWondersFx.Show(map, "QW_Glint", doctor.Position.ToVector3Shifted())) FleckMaker.ThrowDustPuff(doctor.Position, map, 0.4f);
            Notify.Message("CC_CampDoctor_Paid".Translate(patient.Named("PAWN"), (patient.Faction?.Name ?? "?").Named("FACTION"), doctor.Named("DOCTOR"), paid.Named("COUNT")).Resolve(),
                new LookTargets(new Thing[] { patient, coin }), MessageTypeDefOf.NeutralEvent, Importance.Notable);
            // The colony's name for its doctors with their people, and the doctor's own record (Services/LendNames.cs).
            LendNames.Tended(doctor, patient.Faction, paid);
        }
    }

    /// <summary>
    /// The colony's doctors tend a camp's hurt who asked for them (CampDoctor), at their Doctor work after the colony's own
    /// patients: walked over to where they lie in their camp bed, with the colony's plainest medicine.
    /// </summary>
    public class WorkGiver_TendCamper : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false) => CampDoctor.Patients(pawn?.Map).Count == 0;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => CampDoctor.Patients(pawn?.Map).Cast<Thing>();

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient) || patient == pawn || !CampDoctor.Asked(patient) || !CampDoctor.Lying(patient) || patient.InAggroMentalState || patient.HostileTo(pawn)) return false;
            return !patient.IsForbidden(pawn) && pawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some, 1, -1, null, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Pawn patient)) return null;
            var med = CampDoctor.MedicineFor(pawn, patient);
            // In a camp bed, the game's own tending; on the ground by their fire, the same done kneeling beside them (the
            // game tends a person only in a bed).
            var def = patient.InBed() ? JobDefOf.TendPatient : CampDoctor.GroundTend;
            if (def == null) return null;
            var job = med != null ? JobMaker.MakeJob(def, patient, med) : JobMaker.MakeJob(def, patient);
            if (med != null && def != JobDefOf.TendPatient) job.count = 1;
            // The game carries on tending one not the colony's only on an order; this is the camp's ask, so it carries on while they need it.
            job.playerForced = true;
            return job;
        }
    }

    /// <summary>
    /// The colony's doctor tends one of a camp's hurt who asked, lying on the ground by their fire (a camp with no bed for
    /// them): the colony's medicine fetched, then the game's own tending steps beside them (its time by the doctor's tend
    /// speed, its bar and sound), the tend itself the game's (Toils_Tend.FinalizeTend, so the camp pays as for a bed).
    /// </summary>
    public class JobDriver_TendCamperGround : JobDriver
    {
        private Pawn Patient => job.targetA.Thing as Pawn;

        private Thing Medicine => job.targetB.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed)) return false;
            if (Medicine != null && !pawn.Reserve(Medicine, job, 10, 1, null, errorOnFailed)) return false;
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => Patient == null || !CampDoctor.Asked(Patient) || !CampDoctor.Lying(Patient) || Patient.HostileTo(pawn));
            AddFinishAction(cond =>
            {
                // Medicine still in hand when it broke off is put down again.
                if (pawn.carryTracker?.CarriedThing != null && pawn.Spawned) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            });
            if (Medicine != null)
            {
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
                yield return Toils_Tend.PickupMedicine(TargetIndex.B, Patient);
            }
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            int ticks = Mathf.Max(60, (int)(600f / Mathf.Max(0.1f, pawn.GetStatValue(StatDefOf.MedicalTendSpeed))));
            var tend = Toils_General.Wait(ticks, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A).PlaySustainerOrSound(SoundDefOf.Interact_Tend);
            tend.activeSkill = () => SkillDefOf.Medicine;
            tend.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            yield return tend;
            yield return Toils_Tend.FinalizeTend(Patient);
        }
    }

    /// <summary>A tend by the colony's doctor that a camp asked for, paid in silver (CampDoctor.Pay).</summary>
    [HarmonyPatch(typeof(TendUtility), nameof(TendUtility.DoTend))]
    public static class Patch_CampDoctorPaid
    {
        public static void Postfix(Pawn doctor, Pawn patient, Medicine medicine)
        {
            if (doctor == null || patient == null || doctor == patient || doctor.Faction != Faction.OfPlayer || !CampDoctor.Asked(patient)) return;
            try
            {
                CampDoctor.Pay(doctor, patient, medicine?.def);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a camp pays the colony's doctor", e);
            }
        }
    }
}
