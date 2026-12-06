using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ColonyCouncil
{
    /// <summary>
    /// A camp's mind (the player, 5 December 2026: "that they think about stuff like that or analyze the situation"; "I'm
    /// hungry, I don't have food, I need to fish"; "I have cut a bunch of trees nearby, now maybe I'm going to slow down a
    /// bit"). Each hour the camp takes stock (CampMindMath): its food in days for its mouths, one of its own hurt, its goods
    /// lying loose, the grove it has thinned. What it is short of goes to the best placed of them before anything they'd
    /// choose for themselves, and is kept at until it's met: the food work (a hunt, a catch, gathering) by the best at it,
    /// their own hurt tended by their healer. The day's felling slows as the grove thins, and they
    /// say so once. The Doing line says why ("the camp has food for a day"); now and then one says what they're off to do.
    /// </summary>
    public partial class Camp
    {
        // ---------------- Saved ----------------

        /// <summary>They have said the grove by their camp has thinned.</summary>
        public bool groveTold;
        /// <summary>Animals they tamed on the land this stay; tries at the one they want; the one they want (its id), -1 for none.</summary>
        public int tames, tameGoes, tameTarget = -1;
        /// <summary>Places on the land they have gone to look at (CampTrips.cs), the newest last, <see cref="CampMindMath.ExploredMost"/> at most.</summary>
        public List<IntVec3> explored = new List<IntVec3>();

        // ---------------- The hour's stock-taking ----------------

        [Unsaved] private float mindFoodDays = 99f, mindFoodUrgency;
        [Unsaved] private Pawn mindHurt;
        /// <summary>The need each of them is at, with the job it gave them: the need holds only while that job does.</summary>
        [Unsaved] private Dictionary<int, (CampNeed need, Job job)> serving;

        private void ExposeMind()
        {
            Scribe_Values.Look(ref groveTold, "groveTold");
            Scribe_Values.Look(ref tames, "tames");
            Scribe_Values.Look(ref tameGoes, "tameGoes");
            Scribe_Values.Look(ref tameTarget, "tameTarget", -1);
            Scribe_Collections.Look(ref explored, "explored", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) explored ??= new List<IntVec3>();
            // Give and take (NpcGiveTake.cs).
            ExposeGiveTake();
        }

        /// <summary>The days their food lasts them all, at the last stock-taking.</summary>
        public float FoodDays => mindFoodDays;

        /// <summary>How short of food they are (0 to 1), at the last stock-taking.</summary>
        public float FoodShort => mindFoodUrgency;

        /// <summary>The camp's hour of taking stock (Camp.Hourly, once it has settled).</summary>
        internal void MindHour()
        {
            if (map == null || (phase != CampPhase.Living && phase != CampPhase.Building)) return;
            try
            {
                TakeStock();
                if (phase != CampPhase.Living) return;
                FoodWorkToday();
                Grove();
                PlanTrip();
                // Give and take: their mark on the land, firewood, fires, the colony's harvest, asks, a rare theft (NpcGiveTake.cs).
                GiveTakeHour();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp mind", e);
            }
        }

        /// <summary>Their food in days and how short of it they are; one of their own hurt and not yet tended.</summary>
        private void TakeStock()
        {
            var here = Here;
            int adults = here.Count(p => !p.DevelopmentalStage.Juvenile());
            int children = here.Count - adults;
            int carried = here.Sum(MealsOf);
            int lying = MealsAtCamp().Sum(t => t.stackCount);
            float raw = 0f;
            // Their own raw food, not what their trader has out for sale.
            foreach (var t in Goods())
                if (IsRawFood(t) && !IsWare(t) && !IsProp(t)) raw += t.GetStatValue(StatDefOf.Nutrition) * t.stackCount;
            mindFoodDays = CampMindMath.FoodDays(CampMindMath.Meals(carried, lying, provisions, raw), adults, children);
            mindFoodUrgency = CampMindMath.FoodUrgency(mindFoodDays, DaysLeft);
            mindHurt = here.FirstOrDefault(p => !p.Dead && p.health != null && p.health.HasHediffsNeedingTend() && !p.InMentalState);
        }

        /// <summary>
        /// Short of food: the day's hunts, catches and gatherings raised for it, the hunting and gathering within the land's
        /// share and the colony's terms (a camp held to its side hunts once and gathers twice a day, as CampLife.NewDay sets
        /// it); hunting only for a people who hunt, a catch of the common kind only where their own work isn't fishing.
        /// </summary>
        private void FoodWorkToday()
        {
            int more = CampMindMath.FoodWorkMore(mindFoodUrgency, Here.Count(p => !p.DevelopmentalStage.Baby()));
            if (more <= 0 || kind == null) return;
            if ((CampLand.Odyssey || CampLand.FishingMod) && kind.work != "fish") fishToday = Math.Max(fishToday, dayFish + more);
            if (kind.huntsPerDay > 0f || Calls(CampLabour.Hunt))
            {
                int huntCap = ShareToday(CampLabour.Hunt);
                if (termBoundary) huntCap = Math.Min(huntCap, 1);
                huntsToday = Math.Max(huntsToday, Math.Min(huntCap, dayHunts + more));
            }
            int gatherCap = ShareToday(CampLabour.Gather);
            if (termBoundary) gatherCap = Math.Min(gatherCap, 2);
            gathersToday = Math.Max(gathersToday, Math.Min(gatherCap, dayGathers + more));
        }

        /// <summary>
        /// The day's felling slowed as the grove by their camp thins (CampMindMath.ChopsAfter), once each morning after the
        /// day's work is counted (CampLife.NewDay), so the slowing is not taken again and again through the day.
        /// </summary>
        internal void ThinFelling()
        {
            if (map == null || chopsToday <= 0) return;
            try
            {
                chopsToday = Math.Max(dayChops, CampMindMath.ChopsAfter(chopsToday, CampMindMath.Thinned(treesFelled, StandingNow(CampLabour.Chop))));
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("camp grove", e);
            }
        }

        /// <summary>The grove by their camp thinned by their felling: said once, the day it is seen (the felling slowed each morning, ThinFelling).</summary>
        private void Grove()
        {
            if (groveTold || treesFelled <= 0) return;
            float thin = CampMindMath.Thinned(treesFelled, StandingNow(CampLabour.Chop));
            if (!CampMindMath.NoticesThinned(thin, groveTold)) return;
            groveTold = true;
            var say = Here.Where(p => !p.DevelopmentalStage.Juvenile() && p.Awake() && !p.Downed).RandomElementWithFallback();
            SayLine(say, "grove", 1f);
            Note(Text("CC_CampMind_Grove"), MessageTypeDefOf.NeutralEvent, Importance.Flavor, say);
        }

        // ---------------- Who serves a need ----------------

        /// <summary>
        /// What need, if any, this one of them is at now (for the Doing line): only while they are still at the job it gave
        /// them, not once the game has put something else first (a flight, a fight, their lord's call).
        /// </summary>
        public CampNeed ServingOf(Pawn p) =>
            p != null && serving != null && serving.TryGetValue(p.thingIDNumber, out var s) && s.job != null && p.CurJob == s.job ? s.need : CampNeed.None;

        /// <summary>This one is at a need with this job (None, or no job: at none); the job given back.</summary>
        internal Job Serve(Pawn p, CampNeed need, Job job = null)
        {
            if (p == null) return job;
            serving ??= new Dictionary<int, (CampNeed, Job)>();
            if (need == CampNeed.None || job == null) serving.Remove(p.thingIDNumber);
            else serving[p.thingIDNumber] = (need, job);
            return job;
        }

        /// <summary>How many of them go for food now, before their own choice (CampMindMath.FoodHands).</summary>
        internal int FoodHandsNow => CampMindMath.FoodHands(mindFoodUrgency, Hands);

        /// <summary>
        /// This one is among those best placed to go for food: of the grown hands up and about (not their trader at the
        /// stall, not on watch or asleep), the best at a food work, as many as are wanted; those already at it count.
        /// </summary>
        internal bool GoesForFood(Pawn p)
        {
            int wanted = FoodHandsNow;
            if (wanted <= 0 || p == null || p == trader && kind?.task != null) return false;
            int already = Here.Count(o => o != p && ServingOf(o) == CampNeed.Food);
            if (already >= wanted) return false;
            int Best(Pawn o) => Math.Max(SkillFor(o, CampLabour.Hunt), Math.Max(SkillFor(o, CampLabour.Fish), SkillFor(o, CampLabour.Gather)));
            int mine = Best(p);
            if (mine < 0) return false;
            int better = Here.Count(o => o != p && !o.DevelopmentalStage.Juvenile() && !o.Downed && o.Awake() && ServingOf(o) != CampNeed.Food
                                         && !(o == trader && kind?.task != null) && Best(o) > mine);
            return better < wanted - already;
        }

        /// <summary>One of their own hurt, for their healer: the one found at the stock-taking, while they still need tending.</summary>
        internal Pawn HurtOwn => mindHurt != null && !mindHurt.Dead && mindHurt.Spawned && mindHurt.Map == map && mindHurt.health.HasHediffsNeedingTend() ? mindHurt : null;

        /// <summary>Their healer for this one: grown, up and awake, able to doctor, the best of the rest of them at it (not the one hurt).</summary>
        internal Pawn Healer(Pawn patient) =>
            Here.Where(p => p != patient && !p.DevelopmentalStage.Juvenile() && !p.Downed && !p.InMentalState && p.Awake() && !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)
                            && p.skills?.GetSkill(SkillDefOf.Medicine) is SkillRecord r && !r.TotallyDisabled && r.Level >= CampMindMath.HealerMinSkill)
                .OrderByDescending(p => p.skills.GetSkill(SkillDefOf.Medicine).Level).ThenBy(p => p.thingIDNumber).FirstOrDefault();

        /// <summary>Medicine of their own, for a tend: the best they have.</summary>
        internal Thing OwnMedicine() => Goods().Where(t => t.def.IsMedicine && !IsWare(t)).OrderByDescending(t => t.def.GetStatValueAbstract(StatDefOf.MedicalPotency)).FirstOrDefault();

        // ---------------- Why ----------------

        /// <summary>Why one of them is at what they're doing, in a few words ("the camp has food for a day"); null when it's their own choice.</summary>
        public string WhyFor(Pawn p)
        {
            var need = ServingOf(p);
            if (need == CampNeed.None) return null;
            // The give and take's needs have their own words (NpcGiveTakeMath.WhyKey).
            string key = CampMindMath.WhyKey(need, mindFoodDays) ?? NpcGiveTakeMath.WhyKey(need);
            if (key == null || !key.CanTranslate()) return null;
            var patient = need == CampNeed.Tend ? (p.CurJob.targetA.Thing as Pawn) : null;
            float days = Mathf.Max(1f, Mathf.Round(mindFoodDays));
            return key.Translate(days.ToString("0").Named("DAYS"), (patient?.LabelShort ?? "").Named("PATIENT")).Resolve();
        }
    }

    public static partial class CampWork
    {
        /// <summary>
        /// What the camp is short of, for this one of them, before their own choice (CampMind.cs): food work for those best
        /// placed while their food runs short. Null when nothing calls them.
        /// </summary>
        internal static Job FoodNeedJob(Camp camp, Pawn pawn, CampHour part)
        {
            if (part == CampHour.Night || camp.phase != CampPhase.Living || pawn.DevelopmentalStage.Juvenile() || !camp.GoesForFood(pawn)) return null;
            // Their cook stays for supper once it is due: what the others bring in is cooked, not left raw (CampWork.Kitchen).
            if (camp.lastCookDay != GenDate.DaysPassed && GenLocalDate.HourOfDay(camp.map) >= 16 && pawn == Cook(camp)) return null;
            foreach (var w in CampMindMath.FoodOrder(Camp.SkillFor(pawn, CampLabour.Hunt), Camp.SkillFor(pawn, CampLabour.Fish), Camp.SkillFor(pawn, CampLabour.Gather)))
            {
                if (Camp.SkillFor(pawn, w) < 0) continue;
                Job job = null;
                if (w == CampLabour.Hunt)
                {
                    if (camp.dayHunts >= camp.huntsToday || camp.prey.Count > 0 || !CanHunt(pawn)) continue;
                    var animal = Prey(camp, pawn);
                    if (animal == null) continue;
                    camp.prey.Add(animal);
                    job = JobMaker.MakeJob(JobDefOf.Hunt, animal);
                    job.ignoreDesignations = true;
                    job.killIncappedTarget = true;
                }
                else job = camp.LabourJob(pawn, w);
                if (job == null) continue;
                camp.SayLine(pawn, "food", CampMindMath.SaysChance);
                return camp.Serve(pawn, CampNeed.Food, camp.Doing(pawn, CampDoing.Labour, job));
            }
            return null;
        }

        /// <summary>
        /// One of their own hurt: their healer tends them where they are (with their own medicine, if they have any). Null when
        /// nobody is hurt or this isn't their healer.
        /// </summary>
        internal static Job TendOwnJob(Camp camp, Pawn pawn)
        {
            var patient = camp.HurtOwn;
            if (patient == null || patient == pawn || pawn.DevelopmentalStage.Juvenile() || camp.Healer(patient) != pawn) return null;
            if (camp.Here.Any(o => o != pawn && o.CurJobDef == CampDefOf.Council_CampTend && o.CurJob.targetA.Thing == patient)) return null;
            // Where they lie or stand (held still for it, JobDriver_CampTask): the game's own carrying to a bed would make them the colony's guests.
            if (!pawn.CanReach(patient, PathEndMode.Touch, Danger.Some)) return null;
            camp.SayLine(pawn, "tend", CampMindMath.SaysChance);
            return camp.Serve(pawn, CampNeed.Tend, JobMaker.MakeJob(CampDefOf.Council_CampTend, patient));
        }
    }
}
