using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Everyday ailments and the rare serious illnesses, in a game component of its own. Once an hour it looks at each
    /// colonist (their job, where they stand, the room they sleep in) and counts the day's hours of heavy work, hand
    /// work, cold work, sun and so on; once a day's hours are enough, an ailment that fits gets one roll. It also runs
    /// the catching ailments' clock (the game's own disease incidents, fired through the storyteller), the spread of
    /// the contagious serious ones between roommates, the letters, journal lines and thoughts, and the after-effects of
    /// getting better. With the "Everyday ailments" setting off, nothing new starts; illnesses already running finish
    /// their course.
    /// </summary>
    public class AilmentTracker : GameComponent
    {
        // ---------------- Saved ----------------

        /// <summary>
        /// "ThingID|defName": when they last came down with that one; "ThingID|any": with any. "ThingID|fight": the fight
        /// they last had their roll for; "ThingID|horror": when the horror they last had their roll for happened.
        /// </summary>
        private Dictionary<string, int> last = new Dictionary<string, int>();
        /// <summary>ThingID: the day (game day index) they last ate fruit or vegetables.</summary>
        private Dictionary<string, int> freshDay = new Dictionary<string, int>();
        /// <summary>ThingID: the last day they were looked at here (a day's rolls happen once, even across a reload).</summary>
        private Dictionary<string, int> seenDay = new Dictionary<string, int>();
        /// <summary>ThingID: sweets eaten lately (fades by a sixth a day).</summary>
        private Dictionary<string, float> sweets = new Dictionary<string, float>();
        /// <summary>Hediffs (load IDs) already announced, so each illness gets one letter or message.</summary>
        private HashSet<int> announced = new HashSet<int>();
        /// <summary>Wounds (load IDs) already rolled for tetanus.</summary>
        private HashSet<int> woundsRolled = new HashSet<int>();
        /// <summary>Bites and stings (load IDs) already rolled for what an animal or an insect can pass on, and parts and implants rolled for mechanite fever.</summary>
        private HashSet<int> bitesRolled = new HashSet<int>();
        /// <summary>Hediff load ID: the ThingID of the doctor who last tended it.</summary>
        private Dictionary<int, string> doctors = new Dictionary<int, string>();
        /// <summary>"ThingID|defName": they've had it before.</summary>
        private HashSet<string> had = new HashSet<string>();
        /// <summary>"ThingID|illness|ailment": an illness they have, that an ailment may follow once it's gone (AfterIllness).</summary>
        private HashSet<string> carrying = new HashSet<string>();
        /// <summary>Injury load ID: "ThingID|ailment|part index", for an injury that an ailment may follow once it has healed.</summary>
        private Dictionary<int, string> healing = new Dictionary<int, string>();
        public int lastSeriousTick = -9999999;
        /// <summary>
        /// Map uniqueID: that home's part of the shared illness budget (Ailments/IllnessBudget.cs): Rimfolk's serious cases
        /// still owed a skip, when the game's own disease last came and was last held back. One per home, gone with it.
        /// </summary>
        private Dictionary<int, IllnessLedger> budget = new Dictionary<int, IllnessLedger>();

        private List<string> tmpKeys1, tmpKeys2, tmpKeys3, tmpKeys4, tmpDoctors, tmpHealing;
        private List<int> tmpInts1, tmpInts2, tmpInts3, tmpIds, tmpHealingIds, tmpBudgetKeys;
        private List<float> tmpFloats;
        private List<IllnessLedger> tmpBudget;

        // ---------------- Not saved ----------------

        private class PawnDay
        {
            public int day = -1;
            public readonly float[] hours = new float[64];
            public readonly HashSet<string> rolled = new HashSet<string>();
        }

        private readonly Dictionary<Pawn, PawnDay> days = new Dictionary<Pawn, PawnDay>();
        private readonly HashSet<HediffDef> seriousNow = new HashSet<HediffDef>();
        private readonly Dictionary<HediffDef, int> casesNow = new Dictionary<HediffDef, int>();
        private int lastDay = -1;

        private struct Ended
        {
            public Pawn pawn;
            public HediffDef def;
            public float severity;
            public int loadID;
        }

        private static readonly List<Ended> ended = new List<Ended>();

        private static AilmentTracker cached;
        private static Game cachedGame;

        public static AilmentTracker Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cached == null)
                {
                    cached = game.GetComponent<AilmentTracker>();
                    cachedGame = game;
                }
                return cached;
            }
        }

        public AilmentTracker(Game game)
        {
        }

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        public static bool On => S != null && S.ailments;

        public static bool SeriousOn => On && S.seriousIllnesses;

        private static float Freq => AilmentMath.Frequency(S?.ailmentFrequency ?? 1f);

        /// <summary>Mean days between catching everyday ailments on a map, and between catching serious illnesses, at 100%.</summary>
        public const float EverydayCatchingDays = 60f;
        public const float SeriousCatchingDays = 300f;

        /// <summary>No new serious illness starts within this many days of the last one.</summary>
        public const float SeriousGapDays = 30f;

        /// <summary>At most this many everyday ailments that come from circumstance at once per colonist.</summary>
        public const int MaxEverydayAtOnce = 2;

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            cached = this;
            cachedGame = Current.Game;
            days.Clear();
            ended.Clear();
            AilmentChecks.Reset();
            defs = null;
            incidents = null;
            afters = null;
            mechanites = null;
        }

        // ---------------- The defs ----------------

        private static List<HediffDef> defs;
        private static List<IncidentDef> incidents;

        /// <summary>Every Rimfolk ailment and illness.</summary>
        public static List<HediffDef> Defs
        {
            get
            {
                if (defs == null)
                    defs = DefDatabase<HediffDef>.AllDefsListForReading.Where(d => d.CompProps<HediffCompProperties_Ailment>() != null).ToList();
                return defs;
            }
        }

        private static readonly Dictionary<HediffDef, HediffCompProperties_Ailment> infos = new Dictionary<HediffDef, HediffCompProperties_Ailment>();

        /// <summary>The ailment part of a hediff (null for any other hediff), looked up once per def.</summary>
        public static HediffCompProperties_Ailment InfoOf(HediffDef d)
        {
            if (d == null) return null;
            if (!infos.TryGetValue(d, out var info))
            {
                info = d.CompProps<HediffCompProperties_Ailment>();
                infos[d] = info;
            }
            return info;
        }

        /// <summary>The catching ailments: Rimfolk disease incidents.</summary>
        public static List<IncidentDef> Incidents
        {
            get
            {
                if (incidents == null)
                    incidents = DefDatabase<IncidentDef>.AllDefsListForReading.Where(d => d.Worker is IncidentWorker_Ailment && d.diseaseIncident != null).ToList();
                return incidents;
            }
        }

        // ---------------- Ticking ----------------

        public override void GameComponentTick()
        {
            if (ended.Count > 0) ProcessEnded();
            int now = Find.TickManager.TicksGame;
            // A tenth of the colony every 250 ticks (Sched): each colonist's hour comes round once an hour, and no one tick
            // carries the whole colony. The colony's own part (the catching clock, the day's pruning) rides on the slice
            // that lands on the old tick of the hour.
            int slice = Sched.SliceTurn(now, Sched.HourTicks, Sched.Slices, Sched.RareAilments);
            if (slice < 0) return;
            if (!On) return;
            using var clock = PassClock.Time(Sched.Hourly(now, Sched.Ailments) ? Pass.Ailments : Pass.RareAilments);
            try
            {
                Slice(slice, now);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ailments", e);
            }
        }

        private static readonly int PawnErrorKey = "ColonyCouncilailments of a colonist".GetHashCode();
        private readonly List<Pawn> sliceTmp = new List<Pawn>();

        private void Slice(int slice, int now)
        {
            int day = now / GenDate.TicksPerDay;
            bool colony = Sched.Hourly(now, Sched.Ailments);
            // The colony's serious illnesses are counted afresh before every slice, as they were before every hour's rolls,
            // so each colonist's rolls see them as they are; the same walk picks out this slice's colonists.
            CountSerious(slice);
            if (colony && now >= GenDate.TicksPerDay) Clock();
            // The first two days of a colony are for settling in.
            bool circumstance = now >= GenDate.TicksPerDay * 2;
            for (int i = 0; i < sliceTmp.Count; i++)
            {
                var p = sliceTmp[i];
                if (!Eligible(p)) continue;
                try
                {
                    Hour(p, now, day, circumstance);
                }
                catch (Exception e)
                {
                    Log.ErrorOnce("[Rimfolk] ailments of " + p.LabelShort + ": " + e, PawnErrorKey);
                }
            }
            sliceTmp.Clear();
            if (colony && day != lastDay)
            {
                lastDay = day;
                try
                {
                    Prune();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("ailments clean-up", e);
                }
            }
        }

        /// <summary>
        /// Who ailments happen to: the colony's own people (slaves too, they work), not guests, prisoners, quest lodgers,
        /// babies or anyone without an inner life; on a map or with a caravan, not in cryptosleep or away in the world.
        /// </summary>
        public static bool Eligible(Pawn p) =>
            p != null && !p.Dead && !p.Destroyed && p.RaceProps != null && p.RaceProps.Humanlike && p.RaceProps.IsFlesh && p.Faction == Faction.OfPlayer && !p.IsPrisoner
            && !p.IsQuestLodger() && People.HasInnerLife(p) && !p.DevelopmentalStage.Baby() && p.health?.hediffSet != null
            && (p.Spawned || p.GetCaravan() != null);

        private PawnDay DayOf(Pawn p, int day, out bool newDay)
        {
            if (!days.TryGetValue(p, out var d))
            {
                d = new PawnDay();
                days[p] = d;
            }
            newDay = d.day != day;
            if (newDay)
            {
                d.day = day;
                for (int i = 0; i < d.hours.Length; i++) d.hours[i] = 0f;
                d.rolled.Clear();
            }
            return d;
        }

        private void Hour(Pawn p, int now, int day, bool circumstance)
        {
            var d = DayOf(p, day, out bool newDay);
            bool awake = RestUtility.Awake(p);
            if (newDay) Daily(p, day, circumstance);
            long mask = AilmentChecks.Sample(p, awake);
            for (int t = 0; t < 64; t++)
                if ((mask & (1L << t)) != 0) d.hours[t] += 1f;
            Announce(p);
            if (!circumstance) return;
            // Counted causes: once the day holds enough hours of it, one roll a day; one cause brings one ailment a day at
            // most (a day's wading gives athlete's foot or leeches, not both).
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                if (info?.causes == null || (info.serious && !SeriousOn)) continue;
                foreach (var c in info.causes)
                {
                    if (c == null || !AilmentChecks.Counted(c.trigger) || d.hours[(int)c.trigger] < c.hours) continue;
                    string gave = GaveKey(c.trigger);
                    if (d.rolled.Contains(gave)) continue;
                    string key = def.defName + "|" + (int)c.trigger;
                    if (!d.rolled.Add(key)) continue;
                    if (!Rand.Chance(c.chance * Freq * PersonFactor(p, info) * Boost(p, c) * Lean(info))) continue;
                    if (!CanGet(p, def, info, false)) continue;
                    if (Give(p, def, info, false)) d.rolled.Add(gave);
                }
            }
            // Lice go round with the everyday ailments; the serious ones only while they're on.
            if (!awake) Spread(p);
            Bites(p, d);
            Afters(p, d, awake, now);
            WetHeat(p, d);
            if (awake) Mechanites(p);
            if (!SeriousOn) return;
            if (!d.rolled.Contains("Wound")) Wounds(p, d);
            if (!d.rolled.Contains("AfterCold")) AfterCold(p, d);
        }

        /// <summary>The day's note that a counted cause has brought an ailment already (one a day from each cause).</summary>
        private static string GaveKey(AilmentTrigger t) => "gave|" + (int)t;

        /// <summary>
        /// The ailments given through the harm service's cap take their turn within its shared budget (Harm.PassOf: the
        /// land's and the work's ailments are one kind there); the serious ones among them also lean with the storyteller's
        /// disease setting, as the catching clock does (AilmentCauseMath.DiseaseLean). Every other one is as it was.
        /// </summary>
        private static float Lean(HediffCompProperties_Ailment info)
        {
            if (!info.capped) return 1f;
            float pass = Harm.PassOf(HarmKinds.LandAilments);
            if (!info.serious) return pass;
            float interval = Find.Storyteller?.difficulty?.diseaseIntervalFactor ?? 1f;
            return pass * (DebugSettings.enableRandomDiseases ? AilmentCauseMath.DiseaseLean(interval, Difficulty.DiseaseIntervalFactorCutoff) : 0f);
        }

        /// <summary>A cause that's likelier for someone who already has something (typhus for someone with lice).</summary>
        private static float Boost(Pawn p, AilmentCause c) =>
            c.boostHediff != null && c.boost != 1f && p.health.hediffSet.HasHediff(c.boostHediff) ? c.boost : 1f;

        /// <summary>
        /// Once a day per colonist: the diet, sweets, and the illnesses that come from them. Done once per game day even
        /// across a reload. Days away (an outpost, cryptosleep), while the meal hook is off, or for someone who barely eats
        /// count as days eaten well.
        /// </summary>
        private void Daily(Pawn p, int day, bool circumstance)
        {
            string id = p.ThingID;
            bool firstToday = !seenDay.TryGetValue(id, out int seen) || seen != day;
            if (!firstToday) return;
            bool away = seen > 0 && day - seen > 1;
            seenDay[id] = day;
            // Those who barely eat (foodless, fed by light or minerals: Health/BodyFit.cs) never go short of fresh food.
            if (!DietKnown || away || !freshDay.ContainsKey(id) || BodyFit.BarelyEats(p)) freshDay[id] = day;
            if (sweets.TryGetValue(id, out float sw)) sweets[id] = sw * 0.84f;
            if (!circumstance) return;
            int without = day - freshDay[id];
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                if (info?.causes == null || (info.serious && !SeriousOn)) continue;
                var diet = info.Cause(AilmentTrigger.Diet);
                if (diet != null && DietKnown && without >= diet.hours && Rand.Chance(diet.chance * Freq * SeriousFactor(p, info)) && CanGet(p, def, info, false))
                    Give(p, def, info, false);
                var sweet = info.Cause(AilmentTrigger.Sweets);
                if (sweet != null)
                {
                    float recent = sweets.TryGetValue(id, out float s) ? s : 0f;
                    float age = Flavor.HumanAge(p);
                    float chance = sweet.chance * (1f + Mathf.Min(recent, 10f)) * (age >= 60f ? 3f : age >= 40f ? 2f : 1f);
                    if (Rand.Chance(chance * Freq * PersonFactor(p, info)) && CanGet(p, def, info, false)) Give(p, def, info, false);
                }
            }
        }

        private static float PersonFactor(Pawn p, HediffCompProperties_Ailment info)
        {
            float f = 1f;
            if (p.DevelopmentalStage.Juvenile()) f *= info.childFactor;
            else if (info.oldFactor != 1f && Flavor.HumanAge(p) >= 60f) f *= info.oldFactor;
            if (info.risks != null)
                for (int i = 0; i < info.risks.Count; i++)
                    if (info.risks[i] != null && info.risks[i].Applies(p)) f *= info.risks[i].factor;
            // Someone who knows the work is spared most of it (a beekeeper who knows animals is stung less).
            if (!info.skill.NullOrEmpty() && p.skills != null)
            {
                var sd = DefDatabase<SkillDef>.GetNamedSilentFail(info.skill);
                var rec = sd != null ? p.skills.GetSkill(sd) : null;
                if (rec != null && !rec.TotallyDisabled) f *= AilmentMath.SkillFactor(rec.Level);
            }
            return f * SeriousFactor(p, info);
        }

        /// <summary>
        /// A new serious illness within the shared illness budget (Ailments/IllnessBudget.cs): more readily while it's on, and
        /// far less to someone already fighting a serious illness. Everything else as it was.
        /// </summary>
        private static float SeriousFactor(Pawn p, HediffCompProperties_Ailment info) => info.serious ? IllnessBudget.SeriousFactor(p) : 1f;

        // ---------------- Coming down with something ----------------

        /// <summary>
        /// Whether they can come down with it now: not already, not on cooldown, not resistant, not too many small ailments
        /// at once, and for a serious illness, the colony has room for one (none running, none for a while).
        /// </summary>
        private bool CanGet(Pawn p, HediffDef def, HediffCompProperties_Ailment info, bool spreading)
        {
            if (!On || (info.serious && !SeriousOn)) return false;
            if (p.health.hediffSet.HasHediff(def)) return false;
            // The ailments of the land, the work and the age are Rimfolk-made hurts: one in three days, none in a sickbed,
            // none for babies, children only the mildest (Harm/Harm.cs).
            if (info.capped && !Harm.May(p, info.hurt)) return false;
            if (p.DevelopmentalStage.Juvenile() && info.childFactor <= 0f) return false;
            if (info.childrenOnly && !p.DevelopmentalStage.Juvenile()) return false;
            if (info.minAge > 0f && Flavor.HumanAge(p) < info.minAge) return false;
            if (!info.biomes.NullOrEmpty() && (p.MapHeld?.Biome == null || !info.biomes.Contains(p.MapHeld.Biome.defName))) return false;
            if (info.once && HadBefore(p, def)) return false;
            int now = Find.TickManager.TicksGame;
            if (last.TryGetValue(p.ThingID + "|" + def.defName, out int t) && t <= now && now - t < info.cooldownDays * GenDate.TicksPerDay) return false;
            // One at a time, spaced out: an everyday ailment with a message waits some days after their last one
            // (AilmentMath.EverydayGapDays); what passes between roommates doesn't wait.
            if (!spreading && AilmentMath.Spaced(info.serious, info.quiet, info.lingering) && !Rested(p, now)) return false;
            try
            {
                if (p.health.immunity.DiseaseContractChanceFactor(def) <= 0f) return false;
            }
            catch
            {
                // A modded immunity system that can't answer: carry on.
            }
            if (info.serious)
            {
                if (spreading) return CasesOf(def) < info.maxCases;
                // The colony's own room, then the shared illness budget's on their home (a case it puts off is counted there).
                return SeriousRoom(def) && IllnessBudget.Allows(IllnessBudget.HomeOf(p), def, p);
            }
            return EverydayCount(p) < MaxEverydayAtOnce;
        }

        /// <summary>
        /// They carry one of Rimfolk's ailments that comes from this (insect bites from the insects, a stiff neck from a hard
        /// bed): a nuisance of the same cause adds nothing to it (Strangers/Nuisances.cs).
        /// </summary>
        public static bool CarriesFrom(Pawn p, AilmentTrigger t)
        {
            var hs = p?.health?.hediffSet?.hediffs;
            if (hs == null) return false;
            for (int i = 0; i < hs.Count; i++)
                if (InfoOf(hs[i]?.def)?.HasCause(t) ?? false)
                    return true;
            return false;
        }

        /// <summary>The key in <see cref="last"/> of their last everyday ailment with a message, for the gap.</summary>
        private static string SpacedKey(Pawn p) => p.ThingID + "|spaced";

        /// <summary>The gap since their last everyday ailment with a message has passed (AilmentMath.EverydayGapDays).</summary>
        public bool Rested(Pawn p, int now) =>
            p == null || !last.TryGetValue(SpacedKey(p), out int t) || AilmentMath.Rested(t, now, GenDate.TicksPerDay);

        private static int EverydayCount(Pawn p)
        {
            int n = 0;
            foreach (var h in p.health.hediffSet.hediffs)
            {
                var info = InfoOf(h.def);
                if (info != null && !info.serious && !info.causes.NullOrEmpty()) n++;
            }
            return n;
        }

        /// <summary>Room in the colony for a new serious illness: none running now, and the last one a while ago.</summary>
        public bool SeriousRoom(HediffDef def)
        {
            if (!SeriousOn) return false;
            if (seriousNow.Count > 0) return false;
            int now = Find.TickManager.TicksGame;
            return now - lastSeriousTick >= SeriousGapDays * GenDate.TicksPerDay || lastSeriousTick > now;
        }

        private int CasesOf(HediffDef def) => casesNow.TryGetValue(def, out int n) ? n : 0;

        /// <summary>
        /// Which serious illnesses the colony has right now (hidden ones too), and how many cases of each; and, given a
        /// slice, which colonists are in it (into sliceTmp). Only reads, so the game's shared list needs no copy.
        /// </summary>
        private void CountSerious(int slice = -1)
        {
            seriousNow.Clear();
            casesNow.Clear();
            sliceTmp.Clear();
            var everyone = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists;
            for (int k = 0; k < everyone.Count; k++)
            {
                var p = everyone[k];
                if (p != null && slice >= 0 && Sched.SliceOf(p.thingIDNumber, Sched.Slices) == slice) sliceTmp.Add(p);
                var hs = p?.health?.hediffSet?.hediffs;
                if (hs == null) continue;
                for (int i = 0; i < hs.Count; i++)
                {
                    var info = InfoOf(hs[i].def);
                    if (info == null || !info.serious) continue;
                    seriousNow.Add(hs[i].def);
                    casesNow[hs[i].def] = CasesOf(hs[i].def) + 1;
                }
            }
        }

        /// <summary>Gives it (through the harm service for the land's and the work's); false when it didn't take.</summary>
        private bool Give(Pawn p, HediffDef def, HediffCompProperties_Ailment info, bool spreading)
        {
            Hediff h;
            if (info.capped)
            {
                // Through the harm service, which checks the cap again and counts it.
                bool race = def.CompProps<HediffCompProperties_Immunizable>() != null;
                h = Harm.Ail(p, def, race ? def.initialSeverity : info.startSeverity.RandomInRange, HarmKinds.LandAilments, info.hurt);
                if (h == null) return false;
            }
            else
            {
                h = HediffMaker.MakeHediff(def, p);
                if (h.TryGetComp<HediffComp_Immunizable>() == null) h.Severity = info.startSeverity.RandomInRange;
                p.health.AddHediff(h);
                if (!p.health.hediffSet.hediffs.Contains(h)) return false;
            }
            int now = Find.TickManager.TicksGame;
            bool again = HadBefore(p, def);
            Remember(p, def, now);
            if (info.serious)
            {
                if (!spreading)
                {
                    lastSeriousTick = now;
                    // A new case, not one passed on: its home owes the game's next disease a skip (Ailments/IllnessBudget.cs).
                    IllnessBudget.Owe(IllnessBudget.HomeOf(p), def, p);
                }
                seriousNow.Add(def);
                casesNow[def] = CasesOf(def) + 1;
            }
            if (h.Visible) Shown(p, h, info, again, spreading);
            return true;
        }

        private void Remember(Pawn p, HediffDef def, int now)
        {
            last[p.ThingID + "|" + def.defName] = now;
            last[p.ThingID + "|any"] = now;
            had.Add(p.ThingID + "|" + def.defName);
            // The gap before the next everyday ailment with a message starts with this one, however it came (a cold going
            // round, a hurt of the harm service's: Notify_Caught).
            var info = InfoOf(def);
            if (info != null && AilmentMath.Spaced(info.serious, info.quiet, info.lingering)) last[SpacedKey(p)] = now;
        }

        public bool HadBefore(Pawn p, HediffDef def) => p != null && def != null && had.Contains(p.ThingID + "|" + def.defName);

        /// <summary>A Rimfolk disease incident gave them this (its letter is the incident's own).</summary>
        public void Notify_Caught(Pawn p, Hediff h)
        {
            var info = InfoOf(h.def);
            if (info == null) return;
            int now = Find.TickManager.TicksGame;
            bool again = HadBefore(p, h.def);
            Remember(p, h.def, now);
            announced.Add(h.loadID);
            if (info.serious)
            {
                lastSeriousTick = now;
                seriousNow.Add(h.def);
                casesNow[h.def] = CasesOf(h.def) + 1;
            }
            if (p.Faction == Faction.OfPlayer && Rand.Chance(info.serious ? 0.7f : 0.4f))
                Journal(p, info.serious ? "Council_Journal_Ail_Serious" : "Council_Journal_Ail_Start", h.def, info, null, again);
        }

        /// <summary>
        /// The first time an illness shows: a message for an everyday one, a letter with a doctor's note for a serious
        /// one, and now and then a line in their journal. <paramref name="again"/>: they've had it before (lines tagged [again]);
        /// <paramref name="spread"/>: caught from someone in the same room (lines tagged [spread], and [!spread] for the
        /// lines that name the ailment's own cause).
        /// </summary>
        private void Shown(Pawn p, Hediff h, HediffCompProperties_Ailment info, bool again = false, bool spread = false)
        {
            if (!announced.Add(h.loadID)) return;
            if (info.serious)
            {
                SeriousLetter(p, h, info);
                if (Rand.Chance(0.7f)) Journal(p, "Council_Journal_Ail_Serious", h.def, info, null, again);
                return;
            }
            if (!info.gotText.NullOrEmpty() || !info.gotTexts.NullOrEmpty())
            {
                string text;
                try
                {
                    string raw = AilmentTexts.Pick(info.gotText, info.gotTexts, p, again ? "again" : null, spread ? "spread" : null);
                    text = raw.NullOrEmpty() ? null : raw.Formatted(p.Named("PAWN"), NameOf(h.def).Named("ILLNESS")).Resolve();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("ailment message " + h.def.defName, e);
                    text = null;
                }
                // A Rimfolk-made hurt is never held back (Harm/Harm.cs), and comes with the doctor's note as a torn back
                // does; the rest as small news.
                if (info.capped && !text.NullOrEmpty())
                {
                    string note = DoctorsNote(h.def);
                    if (!note.NullOrEmpty()) text += " " + note;
                }
                if (!text.NullOrEmpty())
                    News.Post(text, new LookTargets(p), NewsKind.Health, MessageTypeDefOf.NegativeHealthEvent,
                        info.capped ? Importance.Important : info.quiet ? Importance.Flavor : Importance.Notable);
                if (info.capped) SayOnset(p, info);
            }
            if (Rand.Chance(0.4f)) Journal(p, "Council_Journal_Ail_Start", h.def, info, null, again);
        }

        /// <summary>Illnesses that were hidden (incubating) and show now get their letter or message.</summary>
        private void Announce(Pawn p)
        {
            var hs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                var h = hs[i];
                var info = InfoOf(h.def);
                if (info == null || announced.Contains(h.loadID) || !h.Visible) continue;
                // Everyday ones given by hand (dev mode) or by another mod: no message, just remembered.
                if (!info.serious)
                {
                    announced.Add(h.loadID);
                    continue;
                }
                Shown(p, h, info);
            }
        }

        private static void SeriousLetter(Pawn p, Hediff h, HediffCompProperties_Ailment info)
        {
            string text;
            try
            {
                text = info.letterText.NullOrEmpty() ? h.def.description : info.letterText.Formatted(p.Named("PAWN"), NameOf(h.def).Named("ILLNESS")).Resolve();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ailment letter " + h.def.defName, e);
                text = h.def.description;
            }
            string note = DoctorsNote(h.def);
            if (!note.NullOrEmpty()) text += "\n\n" + note;
            // Someone frail fights it slower, and steady care is what saves them (Ailments/LifeRisks.cs).
            string frail = LifeRisks.FrailNote(p);
            if (!frail.NullOrEmpty()) text += "\n\n" + frail;
            // It counts against the game's own diseases (Ailments/IllnessBudget.cs).
            string shared = IllnessBudget.LetterLine(IllnessBudget.HomeOf(p), h.def, p);
            if (!shared.NullOrEmpty()) text += "\n\n" + shared;
            string label = NameOf(h.def).CapitalizeFirst() + ": " + p.LabelShortCap;
            Tell.Letter(NewsKind.Health, Importance.Important, null, label, text, LetterDefOf.NegativeEvent, new LookTargets(p));
            if (info.capped) SayOnset(p, info);
        }

        /// <summary>
        /// A Rimfolk-made hurt is said on the map as it shows: one line of theirs about it over their head, when they're up
        /// and about.
        /// </summary>
        private static void SayOnset(Pawn p, HediffCompProperties_Ailment info)
        {
            try
            {
                if (!p.Spawned || p.Map == null || p.Downed || !RestUtility.Awake(p) || info.key.NullOrEmpty()) return;
                string line = Flavor.FromPool("Council_Pool_SayAilment", p, null, null, "ail:" + info.key, info.serious ? "serious" : "everyday");
                if (line.NullOrEmpty()) return;
                CouncilGameComponent.Speak(p, line.Formatted(p.Named("PAWN")).Resolve(), OnsetColor);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("ailment: a line as it shows", e);
            }
        }

        private static readonly Color OnsetColor = new Color(1f, 0.75f, 0.65f);

        private static readonly Dictionary<HediffDef, (WorldAge age, string name)> names = new Dictionary<HediffDef, (WorldAge, string)>();

        /// <summary>
        /// An ailment's name in the colony's age (pond itch for a tribe, swimmer's itch for an industrial town), or its
        /// label: for its message, letter, journal lines and the health tab (Hediff_Ailment).
        /// </summary>
        public static string NameOf(HediffDef def)
        {
            if (def == null) return "";
            var info = InfoOf(def);
            if (info == null || info.names.NullOrEmpty()) return def.label ?? "";
            var age = Ages.Ours;
            if (names.TryGetValue(def, out var known) && known.age == age) return known.name;
            string name = AilmentCauseMath.NameFor(info.names, Ages.Tag(age));
            if (name.NullOrEmpty()) name = def.label ?? "";
            names[def] = (age, name);
            return name;
        }

        /// <summary>A doctor's note on an illness, fitting the colony's era, with its heading.</summary>
        public static string DoctorsNote(HediffDef def)
        {
            var info = InfoOf(def);
            if (info == null || info.notes.NullOrEmpty()) return null;
            string note = Flavor.PickText(info.notes);
            if (note.NullOrEmpty()) return null;
            return (Avail.IsPreIndustrial ? "CC_Ail_NoteHeader_LowTech" : "CC_Ail_NoteHeader").Translate() + " " + note;
        }

        /// <summary>A line in their journal, tagged [ail:Key], [serious] or [everyday], and [again] when they've had it before.</summary>
        private static void Journal(Pawn p, string pool, HediffDef def, HediffCompProperties_Ailment info, Pawn other = null, bool again = false)
        {
            var journals = CouncilGameComponent.Instance?.journals;
            if (journals == null || p == null || p.Faction != Faction.OfPlayer) return;
            var tags = info?.key.NullOrEmpty() == false ? new[] { "ail:" + info.key, info.serious ? "serious" : "everyday", again ? "again" : null } : null;
            string illness = NameOf(def);
            if (other != null) journals.WriteTagged(p, pool, tags, null, illness.Named("ILLNESS"), other.Named("OTHER"));
            else journals.WriteTagged(p, pool, tags, null, illness.Named("ILLNESS"));
        }

        // ---------------- The special causes ----------------

        private static readonly HashSet<string> DirtyWounds = new HashSet<string> { "Bite", "Scratch", "Stab", "Cut", "Shredded", "Gunshot" };

        /// <summary>
        /// Deep wounds left untended for hours may bring tetanus: one roll per colonist per day however many wounds there
        /// are, each wound counted once, and less likely in eras that vaccinate.
        /// </summary>
        private void Wounds(Pawn p, PawnDay d)
        {
            List<Hediff_Injury> fresh = null;
            foreach (var h in p.health.hediffSet.hediffs)
            {
                if (!(h is Hediff_Injury inj) || inj.Severity < 3f || !DirtyWounds.Contains(inj.def.defName) || inj.IsPermanent()) continue;
                if (woundsRolled.Contains(inj.loadID)) continue;
                (fresh ??= new List<Hediff_Injury>()).Add(inj);
            }
            if (fresh == null) return;
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                var cause = info?.Cause(AilmentTrigger.Wound);
                if (cause == null) continue;
                bool open = false;
                foreach (var inj in fresh)
                {
                    // A wound cleaned and dressed in time is safe; only those left open this long count.
                    if (inj.IsTended())
                    {
                        woundsRolled.Add(inj.loadID);
                        continue;
                    }
                    if (inj.ageTicks < cause.hours * GenDate.TicksPerHour) continue;
                    woundsRolled.Add(inj.loadID);
                    open = true;
                }
                if (!open) continue;
                d.rolled.Add("Wound");
                if (Rand.Chance(cause.chance * EraFactor * Freq * PersonFactor(p, info)) && CanGet(p, def, info, false))
                {
                    Give(p, def, info, false);
                    return;
                }
            }
        }

        private static readonly HashSet<string> BiteWounds = new HashSet<string> { "Bite" };
        private static readonly HashSet<string> StingWounds = new HashSet<string> { "Bite", "Stab", "Scratch", "Cut" };

        /// <summary>
        /// Fresh bites from a warm-blooded animal, or bites and stings from an insectoid: one roll a day for each kind,
        /// however many wounds there are, for what such bites can pass on (rabies, hive fever). Each wound counts once,
        /// a few hours after it was made or as soon as it's dressed; animal bites that were all cleaned and dressed in
        /// that time are half as likely to pass anything on.
        /// </summary>
        private void Bites(Pawn p, PawnDay d)
        {
            bool bitten = false, stung = false, allCleaned = true;
            var hs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                if (!(hs[i] is Hediff_Injury inj) || inj.Severity < 2f || inj.IsPermanent() || bitesRolled.Contains(inj.loadID)) continue;
                var race = inj.sourceDef?.race;
                // An entity's wounds are a horror of their own (Afters), never a bite that passes anything on.
                if (race == null || !race.IsFlesh || race.Humanlike || Entity(race)) continue;
                bool insect = race.FleshType == FleshTypeDefOf.Insectoid && StingWounds.Contains(inj.def.defName);
                bool animal = !insect && race.Animal && race.FleshType == FleshTypeDefOf.Normal && BiteWounds.Contains(inj.def.defName);
                if (!insect && !animal) continue;
                // Given a few hours to be cleaned first; then counted once, whatever happens.
                if (inj.ageTicks < GenDate.TicksPerHour * 4 && !inj.IsTended()) continue;
                bitesRolled.Add(inj.loadID);
                if (insect) stung = true;
                else
                {
                    bitten = true;
                    if (!inj.IsTended()) allCleaned = false;
                }
            }
            if (bitten && d.rolled.Add("AnimalBite")) BiteRoll(p, AilmentTrigger.AnimalBite, allCleaned ? 0.5f : 1f);
            if (stung && d.rolled.Add("InsectBite")) BiteRoll(p, AilmentTrigger.InsectBite, 1f);
        }

        private void BiteRoll(Pawn p, AilmentTrigger trigger, float factor)
        {
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                var cause = info?.Cause(trigger);
                if (cause == null || (info.serious && !SeriousOn)) continue;
                if (Rand.Chance(cause.chance * factor * Freq * PersonFactor(p, info)) && CanGet(p, def, info, false))
                {
                    Give(p, def, info, false);
                    return;
                }
            }
        }

        /// <summary>
        /// Jungle rot: a cut, scratch, stab or bite left untended for six hours in the wet heat (a swamp, jungle or
        /// rainforest at 25 °C or more outside). Each wound is looked at in the one hour it turns six hours old
        /// (AilmentCauseMath.RotWindow), so nothing needs remembering; one roll a day however many there are.
        /// </summary>
        private void WetHeat(Pawn p, PawnDay d)
        {
            if (d.rolled.Contains("WetHeat")) return;
            var map = p.MapHeld;
            if (map == null || !AilmentCauseMath.RotLand(AilmentChecks.WetBiome(map), map.mapTemperature.OutdoorTemp)) return;
            bool open = false;
            var hs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count && !open; i++)
                if (hs[i] is Hediff_Injury inj && inj.Severity >= 2f && DirtyWounds.Contains(inj.def.defName) && !inj.IsPermanent()
                    && AilmentCauseMath.RotWindow(inj.ageTicks, inj.IsTended(), GenDate.TicksPerHour))
                    open = true;
            if (!open) return;
            d.rolled.Add("WetHeat");
            RollFor(p, AilmentTrigger.WetHeatWound, 1f);
        }

        /// <summary>
        /// Mechanite fever: a part or implant of the spacer age or later put in within the last three days while they were
        /// one of the colony, or a mechanite drug (the cause's after list: luciferium). The roll waits until they're out
        /// of the sickbed (the cap), then comes once for that part (each part's load ID, with the bites).
        /// </summary>
        private void Mechanites(Pawn p)
        {
            var list = MechaniteCauses();
            if (list.Count == 0) return;
            var hs = p.health.hediffSet.hediffs;
            int colonist;
            try
            {
                colonist = p.records?.GetAsInt(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0;
            }
            catch
            {
                colonist = 0;
            }
            for (int i = 0; i < hs.Count; i++)
            {
                var h = hs[i];
                if (h?.def == null || bitesRolled.Contains(h.loadID)) continue;
                if (!AilmentCauseMath.FreshMechanites(h.ageTicks, colonist, GenDate.TicksPerDay)) continue;
                foreach (var (def, info, cause) in list)
                {
                    bool fits = h is Hediff_Implant
                        ? AilmentCauseMath.MechanitePart(AilmentChecks.TechOf(h.def), h.def.addedPartProps?.betterThanNatural ?? false)
                        : cause.after != null && cause.after.Contains(h.def.defName);
                    if (!fits || (info.serious && !SeriousOn)) continue;
                    // Still laid up after the operation: the roll waits for them to be up.
                    if (!Harm.May(p, info.hurt)) return;
                    bitesRolled.Add(h.loadID);
                    if (Rand.Chance(cause.chance * Freq * PersonFactor(p, info) * Lean(info)) && CanGet(p, def, info, false)) Give(p, def, info, false);
                    return;
                }
            }
        }

        private static List<(HediffDef def, HediffCompProperties_Ailment info, AilmentCause cause)> mechanites;

        private static List<(HediffDef def, HediffCompProperties_Ailment info, AilmentCause cause)> MechaniteCauses()
        {
            if (mechanites != null) return mechanites;
            mechanites = new List<(HediffDef, HediffCompProperties_Ailment, AilmentCause)>();
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                var c = info?.Cause(AilmentTrigger.Mechanites);
                if (c != null) mechanites.Add((def, info, c));
            }
            return mechanites;
        }

        /// <summary>One roll for each ailment with this cause, in turn, until one comes (a bite's, a wound's).</summary>
        private void RollFor(Pawn p, AilmentTrigger trigger, float factor)
        {
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                var cause = info?.Cause(trigger);
                if (cause == null || (info.serious && !SeriousOn)) continue;
                if (Rand.Chance(cause.chance * factor * Freq * PersonFactor(p, info) * Lean(info)) && CanGet(p, def, info, false))
                {
                    Give(p, def, info, false);
                    return;
                }
            }
        }

        // ---------------- What comes after ----------------

        /// <summary>One cause that rolls after something (an illness gone, an injury healed, a fight, a horror), ready to roll.</summary>
        private class AfterCause
        {
            public HediffDef def;
            public HediffCompProperties_Ailment info;
            public AilmentCause cause;
            /// <summary>The illnesses or injuries it follows, those that are in the game.</summary>
            public readonly List<HediffDef> watched = new List<HediffDef>();
            public BodyPartGroupDef group;
        }

        private static List<AfterCause> afters;

        /// <summary>Every cause that rolls after something, looked up once (a DLC's or a mod's illness that isn't there is left out).</summary>
        private static List<AfterCause> AfterCauses()
        {
            if (afters != null) return afters;
            afters = new List<AfterCause>();
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                if (info?.causes == null) continue;
                foreach (var c in info.causes)
                {
                    // From an illness got over to a horror: the per-meal and per-smoke ones after them roll in Notify_Ate.
                    if (c == null || c.trigger < AilmentTrigger.AfterIllness || c.trigger > AilmentTrigger.Horror) continue;
                    var a = new AfterCause { def = def, info = info, cause = c };
                    if (c.trigger == AilmentTrigger.AfterIllness || c.trigger == AilmentTrigger.Healed)
                    {
                        foreach (var n in c.after ?? new List<string>())
                        {
                            var h = DefDatabase<HediffDef>.GetNamedSilentFail(n);
                            if (h != null && h != def) a.watched.Add(h);
                        }
                        if (a.watched.Count == 0) continue;
                    }
                    if (!c.partGroup.NullOrEmpty())
                    {
                        a.group = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail(c.partGroup);
                        if (a.group == null) continue;
                    }
                    afters.Add(a);
                }
            }
            return afters;
        }

        /// <summary>An Anomaly entity (false without Anomaly, or when the game can't say).</summary>
        private static bool Entity(RaceProperties race)
        {
            try
            {
                return race != null && race.IsAnomalyEntity;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Once an hour: what the colonist has come through lately, and what may follow it. An illness they had and have
        /// got over (a cough after the flu), an injury that has healed (a limp after a broken leg), a fight at home on the
        /// first night's sleep after it (bad nights), and a horror seen or suffered (unease).
        /// </summary>
        private void Afters(Pawn p, PawnDay d, bool awake, int now)
        {
            var list = AfterCauses();
            if (list.Count == 0) return;
            bool fightChecked = false, horrorChecked = false, hurtInFight = false, fought = false, horror = false;
            foreach (var a in list)
            {
                if (a.info.serious && !SeriousOn) continue;
                switch (a.cause.trigger)
                {
                    case AilmentTrigger.AfterIllness:
                        Illnesses(p, a);
                        break;
                    case AilmentTrigger.Healed:
                        Injuries(p, a);
                        break;
                    case AilmentTrigger.AfterFight:
                        if (awake) break;
                        if (!fightChecked)
                        {
                            fightChecked = true;
                            fought = FreshFight(p, now, out hurtInFight);
                        }
                        if (fought) Roll(p, a, hurtInFight ? a.cause.hurtFactor : 1f);
                        break;
                    case AilmentTrigger.Horror:
                        if (!horrorChecked)
                        {
                            horrorChecked = true;
                            horror = FreshHorror(p, d, now, a.cause.after);
                        }
                        if (horror) Roll(p, a, 1f);
                        break;
                }
            }
            Healed(p, d);
        }

        private void Roll(Pawn p, AfterCause a, float factor)
        {
            if (Rand.Chance(a.cause.chance * factor * Freq * PersonFactor(p, a.info)) && CanGet(p, a.def, a.info, false)) Give(p, a.def, a.info, false);
        }

        /// <summary>An illness they have now is noted once it's bad enough; once it's gone, whatever follows it gets its roll.</summary>
        private void Illnesses(Pawn p, AfterCause a)
        {
            var set = p.health.hediffSet;
            foreach (var w in a.watched)
            {
                string key = p.ThingID + "|" + w.defName + "|" + a.def.defName;
                var h = set.GetFirstHediffOfDef(w);
                if (h != null)
                {
                    if (h.Visible && h.Severity >= a.cause.minSeverity) carrying.Add(key);
                    continue;
                }
                if (carrying.Remove(key)) Roll(p, a, 1f);
            }
        }

        /// <summary>An injury that may leave something behind once it heals is noted (with its part, to know a lost limb from a healed one).</summary>
        private void Injuries(Pawn p, AfterCause a)
        {
            var hs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                if (!(hs[i] is Hediff_Injury inj) || inj.Part == null || !a.watched.Contains(inj.def) || inj.IsPermanent() || inj.Severity < a.cause.minSeverity) continue;
                if (a.group != null && !InGroup(inj.Part, a.group)) continue;
                if (!healing.ContainsKey(inj.loadID)) healing[inj.loadID] = p.ThingID + "|" + a.def.defName + "|" + inj.Part.Index;
            }
        }

        private static bool InGroup(BodyPartRecord part, BodyPartGroupDef group)
        {
            for (var x = part; x != null; x = x.parent)
                if (x.IsInGroup(group)) return true;
            return false;
        }

        private readonly List<int> healedTmp = new List<int>();

        /// <summary>
        /// The injuries noted for this colonist that are gone: healed, unless the part itself was lost or replaced (no
        /// limp after a leg is gone). One that became a scar stays, and is let go without a roll.
        /// </summary>
        private void Healed(Pawn p, PawnDay d)
        {
            if (healing.Count == 0) return;
            string prefix = p.ThingID + "|";
            healedTmp.Clear();
            var set = p.health.hediffSet;
            foreach (var kv in healing)
            {
                if (kv.Value == null || !kv.Value.StartsWith(prefix, StringComparison.Ordinal)) continue;
                Hediff live = null;
                for (int i = 0; i < set.hediffs.Count; i++)
                    if (set.hediffs[i].loadID == kv.Key)
                    {
                        live = set.hediffs[i];
                        break;
                    }
                if (live != null)
                {
                    if (live.IsPermanent()) healedTmp.Add(kv.Key);
                    continue;
                }
                healedTmp.Add(kv.Key);
                var parts = kv.Value.Split('|');
                if (parts.Length < 3) continue;
                var def = DefDatabase<HediffDef>.GetNamedSilentFail(parts[1]);
                var info = InfoOf(def);
                var cause = info?.Cause(AilmentTrigger.Healed);
                if (cause == null || (info.serious && !SeriousOn) || !d.rolled.Add("Healed|" + def.defName)) continue;
                BodyPartRecord part = null;
                try
                {
                    if (int.TryParse(parts[2], out int index) && index >= 0) part = p.RaceProps.body.GetPartAtIndex(index);
                }
                catch
                {
                    part = null;
                }
                if (part != null && (set.PartIsMissing(part) || set.PartOrAnyAncestorHasDirectlyAddedParts(part))) continue;
                if (Rand.Chance(cause.chance * Freq * PersonFactor(p, info)) && CanGet(p, def, info, false)) Give(p, def, info, false);
            }
            foreach (int id in healedTmp) healing.Remove(id);
        }

        /// <summary>
        /// Within a day of a big threat at home (a raid), they fought in it or were hurt in it, and haven't had the roll
        /// for this fight yet (once per fight).
        /// </summary>
        private bool FreshFight(Pawn p, int now, out bool hurt)
        {
            hurt = false;
            var map = p.Map;
            var ms = p.mindState;
            if (!p.Spawned || map == null || !map.IsPlayerHome || ms == null) return false;
            int threat = map.storyState?.LastThreatBigTick ?? -1;
            if (threat <= 0 || threat > now || now - threat > GenDate.TicksPerDay) return false;
            hurt = ms.lastHarmTick >= threat;
            if (!hurt && ms.lastAttackTargetTick < threat) return false;
            string key = p.ThingID + "|fight";
            if (last.TryGetValue(key, out int seen) && seen == threat) return false;
            last[key] = threat;
            return true;
        }

        /// <summary>
        /// A horror: a fresh wound from an entity (each wound counted once, one roll a day for them), or a fresh memory of
        /// one of these thoughts (each memory counted once: one renewed, a chimera seen again or more rambling heard, is the
        /// same horror until a day has passed).
        /// </summary>
        private bool FreshHorror(Pawn p, PawnDay d, int now, List<string> thoughts)
        {
            bool wounded = false;
            var hs = p.health.hediffSet.hediffs;
            for (int i = 0; i < hs.Count; i++)
            {
                if (!(hs[i] is Hediff_Injury inj) || inj.Severity < 2f || bitesRolled.Contains(inj.loadID) || !Entity(inj.sourceDef?.race)) continue;
                bitesRolled.Add(inj.loadID);
                wounded = true;
            }
            if (wounded && d.rolled.Add("Horror")) return true;
            if (thoughts.NullOrEmpty()) return false;
            var m = LifeConditions.Remembered(p, thoughts, 1f);
            if (m == null) return false;
            int mark = now - m.age;
            string key = p.ThingID + "|horror";
            // A renewed memory starts its age again: within a day of the last one counted, it isn't a fresh horror.
            if (last.TryGetValue(key, out int seen) && Math.Abs(seen - mark) < GenDate.TicksPerDay) return false;
            last[key] = mark;
            return true;
        }

        /// <summary>Colonies with modern medicine vaccinate: tetanus is much rarer there.</summary>
        private static float EraFactor
        {
            get
            {
                var tech = Avail.EffectiveTech;
                return tech >= TechLevel.Spacer ? 0.2f : tech == TechLevel.Industrial ? 0.4f : 1f;
            }
        }

        private static HediffDef flu, malnutrition, frail, hypothermia;
        private static bool lookedVanilla;

        private static void LookVanilla()
        {
            if (lookedVanilla) return;
            lookedVanilla = true;
            flu = DefDatabase<HediffDef>.GetNamedSilentFail("Flu");
            malnutrition = DefDatabase<HediffDef>.GetNamedSilentFail("Malnutrition");
            frail = DefDatabase<HediffDef>.GetNamedSilentFail("Frail");
            hypothermia = DefDatabase<HediffDef>.GetNamedSilentFail("Hypothermia");
        }

        private static bool HasAtLeast(Pawn p, HediffDef def, float severity)
        {
            if (def == null) return false;
            var h = p.health.hediffSet.GetFirstHediffOfDef(def);
            return h != null && h.Visible && h.Severity >= severity;
        }

        /// <summary>Old, frail, starving or chilled to the bone: pneumonia after a cold is a real danger for them.</summary>
        public static bool Vulnerable(Pawn p)
        {
            LookVanilla();
            return Flavor.HumanAge(p) >= 60f || p.DevelopmentalStage.Child() && Flavor.HumanAge(p) < 6f || HasAtLeast(p, malnutrition, 0.2f)
                   || HasAtLeast(p, frail, 0f) || HasAtLeast(p, hypothermia, 0.15f);
        }

        /// <summary>A cold, a chest cold or the flu that has taken hold: once a day, a chance of pneumonia (much more for the vulnerable).</summary>
        private void AfterCold(Pawn p, PawnDay d)
        {
            LookVanilla();
            bool sick = false;
            foreach (var h in p.health.hediffSet.hediffs)
            {
                if (!h.Visible || h.Severity < 0.25f) continue;
                if (h.def == flu || InfoOf(h.def)?.key is "HeadCold" or "ChestCold")
                {
                    sick = true;
                    break;
                }
            }
            if (!sick) return;
            d.rolled.Add("AfterCold");
            float vulnerable = Vulnerable(p) ? 1f : 0.15f;
            foreach (var def in Defs)
            {
                var info = InfoOf(def);
                var cause = info?.Cause(AilmentTrigger.AfterCold);
                if (cause == null) continue;
                if (Rand.Chance(cause.chance * vulnerable * Freq * SeriousFactor(p, info)) && CanGet(p, def, info, false))
                {
                    Give(p, def, info, false);
                    return;
                }
            }
        }

        /// <summary>
        /// Someone asleep with a contagious illness that shows can pass it to whoever sleeps in the same room: less while
        /// they're being treated, not at all from a room of their own. Lice (typhus) only in a dirty room or to the unwashed.
        /// </summary>
        private void Spread(Pawn p)
        {
            if (!p.Spawned) return;
            Room room = null;
            foreach (var h in p.health.hediffSet.hediffs)
            {
                var info = InfoOf(h.def);
                if (info == null || info.spreadPerHour <= 0f || !h.Visible || (info.serious && !SeriousOn)) continue;
                if (room == null)
                {
                    var bed = RestUtility.CurrentBed(p);
                    room = bed?.GetRoom();
                    if (room == null || room.PsychologicallyOutdoors) return;
                }
                bool dirtyRoom = AilmentChecks.Dirty(room);
                // A quarantine decree of their colony keeps the sick apart (DecreeWork.ContagionFactorFor); so does the order's
                // sick room while it stands (Peoples/Events3/SickRoom.cs).
                float chance = info.spreadPerHour * (h.IsTended() ? info.spreadWhileTended : 1f) * Freq * DecreeWork.ContagionFactorFor(p) * SickRoom.SpreadFactor(p);
                foreach (var bed in room.ContainedBeds)
                {
                    foreach (var other in bed.CurOccupants)
                    {
                        if (other == p || !Eligible(other) || RestUtility.Awake(other)) continue;
                        if (info.spreadNeedsDirt && !dirtyRoom && !AilmentChecks.Unwashed(other) && !AilmentChecks.Unwashed(p)) continue;
                        if (!Rand.Chance(chance * (info.serious ? IllnessBudget.SpreadFactor(other) : 1f)) || !CanGet(other, h.def, info, true)) continue;
                        Give(other, h.def, info, true);
                    }
                }
            }
        }

        // ---------------- Diet ----------------

        /// <summary>Whether the colony's meals are being watched (Rimfolk's meal hook is on and applied).</summary>
        public static bool DietKnown => RimfolkPatches.On && RimfolkPatches.Applied.Contains(nameof(Patch_AilmentDiet));

        /// <summary>
        /// A colonist ate something: fruit and vegetables (raw or cooked in) and sweets are noted, and a rich meal, a drink,
        /// raw meat or fish, or a smoke gets its rolls (one ailment at most from it).
        /// </summary>
        public void Notify_Ate(Pawn p, Thing food)
        {
            var def = food?.def;
            if (def?.ingestible == null || p == null) return;
            string id = p.ThingID;
            if (IsFresh(food)) freshDay[id] = Find.TickManager.TicksGame / GenDate.TicksPerDay;
            if (IsSweet(def)) sweets[id] = (sweets.TryGetValue(id, out float s) ? s : 0f) + 1f;
            if (!On || !Eligible(p) || Find.TickManager.TicksGame < GenDate.TicksPerDay * 2) return;
            bool rich = def.ingestible.preferability >= FoodPreferability.MealFine;
            bool drink = IsAlcohol(def);
            bool raw = IsRawFlesh(def);
            // A smoke counts for more from someone who smokes every day (the game's own tolerance for the drug).
            float smoke = IsSmoke(def) ? AilmentMath.SmokeFactor(Tolerance(p, def)) : 0f;
            if (!rich && !drink && !raw && smoke <= 0f) return;
            float age = Flavor.HumanAge(p);
            foreach (var d in Defs)
            {
                var info = InfoOf(d);
                if (info?.causes == null || info.serious) continue;
                var c = rich ? info.Cause(AilmentTrigger.RichMeal) : null;
                float chance = c != null ? c.chance * (age >= 60f ? 2f : age >= 40f ? 1.5f : 1f) : 0f;
                var dc = drink ? info.Cause(AilmentTrigger.Drink) : null;
                if (dc != null) chance = Mathf.Max(chance, dc.chance);
                var rc = raw ? info.Cause(AilmentTrigger.RawFood) : null;
                if (rc != null) chance = Mathf.Max(chance, rc.chance);
                var sc = smoke > 0f ? info.Cause(AilmentTrigger.Smoke) : null;
                if (sc != null) chance = Mathf.Max(chance, sc.chance * smoke);
                if (chance <= 0f) continue;
                // Fruit or vegetables lately keep some away (gout: half as often).
                if (info.freshFactor != 1f) chance *= AilmentMath.FreshFactor(AteFreshWithin(p, info.freshDays), info.freshFactor);
                if (Rand.Chance(chance * Freq * PersonFactor(p, info)) && CanGet(p, d, info, false))
                {
                    Give(p, d, info, false);
                    return;
                }
            }
        }

        /// <summary>Raw meat or raw fish: meat that isn't in a meal and wasn't cooked (never a corpse eaten in desperation).</summary>
        private static bool IsRawFlesh(ThingDef d)
        {
            var ing = d.ingestible;
            if (ing == null || ing.IsMeal || d.IsCorpse) return false;
            if (ing.preferability != FoodPreferability.RawBad && ing.preferability != FoodPreferability.RawTasty && ing.preferability != FoodPreferability.DesperateOnly) return false;
            return d.IsMeat || (ing.foodType & FoodTypeFlags.Meat) != 0 || d.defName.IndexOf("Fish", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// A smoke: a drug the game smokes (its sound or its order says so: a joint, a cigarette, a cigar), or one of
        /// smokeleaf, nicotine or tobacco.
        /// </summary>
        private static bool IsSmoke(ThingDef d)
        {
            if (!d.IsDrug || d.ingestible == null) return false;
            string sound = d.ingestible.ingestSound?.defName;
            if (sound != null && sound.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            string order = d.ingestible.ingestCommandString;
            if (!order.NullOrEmpty() && order.StartsWith("Smoke", StringComparison.OrdinalIgnoreCase)) return true;
            string chem = d.GetCompProperties<CompProperties_Drug>()?.chemical?.defName;
            return chem != null && (chem.IndexOf("Smokeleaf", StringComparison.OrdinalIgnoreCase) >= 0 || chem.IndexOf("Nicotine", StringComparison.OrdinalIgnoreCase) >= 0
                                    || chem.IndexOf("Tobacco", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Their tolerance for the drug's chemical (0 to 1): how much of it they've had lately, by the game's own count.</summary>
        private static float Tolerance(Pawn p, ThingDef d)
        {
            var tol = d.GetCompProperties<CompProperties_Drug>()?.chemical?.toleranceHediff;
            var h = tol != null ? p.health?.hediffSet?.GetFirstHediffOfDef(tol) : null;
            return h?.Severity ?? 0f;
        }

        private static bool IsAlcohol(ThingDef d)
        {
            if (!d.IsDrug) return false;
            var drug = d.GetCompProperties<CompProperties_Drug>();
            return drug?.chemical != null && drug.chemical == ChemicalDefOf.Alcohol;
        }

        private static bool IsFresh(Thing food)
        {
            if ((food.def.ingestible.foodType & FoodTypeFlags.VegetableOrFruit) != 0) return true;
            var ingredients = food.TryGetComp<CompIngredients>()?.ingredients;
            if (ingredients == null) return false;
            foreach (var i in ingredients)
                if (i?.ingestible != null && (i.ingestible.foodType & FoodTypeFlags.VegetableOrFruit) != 0)
                    return true;
            return false;
        }

        private static readonly string[] SweetWords = { "Chocolate", "Candy", "Sweet", "Honey", "Jam", "Cake", "Dessert", "Sugar", "Pie", "Ambrosia" };

        private static bool IsSweet(ThingDef d)
        {
            if (d.IsDrug && d.ingestible.joyKind?.defName != "Gluttonous") return false;
            if (d.ingestible.joy > 0f && d.ingestible.joyKind?.defName == "Gluttonous") return true;
            foreach (var w in SweetWords)
                if (d.defName.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        /// <summary>
        /// They had fruit or vegetables today, though not in a meal the hook saw: the fruit and vegetables on a feast's
        /// table (Interplay/).
        /// </summary>
        public void MarkFresh(Pawn p)
        {
            if (p != null) freshDay[p.ThingID] = Find.TickManager.TicksGame / GenDate.TicksPerDay;
        }

        /// <summary>They've had fruit or vegetables within the last days (true when the diet isn't being watched).</summary>
        public bool AteFreshWithin(Pawn p, float daysBack)
        {
            if (p == null || !DietKnown) return true;
            if (!freshDay.TryGetValue(p.ThingID, out int day)) return true;
            return Find.TickManager.TicksGame / GenDate.TicksPerDay - day <= Mathf.CeilToInt(daysBack);
        }

        // ---------------- Doctors and getting better ----------------

        /// <summary>Someone tended an ailment: the first time for a serious case, the doctor takes it to heart.</summary>
        public void Notify_Tended(Pawn patient, Hediff h)
        {
            var info = InfoOf(h?.def);
            if (info == null || patient == null) return;
            var doctor = DoctorOf(patient);
            if (doctor == null) return;
            bool first = !doctors.ContainsKey(h.loadID);
            doctors[h.loadID] = doctor.ThingID;
            if (!first || doctor == patient || doctor.Faction != Faction.OfPlayer) return;
            if (info.serious)
            {
                CouncilGameComponent.GiveThought(doctor, AilmentDefOf.Council_Ail_HardCase, null, 1f);
                if (Rand.Chance(0.6f)) Journal(doctor, "Council_Journal_Ail_Doctor", h.def, info, patient);
            }
            else if (Rand.Chance(0.12f)) Journal(doctor, "Council_Journal_Ail_Doctor", h.def, info, patient);
        }

        /// <summary>The colonist tending this patient right now.</summary>
        private static Pawn DoctorOf(Pawn patient)
        {
            if (!patient.Spawned || patient.Map == null) return null;
            if (patient.CurJobDef == JobDefOf.TendPatient && patient.CurJob?.targetA.Thing == patient) return patient;
            // Slaves tend too; a mech paramedic is no doctor to credit.
            foreach (var c in patient.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
                if (c.RaceProps.Humanlike && c.CurJobDef == JobDefOf.TendPatient && c.CurJob?.targetA.Thing == patient)
                    return c;
            return null;
        }

        private static Pawn ColonistById(string id)
        {
            if (id.NullOrEmpty()) return null;
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToList())
                if (p.ThingID == id)
                    return p;
            return null;
        }

        /// <summary>An ailment ended (its comp heard it go); handled on the next tick.</summary>
        public static void QueueEnded(Pawn p, Hediff h)
        {
            if (p == null || h?.def == null) return;
            ended.Add(new Ended { pawn = p, def = h.def, severity = h.Severity, loadID = h.loadID });
        }

        private void ProcessEnded()
        {
            var list = ended.ToList();
            ended.Clear();
            foreach (var e in list)
            {
                try
                {
                    Recovered(e);
                }
                catch (Exception ex)
                {
                    CouncilLog.ErrorOnce("ailment ended", ex);
                }
            }
        }

        private void Recovered(Ended e)
        {
            string doctorId = doctors.TryGetValue(e.loadID, out var d) ? d : null;
            doctors.Remove(e.loadID);
            announced.Remove(e.loadID);
            var p = e.pawn;
            if (p == null || p.Dead || p.Destroyed || p.Discarded || p.health?.hediffSet == null) return;
            var info = InfoOf(e.def);
            if (info == null) return;
            // Cured outright (a healer serum, surgery, a resurrection) rather than got over: only what a cure leaves.
            if (e.severity > 0.001f)
            {
                AfterEffects(p, info.curedAfterEffects);
                return;
            }
            // Got over it: what it leaves behind for a while.
            AfterEffects(p, info.afterEffects);
            if (p.Faction != Faction.OfPlayer || !People.HasInnerLife(p)) return;
            if (info.serious)
            {
                News.Post("CC_Ail_Recovered".Translate(p.Named("PAWN"), NameOf(e.def).Named("ILLNESS")).Resolve(), new LookTargets(p),
                    NewsKind.Health, MessageTypeDefOf.PositiveEvent, Importance.Notable);
                CouncilGameComponent.GiveThought(p, AilmentDefOf.Council_Ail_Survived);
                Journal(p, "Council_Journal_Ail_Better", e.def, info);
                var doctor = ColonistById(doctorId);
                if (doctor != null && doctor != p)
                {
                    CouncilGameComponent.GiveThought(doctor, AilmentDefOf.Council_Ail_PulledThrough, null, -1f, "CC_Cause_About".Translate(p.LabelShort).ToString());
                    Journal(doctor, "Council_Journal_Ail_DoctorSaved", e.def, info, p);
                    // Counts toward the doctor's name (Health/HealthTracker.cs).
                    HealthTracker.Instance?.PulledThrough(doctor, p, NameOf(e.def), 1f, true);
                }
            }
            else if (!info.lingering && Rand.Chance(0.15f)) Journal(p, "Council_Journal_Ail_Better", e.def, info);
        }

        private void AfterEffects(Pawn p, List<AilmentAfterEffect> list)
        {
            if (list == null) return;
            foreach (var ae in list)
            {
                if (ae?.hediff == null || p.health.hediffSet.HasHediff(ae.hediff) || !Rand.Chance(ae.chance)) continue;
                var after = HediffMaker.MakeHediff(ae.hediff, p);
                after.Severity = ae.severity.RandomInRange;
                p.health.AddHediff(after);
                announced.Add(after.loadID);
            }
        }

        /// <summary>An illness killed them: the doctor who fought it remembers.</summary>
        public void Notify_Died(Pawn p, Hediff h)
        {
            if (h == null) return;
            string doctorId = doctors.TryGetValue(h.loadID, out var d) ? d : null;
            doctors.Remove(h.loadID);
            var doctor = ColonistById(doctorId);
            if (doctor != null && doctor != p) Journal(doctor, "Council_Journal_Ail_DoctorLost", h.def, InfoOf(h.def), p);
        }

        // ---------------- The catching clock ----------------

        /// <summary>A sickness in the region (a world event) makes everything go round more.</summary>
        private static float SituationFactor()
        {
            var world = WorldSituations.Instance;
            if (world == null) return 1f;
            foreach (var s in world.Running)
                if (s?.def != null && s.def.kind == "sickness")
                    return 0.6f;
            return 1f;
        }

        private void Clock()
        {
            if (!DebugSettings.enableRandomDiseases) return;
            var difficulty = Find.Storyteller?.difficulty;
            float interval = difficulty?.diseaseIntervalFactor ?? 1f;
            if (interval >= Difficulty.DiseaseIntervalFactorCutoff) return;
            float situation = SituationFactor();
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome || map.Biome == null || map.Biome.inVacuum) continue;
                float everyday = AilmentMath.CatchingMtbDays(EverydayCatchingDays, map.Biome.diseaseMtbDays, interval, Freq, situation);
                if (Rand.MTBEventOccurs(everyday, GenDate.TicksPerDay, GenDate.TicksPerHour)) TryCatching(map, false);
                if (!SeriousOn) continue;
                // A crowded, dirty colony catches them more often (Ailments/LifeRisks.cs), and so does one whose serious
                // illnesses share the game's own rate (Ailments/IllnessBudget.cs: most of them take a turn of the game's).
                float serious = AilmentMath.CatchingMtbDays(SeriousCatchingDays, map.Biome.diseaseMtbDays, interval, Freq, situation / (LifeRisks.SicknessFactor(map) * IllnessBudget.Readiness));
                if (Rand.MTBEventOccurs(serious, GenDate.TicksPerDay, GenDate.TicksPerHour)) TryCatching(map, true);
            }
        }

        /// <summary>Fires one catching ailment that fits the map now, through the storyteller (so its refire days count).</summary>
        public bool TryCatching(Map map, bool serious)
        {
            var options = new List<(IncidentDef def, IncidentParms parms, float weight)>();
            foreach (var def in Incidents)
            {
                if (!(def.Worker is IncidentWorker_Ailment worker) || (InfoOf(def.diseaseIncident)?.serious ?? false) != serious) continue;
                var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                if (!def.Worker.CanFireNow(parms)) continue;
                float w = worker.Weight(map);
                if (w > 0f) options.Add((def, parms, w));
            }
            if (options.Count == 0) return false;
            var pick = options.RandomElementByWeight(o => o.weight);
            // A serious one waits within the shared illness budget on this home (one it puts off is counted there).
            if (serious && !IllnessBudget.Allows(map, pick.def.diseaseIncident, null)) return false;
            return Find.Storyteller.TryFire(new FiringIncident(pick.def, null, pick.parms));
        }

        // ---------------- The shared illness budget ----------------

        /// <summary>A home's part of the shared illness budget (Ailments/IllnessBudget.cs), made when first needed.</summary>
        public IllnessLedger Ledger(Map map, bool create)
        {
            if (map == null) return null;
            budget ??= new Dictionary<int, IllnessLedger>();
            if (budget.TryGetValue(map.uniqueID, out var b) && b != null) return b;
            if (!create) return null;
            b = new IllnessLedger();
            budget[map.uniqueID] = b;
            return b;
        }

        /// <summary>
        /// The ledgers of homes that are gone, or with nothing left worth keeping, let go; with the budget off, nothing is
        /// owed (as it was before it).
        /// </summary>
        private void PruneBudget()
        {
            if (budget == null || budget.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            bool on = IllnessBudget.On;
            foreach (int id in budget.Keys.ToList())
            {
                var b = budget[id];
                var map = Find.Maps.FirstOrDefault(m => m.uniqueID == id);
                if (b == null || map == null || !map.IsPlayerHome)
                {
                    budget.Remove(id);
                    continue;
                }
                float keep = IllnessBudget.KeepDays(map);
                if (!on)
                {
                    b.owed.Clear();
                    b.owedFor.Clear();
                }
                IllnessBudgetMath.Prune(b, now, keep);
                if (IllnessBudgetMath.Forgettable(b, now, keep)) budget.Remove(id);
            }
        }

        // ---------------- Saving ----------------

        private void Prune()
        {
            var ids = CouncilGameComponent.KnownPawnIds();
            int now = Find.TickManager.TicksGame;
            last.RemoveAll(kv => now - kv.Value > GenDate.TicksPerDay * 120 || kv.Value > now);
            CouncilGameComponent.PruneByPawn(last);
            foreach (var k in freshDay.Keys.Where(k => !ids.Contains(k)).ToList()) freshDay.Remove(k);
            foreach (var k in seenDay.Keys.Where(k => !ids.Contains(k)).ToList()) seenDay.Remove(k);
            foreach (var k in sweets.Keys.Where(k => !ids.Contains(k) || sweets[k] < 0.05f).ToList()) sweets.Remove(k);
            had.RemoveWhere(k =>
            {
                int i = k.IndexOf('|');
                return i <= 0 || !ids.Contains(k.Substring(0, i));
            });
            carrying.RemoveWhere(k =>
            {
                int i = k.IndexOf('|');
                return i <= 0 || !ids.Contains(k.Substring(0, i));
            });
            foreach (var k in healing.Where(kv =>
                     {
                         int i = kv.Value?.IndexOf('|') ?? -1;
                         return i <= 0 || !ids.Contains(kv.Value.Substring(0, i));
                     }).Select(kv => kv.Key).ToList())
                healing.Remove(k);
            // Hediffs that are gone: the colony's people's current ones are all that matter, wherever they are. Someone away
            // (a journey, an outpost, a season with another people) keeps theirs, or a serious illness they carry would get
            // its letter again on their return and a wound already rolled for tetanus another roll.
            var live = new HashSet<int>();
            foreach (var p in OursAnywhere())
            {
                var hs = p?.health?.hediffSet?.hediffs;
                if (hs == null) continue;
                foreach (var h in hs) live.Add(h.loadID);
            }
            announced.RemoveWhere(id => !live.Contains(id));
            woundsRolled.RemoveWhere(id => !live.Contains(id));
            bitesRolled.RemoveWhere(id => !live.Contains(id));
            foreach (var k in doctors.Keys.Where(k => !live.Contains(k)).ToList()) doctors.Remove(k);
            foreach (var p in days.Keys.Where(p => p == null || p.Dead || p.Destroyed || !Eligible(p)).ToList()) days.Remove(p);
            PruneBudget();
        }

        /// <summary>
        /// The colony's people anywhere: on the maps, in caravans and transporters, waiting in the world (a journey, a stay
        /// away) or at an outpost.
        /// </summary>
        private static List<Pawn> OursAnywhere()
        {
            var seen = new HashSet<Pawn>();
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToList())
                if (p != null) seen.Add(p);
            foreach (var p in PawnsFinder.AllMapsWorldAndTemporary_Alive.ToList())
                if (p != null && p.Faction == Faction.OfPlayer && People.StillOurs(p)) seen.Add(p);
            foreach (var p in People.OffMapColonists().ToList())
                if (p != null && People.StillOurs(p)) seen.Add(p);
            return seen.ToList();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                try
                {
                    Prune();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("ailments clean-up before saving", e);
                }
            }
            Scribe_Collections.Look(ref last, "last", LookMode.Value, LookMode.Value, ref tmpKeys1, ref tmpInts1);
            Scribe_Collections.Look(ref freshDay, "freshDay", LookMode.Value, LookMode.Value, ref tmpKeys2, ref tmpInts2);
            Scribe_Collections.Look(ref seenDay, "seenDay", LookMode.Value, LookMode.Value, ref tmpKeys3, ref tmpInts3);
            Scribe_Collections.Look(ref sweets, "sweets", LookMode.Value, LookMode.Value, ref tmpKeys4, ref tmpFloats);
            Scribe_Collections.Look(ref announced, "announced", LookMode.Value);
            Scribe_Collections.Look(ref woundsRolled, "woundsRolled", LookMode.Value);
            Scribe_Collections.Look(ref bitesRolled, "bitesRolled", LookMode.Value);
            Scribe_Collections.Look(ref doctors, "doctors", LookMode.Value, LookMode.Value, ref tmpIds, ref tmpDoctors);
            Scribe_Collections.Look(ref had, "had", LookMode.Value);
            Scribe_Collections.Look(ref carrying, "carrying", LookMode.Value);
            Scribe_Collections.Look(ref healing, "healing", LookMode.Value, LookMode.Value, ref tmpHealingIds, ref tmpHealing);
            Scribe_Values.Look(ref lastSeriousTick, "lastSeriousTick", -9999999);
            // An older save has none: every home starts owing nothing.
            Scribe_Collections.Look(ref budget, "illnessBudget", LookMode.Value, LookMode.Deep, ref tmpBudgetKeys, ref tmpBudget);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                last ??= new Dictionary<string, int>();
                freshDay ??= new Dictionary<string, int>();
                seenDay ??= new Dictionary<string, int>();
                sweets ??= new Dictionary<string, float>();
                announced ??= new HashSet<int>();
                woundsRolled ??= new HashSet<int>();
                bitesRolled ??= new HashSet<int>();
                doctors ??= new Dictionary<int, string>();
                had ??= new HashSet<string>();
                carrying ??= new HashSet<string>();
                healing ??= new Dictionary<int, string>();
                budget ??= new Dictionary<int, IllnessLedger>();
                foreach (int id in budget.Where(kv => kv.Value == null).Select(kv => kv.Key).ToList()) budget.Remove(id);
            }
        }
    }

    [DefOf]
    public static class AilmentDefOf
    {
        public static ThoughtDef Council_Ail_HardCase;
        public static ThoughtDef Council_Ail_PulledThrough;
        public static ThoughtDef Council_Ail_Survived;

        static AilmentDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(AilmentDefOf));
        }
    }
}
