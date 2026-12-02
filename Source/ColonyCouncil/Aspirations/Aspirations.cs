using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// A life goal: something a colonist has set their heart on doing before they die (master a craft, marry,
    /// raise a child, earn a name, teach someone everything they know). Long arcs, measured in seasons and years.
    /// </summary>
    public class AspirationDef : Def
    {
        public Type workerClass = typeof(AspirationWorker);
        public float weight = 1f;
        /// <summary>Who would want this (traits, passions, mood, office...).</summary>
        public DilemmaRole who;
        public bool children;
        /// <summary>Only for someone at least this old, in human years (long-lived genes count at their own pace).</summary>
        public float minAge;
        /// <summary>The heart's goals: the need to have well met (see AspirationWorker_HeartStreak).</summary>
        public HeartNeed heartNeed = HeartNeed.Belonging;
        /// <summary>Skill workers: this skill, or (empty) one they're passionate about.</summary>
        public SkillDef skill;
        /// <summary>Skill workers: the level to reach (at least current + gain).</summary>
        public int level = 15;
        public int gain = 4;
        /// <summary>Record workers: RecordDef name, and how much more of it.</summary>
        public string record;
        /// <summary>Record, Friends, Room, Years, ColonySize, Counter: the amount.</summary>
        public float amount = 1f;
        /// <summary>Counter workers: the event counted (graduated, peace, omen).</summary>
        public string counter;
        /// <summary>Office workers: this seat, or any.</summary>
        public OfficeDef office;
        /// <summary>The goal as a verb phrase, used in sentences: "master {SKILL}", "find someone to marry".</summary>
        [MustTranslate] public string goal;
        /// <summary>
        /// What they did, once done, short and in the past ("cooked five hundred meals"; {SKILL} and {COUNT} as in the
        /// goal): their title on the Story tab and the deed told round the colony. None: "did what they set out to do".
        /// </summary>
        [MustTranslate] public string deed;
        /// <summary>
        /// What can make someone set their heart on this, beyond who they are: battle, downed (a brush with death),
        /// loss (someone close died or was taken), birth (a child born in the colony), omen (their dream came true),
        /// fulfilled (someone they care about just achieved this same goal), or thought:ThoughtDefName (a recent
        /// memory, e.g. thought:AttendedWedding). A spark makes the goal far likelier, can change their mind about a
        /// goal they've barely started, and tags the chosen line [sparked] and [spark:battle] etc.
        /// </summary>
        public List<string> sparks;
        public float sparkDays = 4f;
        /// <summary>
        /// A goal that grows up with them: once they are no longer a child (or, with <see cref="grownAge"/>, once they
        /// reach that age), it becomes this one, if they could want it at all: a child learning their letters wants to
        /// be a scholar, a youngster who wants to be taken seriously wants a say in the council. Otherwise they have
        /// simply outgrown it, and choose something else in time.
        /// </summary>
        public AspirationDef growsInto;
        public float grownAge;
        /// <summary>
        /// An old colonist's last wish: if they die before it, those who loved them feel it (a memory), and someone is
        /// likelier to take it up and finish it for them.
        /// </summary>
        public bool lastWish;
        /// <summary>A memory for them when they give the goal up (it became impossible, or years went by without it).</summary>
        public ThoughtDef lostThought;
        /// <summary>Feeling workers: the feeling it is about (a FeelingDef key: Grief, Shame...).</summary>
        public string feeling;
        /// <summary>Tie workers: the kind of bond.</summary>
        public TieKind tie = TieKind.Friends;
        /// <summary>Beliefs that rule it out (Wishes/Beliefs.cs): no hunter's legend for one whose faith forbids killing animals.</summary>
        public List<Belief> forbiddenBy;

        [Unsaved] private ulong forbiddenMask;
        [Unsaved] private bool forbiddenMaskSet;

        /// <summary>This colonist's beliefs rule the goal out.</summary>
        public bool AgainstBeliefsOf(Pawn p)
        {
            if (!forbiddenMaskSet)
            {
                forbiddenMask = BeliefMath.Mask(forbiddenBy);
                forbiddenMaskSet = true;
            }
            return Beliefs.ForbidsAny(p, forbiddenMask);
        }
        /// <summary>A goal of a seat on the council names the seat: its words say it by its name in the colony's age.</summary>
        public string InAge(string text) => workerClass != null && typeof(AspirationWorker_Office).IsAssignableFrom(workerClass) ? OfficeNames.InAge(text) : text;

        /// <summary>Journal, when they set their heart on it ({GOAL}).</summary>
        public ToneLines chosen = new ToneLines();
        /// <summary>Journal and the letter, when they achieve it ({GOAL}).</summary>
        public ToneLines achieved = new ToneLines();

        [Unsaved] private AspirationWorker worker;

        public AspirationWorker Worker
        {
            get
            {
                if (worker == null)
                {
                    worker = (AspirationWorker)Activator.CreateInstance(workerClass);
                    worker.def = this;
                }
                return worker;
            }
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (goal.NullOrEmpty()) yield return "life goal has no goal text";
            if (workerClass == null || !typeof(AspirationWorker).IsAssignableFrom(workerClass)) yield return "workerClass must be an AspirationWorker";
            if (achieved == null || !achieved.Any) yield return "life goal has no achieved lines";
            if (growsInto == this) yield return "a goal can't grow into itself";
            if (grownAge > 0f && growsInto == null) yield return "grownAge without growsInto";
        }
    }

    public class Aspiration : IExposable
    {
        public AspirationDef def;
        public Pawn pawn;
        public SkillDef skill;
        public float baseline;
        /// <summary>A pawn the goal is about, by id (a float baseline can't hold large ids exactly once saved).</summary>
        public int pawnRef = -1;
        public float target;
        public int startedTick;
        public bool done;
        public int doneTick;
        /// <summary>What set them on it (a spark key: battle, loss, fulfilled...), if anything.</summary>
        public string spark;
        /// <summary>Someone's name tied to the spark: who inspired them, or whose unfinished goal they took up.</summary>
        public string sparkName;
        /// <summary>Taken up from someone who died before reaching it.</summary>
        public bool inherited;
        /// <summary>Chosen by a change of heart: it holds now (one change of heart a goal, GoalMath.MayChangeHeart).</summary>
        public bool turned;

        /// <summary>The skill the goal was about, marked once it's reached (GoalRewards): it never slips, and comes a little faster.</summary>
        public SkillDef mark;

        public string Goal => def == null ? "" : def.InAge(def.goal).Formatted((skill?.label ?? "").Named("SKILL"), target.ToString("0").Named("COUNT")).Resolve();

        /// <summary>What they did, once done ("cooked five hundred meals").</summary>
        public string Deed => def == null ? "" : (def.deed.NullOrEmpty() ? "CC_Asp_DeedPlain".Translate().Resolve()
            : def.InAge(def.deed).Formatted((skill?.label ?? "").Named("SKILL"), target.ToString("0").Named("COUNT")).Resolve());

        public float Progress => def == null ? 0f : Mathf.Clamp01(def.Worker.Progress(this));

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Defs.Look(ref skill, "skill");
            Scribe_Values.Look(ref baseline, "baseline");
            Scribe_Values.Look(ref target, "target");
            Scribe_Values.Look(ref startedTick, "startedTick");
            Scribe_Values.Look(ref done, "done");
            Scribe_Values.Look(ref doneTick, "doneTick");
            Scribe_Values.Look(ref spark, "spark");
            Scribe_Values.Look(ref sparkName, "sparkName");
            Scribe_Values.Look(ref pawnRef, "pawnRef", -1);
            Scribe_Values.Look(ref inherited, "inherited");
            Scribe_Values.Look(ref turned, "turned");
            Scribe_Defs.Look(ref mark, "mark");
        }

        /// <summary>"after a battle", "inspired by Ann", "for Bo": why they want it, or null.</summary>
        public string SparkText
        {
            get
            {
                if (inherited) return "CC_Asp_Spark_Inherited".Translate(sparkName ?? "?").Resolve();
                if (spark.NullOrEmpty()) return null;
                // A memory that sparked it, in words ("after a fine meal", Rimfolk_Aspirations_Sparks.xml), not the memory's
                // label quoted; one with no words of its own is "after what happened".
                if (spark.StartsWith("thought:"))
                {
                    string words = "CC_Asp_Spark_thought_" + spark.Substring(8);
                    if (words.CanTranslate()) return words.Translate().Resolve();
                }
                string key = "CC_Asp_Spark_" + (spark.StartsWith("thought:") ? "thought" : spark);
                return key.CanTranslate() ? key.Translate(sparkName ?? "").Resolve() : null;
            }
        }
    }

    // ---------------- Workers ----------------

    public class AspirationWorker
    {
        public AspirationDef def;

        public virtual bool CanHave(Pawn p) => true;

        /// <summary>Sets the skill, baseline and target. False if it can't be set up for them after all.</summary>
        public virtual bool Init(Aspiration a) => true;

        public virtual float Progress(Aspiration a) => 0f;

        public virtual bool Done(Aspiration a) => Progress(a) >= 1f;

        public virtual bool StillPossible(Aspiration a) => true;

        public virtual string ProgressText(Aspiration a) => Progress(a).ToStringPercent();

        /// <summary>Once a day, before it's checked: a goal that keeps its own count (days in a row) updates it.</summary>
        public virtual void Daily(Aspiration a)
        {
        }
    }

    /// <summary>Reach a skill level.</summary>
    public class AspirationWorker_Skill : AspirationWorker
    {
        private SkillDef Pick(Pawn p) => def.skill ?? p.skills?.skills
            .Where(s => !s.TotallyDisabled && People.Passionate(s) && s.Level < 18)
            .RandomElementByWeightWithFallback(s => People.Burning(s) ? 3f : 1f)?.def;

        public override bool CanHave(Pawn p)
        {
            var sk = def.skill;
            if (sk == null) return Pick(p) != null;
            var rec = p.skills?.GetSkill(sk);
            return rec != null && !rec.TotallyDisabled && rec.Level < Mathf.Min(20, def.level);
        }

        public override bool Init(Aspiration a)
        {
            a.skill = Pick(a.pawn);
            var rec = a.skill != null ? a.pawn.skills?.GetSkill(a.skill) : null;
            if (rec == null) return false;
            a.baseline = rec.Level;
            a.target = Mathf.Min(20, Mathf.Max(def.level, rec.Level + def.gain));
            return true;
        }

        private static SkillRecord Rec(Aspiration a) => a.skill != null ? a.pawn.skills?.GetSkill(a.skill) : null;

        public override float Progress(Aspiration a)
        {
            var rec = Rec(a);
            if (rec == null) return 0f;
            float span = Mathf.Max(1f, a.target - a.baseline);
            return (rec.Level + rec.XpProgressPercent - a.baseline) / span;
        }

        public override bool Done(Aspiration a) => (Rec(a)?.Level ?? 0) >= a.target;

        public override bool StillPossible(Aspiration a) => Rec(a) != null && !Rec(a).TotallyDisabled;

        public override string ProgressText(Aspiration a) => "CC_Asp_SkillProgress".Translate(a.skill?.label ?? "", Rec(a)?.Level ?? 0, a.target.ToString("0"));
    }

    /// <summary>Add to one of their records (kills, things built, meals cooked...).</summary>
    public class AspirationWorker_Record : AspirationWorker
    {
        private RecordDef Rec => DefDatabase<RecordDef>.GetNamedSilentFail(def.record);

        public override bool CanHave(Pawn p)
        {
            if (Rec == null || p.records == null) return false;
            // Some mod lists (medieval ones especially) have no mechanoids at all.
            if (Rec == RecordDefOf.KillsMechanoids && !People.MechanoidsAround) return false;
            return true;
        }

        public override bool Init(Aspiration a)
        {
            a.baseline = a.pawn.records.GetValue(Rec);
            a.target = a.baseline + def.amount;
            return true;
        }

        private float Now(Aspiration a) => Rec != null && a.pawn.records != null ? a.pawn.records.GetValue(Rec) : a.baseline;

        public override float Progress(Aspiration a) => (Now(a) - a.baseline) / Mathf.Max(1f, a.target - a.baseline);

        public override string ProgressText(Aspiration a) => "CC_Asp_CountProgress".Translate((Now(a) - a.baseline).ToString("0"), (a.target - a.baseline).ToString("0"));
    }

    /// <summary>Marry.</summary>
    public class AspirationWorker_Spouse : AspirationWorker
    {
        private static bool Married(Pawn p) => p.relations != null && p.relations.DirectRelations.Any(r => r.def == PawnRelationDefOf.Spouse && r.otherPawn != null && !r.otherPawn.Dead);

        public override bool CanHave(Pawn p)
        {
            var asexual = DefDatabase<TraitDef>.GetNamedSilentFail("Asexual");
            return !Married(p) && (asexual == null || p.story?.traits?.HasTrait(asexual) != true);
        }

        /// <summary>
        /// A partner they can't share a bed with until they're married (a faith that keeps lovin to the married): the
        /// wedding becomes what they set their heart on, far more often (Wishes/Beliefs.cs).
        /// </summary>
        public static float FaithFactor(Pawn p)
        {
            var partner = LovePartnerRelationUtility.ExistingLovePartner(p, false);
            return partner != null && Beliefs.WaitingForMarriage(p, partner) ? 4f : 1f;
        }

        public override float Progress(Aspiration a)
        {
            if (Married(a.pawn)) return 1f;
            var p = a.pawn;
            if (p.relations != null && p.relations.DirectRelations.Any(r => r.def == PawnRelationDefOf.Fiance && !r.otherPawn.Dead)) return 0.75f;
            return LovePartnerRelationUtility.ExistingLovePartner(p, false) != null ? 0.4f : 0f;
        }
    }

    /// <summary>Have a child (Biotech).</summary>
    public class AspirationWorker_Child : AspirationWorker
    {
        private static int Children(Pawn p) => p.relations?.Children.Count(c => !c.Dead) ?? 0;

        /// <summary>Not for someone whose faith forbids lovin altogether (Wishes/Beliefs.cs).</summary>
        public override bool CanHave(Pawn p) => ModsConfig.BiotechActive && p.ageTracker != null && Flavor.HumanAge(p) < 45f && !Beliefs.Forbids(p, Belief.NoLovin);

        public override bool Init(Aspiration a)
        {
            a.baseline = Children(a.pawn);
            a.target = a.baseline + 1;
            return true;
        }

        public override float Progress(Aspiration a) => Children(a.pawn) >= a.target ? 1f : 0f;
    }

    /// <summary>Have this many real friends.</summary>
    public class AspirationWorker_Friends : AspirationWorker
    {
        private static int Count(Pawn p) => CouncilGameComponent.Instance?.social.ties.Count(t => t.kind == TieKind.Friends && t.announced && t.strength >= 45f && t.Involves(p)) ?? 0;

        public override bool CanHave(Pawn p) => ColonyCouncilMod.Settings.socialWeb && Count(p) < def.amount;

        public override bool StillPossible(Aspiration a) => ColonyCouncilMod.Settings.socialWeb;

        public override bool Init(Aspiration a)
        {
            a.target = def.amount;
            return true;
        }

        public override float Progress(Aspiration a) => Count(a.pawn) / Mathf.Max(1f, a.target);

        public override string ProgressText(Aspiration a) => "CC_Asp_CountProgress".Translate(Count(a.pawn), a.target.ToString("0"));
    }

    /// <summary>Something counted by the mod: graduating a student, making peace with a rival, a dream that came true.</summary>
    public class AspirationWorker_Counter : AspirationWorker
    {
        public override bool CanHave(Pawn p)
        {
            var comp = CouncilGameComponent.Instance;
            if (comp == null) return false;
            switch (def.counter)
            {
                case "peace": return comp.social.ties.Any(t => t.kind == TieKind.Rivals && t.announced && t.Involves(p));
                case "graduated": return ColonyCouncilMod.Settings.socialWeb && p.skills != null && p.skills.skills.Any(s => s.Level >= 10 && People.Passionate(s));
                case "omen": return ColonyCouncilMod.Settings.dreams && ColonyCouncilMod.Settings.dreamOmens;
                case "avenged": return ColonyCouncilMod.Settings.vendettas && comp.vendettas.Of(p).Any();
                // Their own nemesis, or a beast they swore to bring down for someone it killed or maimed (Beasts/BeastNemeses.cs).
                case "nemesis": return ColonyCouncilMod.Settings.nemeses && (comp.nemeses.Of(p).Any(n => !n.ended) || BeastNemeses.Sworn(p));
                case "stranger": return ColonyCouncilMod.Settings.strangers;
                case "pitched": return ColonyCouncilMod.Settings.enableAmbitions && !p.DevelopmentalStage.Juvenile();
                default: return true;
            }
        }

        public override bool Init(Aspiration a)
        {
            a.baseline = CouncilGameComponent.Instance.aspirations.Count(a.pawn, def.counter);
            a.target = a.baseline + def.amount;
            return true;
        }

        public override float Progress(Aspiration a) => (CouncilGameComponent.Instance.aspirations.Count(a.pawn, def.counter) - a.baseline) / Mathf.Max(1f, a.target - a.baseline);

        /// <summary>Peace needs a rival still here; vengeance an open vendetta; the rest their feature switched on.</summary>
        public override bool StillPossible(Aspiration a) => Progress(a) >= 1f || CanHave(a.pawn);
    }

    /// <summary>Hold a council office (one in particular, or any).</summary>
    public class AspirationWorker_Office : AspirationWorker
    {
        public override bool CanHave(Pawn p) => ColonyCouncilMod.Settings.offices && !p.DevelopmentalStage.Juvenile() && OfficeTracker.HeldBy(p) == null;

        public override bool StillPossible(Aspiration a) => ColonyCouncilMod.Settings.offices;

        public override float Progress(Aspiration a)
        {
            var held = OfficeTracker.HeldBy(a.pawn);
            return held != null && (def.office == null || held == def.office) ? 1f : 0f;
        }
    }

    /// <summary>A bedroom of their own at least this impressive.</summary>
    public class AspirationWorker_Room : AspirationWorker
    {
        private static float Impressiveness(Pawn p)
        {
            var bed = p.ownership?.OwnedBed;
            if (bed == null || !bed.Spawned) return 0f;
            var room = bed.GetRoom();
            if (room == null || room.PsychologicallyOutdoors || room.Role != RoomRoleDefOf.Bedroom) return 0f;
            return room.GetStat(RoomStatDefOf.Impressiveness);
        }

        public override bool CanHave(Pawn p) => Impressiveness(p) < def.amount;

        public override bool Init(Aspiration a)
        {
            a.target = def.amount;
            return true;
        }

        public override float Progress(Aspiration a) => Impressiveness(a.pawn) / Mathf.Max(1f, a.target);

        public override string ProgressText(Aspiration a) => "CC_Asp_RoomProgress".Translate(Impressiveness(a.pawn).ToString("0"), a.target.ToString("0"));
    }

    /// <summary>Earn a name (an epithet).</summary>
    public class AspirationWorker_Epithet : AspirationWorker
    {
        private static bool Named(Pawn p) => CouncilGameComponent.Instance?.epithets.Of(p).Any() ?? false;

        public override bool CanHave(Pawn p) => ColonyCouncilMod.Settings.epithets && !Named(p);

        public override bool StillPossible(Aspiration a) => ColonyCouncilMod.Settings.epithets;

        public override float Progress(Aspiration a) => Named(a.pawn) ? 1f : 0f;
    }

    /// <summary>See this many more years with the colony.</summary>
    public class AspirationWorker_Years : AspirationWorker
    {
        private static float Years(Pawn p) => (p.records?.GetValue(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0f) / GenDate.TicksPerYear;

        public override bool Init(Aspiration a)
        {
            a.baseline = Years(a.pawn);
            a.target = Mathf.Floor(a.baseline) + def.amount;
            return true;
        }

        public override float Progress(Aspiration a) => (Years(a.pawn) - a.baseline) / Mathf.Max(0.1f, a.target - a.baseline);

        public override string ProgressText(Aspiration a) => "CC_Asp_YearsProgress".Translate(Years(a.pawn).ToString("0.#"), a.target.ToString("0"));
    }

    /// <summary>See the colony grow to this many people.</summary>
    public class AspirationWorker_ColonySize : AspirationWorker
    {
        private static int Size() => PawnsFinder.AllMaps_FreeColonists.Count(p => !p.IsQuestLodger());

        public override bool CanHave(Pawn p) => Size() < def.amount;

        public override bool Init(Aspiration a)
        {
            a.target = Mathf.Max(def.amount, Size() + 3);
            return true;
        }

        public override float Progress(Aspiration a) => Size() / Mathf.Max(1f, a.target);

        public override string ProgressText(Aspiration a) => "CC_Asp_CountProgress".Translate(Size(), a.target.ToString("0"));
    }

    // ---------------- Tracker ----------------

    public class AspirationTracker : IExposable
    {
        public List<Aspiration> all = new List<Aspiration>();
        private Dictionary<string, int> counters = new Dictionary<string, int>();

        private static CouncilSettings S => ColonyCouncilMod.Settings;

        /// <summary>When things that can spark a goal last happened to each colonist: "ThingID|battle" and so on.</summary>
        private Dictionary<string, int> events = new Dictionary<string, int>();
        /// <summary>Who inspired the latest "fulfilled" spark for each colonist and goal.</summary>
        private Dictionary<string, string> inspiredBy = new Dictionary<string, string>();

        /// <summary>Dev mode: sets them on this goal now (LifeVariety/LifeVarietyDebug.cs), as a spark would.</summary>
        internal Aspiration DebugBegin(CouncilGameComponent comp, Pawn p, AspirationDef def, string spark) => Begin(comp, p, def, spark, null);

        /// <summary>Their life goal under way, or null. Asked by the "within reach" mood for every colonist, so a plain loop.</summary>
        public Aspiration Active(Pawn p)
        {
            if (p == null) return null;
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                if (a.pawn == p && !a.done) return a;
            }
            return null;
        }

        /// <summary>
        /// A goal they came with (a scenario's: Scenarios/ScenarioParts.cs): set now, if they have none yet, could want it
        /// (their beliefs, whatever it needs; their age too, unless <paramref name="anyAge"/>: the carers of an orphanage
        /// want to see their children grown long before they're old) and it can start. Returns it, or null.
        /// </summary>
        public Aspiration GiveFromStart(CouncilGameComponent comp, Pawn p, AspirationDef def, bool anyAge = false)
        {
            if (!S.aspirations || comp == null || def == null || !Eligible(p) || Active(p) != null) return null;
            if (def.AgainstBeliefsOf(p) || (!anyAge && !OldEnough(def, p)) || !SafeCanHave(def, p)) return null;
            return Begin(comp, p, def, null, null);
        }

        /// <summary>
        /// The year's first supper (A27, ColonyLife/FirstSupper.cs): someone with no life goal may choose one there and then,
        /// from what fits them now, as they would in their own time (a goal something just sparked weighs more), and says it
        /// at the table (spark "supper"). Returns it, or null when nothing fits them or they already have one.
        /// </summary>
        public Aspiration ChooseAtSupper(CouncilGameComponent comp, Pawn p)
        {
            if (!S.aspirations || comp == null || !Eligible(p) || Active(p) != null) return null;
            var options = Options(p);
            if (options.Count == 0) return null;
            var pick = options.RandomElementByWeight(o => o.weight * (o.spark != null ? 3f * GoalMath.SparkPull(o.spark) : 1f));
            return Begin(comp, p, pick.def, GoalMath.SupperSpark, null);
        }

        /// <summary>Something happened that might give them a goal (battle, downed, loss, birth, omen).</summary>
        public void Notify_Event(Pawn p, string key)
        {
            if (p == null || key == null) return;
            events[p.ThingID + "|" + key] = Find.TickManager.TicksGame;
        }

        private bool Recent(Pawn p, string key, float days) =>
            events.TryGetValue(p.ThingID + "|" + key, out int t) && Find.TickManager.TicksGame - t < days * GenDate.TicksPerDay;

        /// <summary>Something that might give them a goal (battle, downed...) last happened to them at or after this tick.</summary>
        public bool HappenedSince(Pawn p, string key, int tick) =>
            p != null && key != null && events.TryGetValue(p.ThingID + "|" + key, out int t) && t >= tick;

        /// <summary>When something that might give them a goal last happened to them (a tick), or -1 (kept a month).</summary>
        public int When(Pawn p, string key) => p != null && key != null && events.TryGetValue(p.ThingID + "|" + key, out int t) ? t : -1;

        /// <summary>
        /// The spark of this goal that has happened to them lately, or null: a big one first (a brush with death, a loss),
        /// then the one that pulls most (GoalMath), then the first in the goal's list. A fight sparks no goal someone else at
        /// home took up after a fight and is still at (<paramref name="othersAfterAFight"/>, GoalMath.FightMaySpark).
        /// </summary>
        private string Sparked(AspirationDef d, Pawn p, int othersAfterAFight)
        {
            if (d.sparks.NullOrEmpty()) return null;
            string best = null;
            float bestPull = 0f;
            foreach (var spark in d.sparks)
            {
                if (!GoalMath.FightMaySpark(spark, othersAfterAFight)) continue;
                bool now;
                if (spark.StartsWith("thought:"))
                {
                    string name = spark.Substring(8);
                    int window = (int)(d.sparkDays * GenDate.TicksPerDay);
                    var memories = p.needs?.mood?.thoughts?.memories?.Memories;
                    now = memories != null && memories.Any(m => m.def != null && m.def.defName == name && m.age <= window);
                }
                else if (spark == "fulfilled") now = Recent(p, "fulfilled:" + d.defName, d.sparkDays);
                // A hurt from everyday life (a fall at the dig, a burn, a crush, an ailment: the harm service's book), and a
                // war among the neighbours running now (AspirationWorkers_People4.cs).
                else if (spark == GoalSparks.Hurt) now = GoalSparks.HurtLately(p, d.sparkDays);
                else if (spark == GoalSparks.War) now = GoalSparks.WarNear();
                else now = Recent(p, spark, d.sparkDays);
                if (!now) continue;
                float pull = GoalMath.Big(spark) ? 2f : GoalMath.SparkPull(spark);
                if (best == null || pull > bestPull)
                {
                    best = spark;
                    bestPull = pull;
                }
            }
            return best;
        }

        public IEnumerable<Aspiration> Fulfilled(Pawn p) => all.Where(a => a.pawn == p && a.done);

        public int Count(Pawn p, string key) => p != null && key != null && counters.TryGetValue(p.ThingID + "|" + key, out int n) ? n : 0;

        /// <summary>Something a life goal might count happened to them.</summary>
        public void Notify(Pawn p, string key)
        {
            if (p == null || key == null) return;
            string k = p.ThingID + "|" + key;
            counters[k] = (counters.TryGetValue(k, out int n) ? n : 0) + 1;
        }

        private static bool Eligible(Pawn p) => People.HasInnerLife(p) && p.IsColonist && !p.IsQuestLodger() && p.RaceProps.Humanlike && !p.DevelopmentalStage.Baby() && !p.IsSlave;

        public void Daily(CouncilGameComponent comp)
        {
            // The dead and the departed.
            foreach (var a in all.Where(a => !a.done && (a.pawn == null || a.pawn.Dead || !a.pawn.IsColonist)).ToList())
            {
                all.Remove(a);
                if (a.pawn != null && a.pawn.Dead && a.def != null && S.aspirations) Mourn(comp, a);
            }
            all.RemoveAll(a => a.def == null || (a.done && (a.pawn == null || a.pawn.Discarded || (a.pawn.Dead && Find.TickManager.TicksGame - a.doneTick > GenDate.TicksPerYear * 3))));
            // Someone the game has let go of for good won't have a eulogy any more.
            if (lastMourned.Count > 0) lastMourned.RemoveAll(kv => kv.Key == null || kv.Key.Discarded);
            if (!S.aspirations) return;

            foreach (var p in PawnsFinder.AllMaps_FreeColonists.ToList().Where(Eligible).ToList())
            {
                var a = Active(p);
                if (a == null)
                {
                    TryChoose(comp, p);
                    continue;
                }
                try
                {
                    if (TryGrowUp(comp, p, a)) continue;
                    if (TryChangeOfHeart(comp, p, a)) continue;
                    a.def.Worker.Daily(a);
                    if (a.def.Worker.Done(a)) Fulfil(comp, a);
                    // Impossible now, or years without getting there: they let it go and may find another.
                    else if (!a.def.Worker.StillPossible(a) || Find.TickManager.TicksGame - a.startedTick > GenDate.TicksPerYear * 4)
                    {
                        all.Remove(a);
                        comp.journals.Write(p, "Council_Journal_GoalLost", null, a.Goal.Named("GOAL"));
                        // Some goals cost something to give up (a love never found, a friend for life never made).
                        if (a.def.lostThought != null)
                            using (Causes.Push("CC_Cause_GoalGivenUp".Translate(p.LabelShort, a.Goal).Resolve()))
                                CouncilGameComponent.GiveThought(p, a.def.lostThought);
                    }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("life goal " + a.def.defName, e);
                }
            }
        }

        private void TryChoose(CouncilGameComponent comp, Pawn p)
        {
            int inColony = p.records?.GetAsInt(RecordDefOf.TimeAsColonistOrColonyAnimal) ?? 0;
            if (inColony < GenDate.TicksPerDay * 3) return;
            var last = all.Where(x => x.pawn == p && x.done).OrderByDescending(x => x.doneTick).FirstOrDefault();
            if (last != null && Find.TickManager.TicksGame - last.doneTick < GenDate.TicksPerDay * 20) return;
            var options = Options(p);
            if (options.Count == 0) return;
            // Something just happened that points somewhere: they're likely to decide now, the likelier the stronger it
            // pulls (a fight a little less than the rest of life, GoalMath.SparkPull). Otherwise, in their own time.
            var sparked = options.Where(o => o.spark != null).ToList();
            // Someone with Vanilla Aspirations Expanded's aims of their own takes up Rimfolk's a third less often (A17,
            // ColonyLife/ModAims.cs), so nobody chases six at once.
            float mod = GoalMath.ModAimsFactor(ModAims.HasAims(p));
            if (sparked.Count > 0 && Rand.Chance(GoalMath.SparkedChooseChance * mod * sparked.Max(o => GoalMath.SparkPull(o.spark))))
            {
                var pick = sparked.RandomElementByWeight(o => o.weight * GoalMath.SparkPull(o.spark));
                Begin(comp, p, pick.def, pick.spark, null);
                return;
            }
            if (!Rand.Chance(0.2f * mod)) return;
            var any = options.RandomElementByWeight(o => o.weight * (o.spark != null ? 6f * GoalMath.SparkPull(o.spark) : 1f));
            Begin(comp, p, any.def, any.spark, null);
        }

        private List<(AspirationDef def, string spark, float weight)> Options(Pawn p)
        {
            var done = new HashSet<AspirationDef>(Fulfilled(p).Select(x => x.def));
            var result = new List<(AspirationDef, string, float)>();
            // The goals others of their colony hold now: one already held weighs less (GoalMath.Shared), and one taken up
            // after a fight is sparked by no other fight while they're at it (GoalMath.FightMaySpark), so five people don't
            // all set out to bring down ten mechanoids.
            var home = ColonyState.Of(p);
            var held = new Dictionary<AspirationDef, int>();
            var afterAFight = new Dictionary<AspirationDef, int>();
            foreach (var a in all)
                if (!a.done && a.def != null && a.pawn != p && a.pawn != null && !a.pawn.Dead && ColonyState.Of(a.pawn) == home)
                {
                    held[a.def] = (held.TryGetValue(a.def, out int n) ? n : 0) + 1;
                    if (GoalMath.FightSpark(a.spark)) afterAFight[a.def] = (afterAFight.TryGetValue(a.def, out int f) ? f : 0) + 1;
                }
            foreach (var d in DefDatabase<AspirationDef>.AllDefsListForReading)
            {
                // A retired goal (weight 0, kept loadable for old saves: one already held goes on) is never chosen.
                if (d.weight <= 0f || done.Contains(d) || !DilemmaRole.Fits(d.who, p, d.children) || !OldEnough(d, p) || d.AgainstBeliefsOf(p) || !SafeCanHave(d, p)) continue;
                // The heart's need they lack most makes the goals that answer it a little likelier (Heart/).
                result.Add((d, Sparked(d, p, afterAFight.TryGetValue(d, out int fought) ? fought : 0), d.weight * (d.who?.passion != null || d.who?.anyTrait != null ? 2f : 1f) * Heart.GoalFactor(p, d)
                                              * (d.Worker is AspirationWorker_Spouse ? AspirationWorker_Spouse.FaithFactor(p) : 1f)
                                              * GoalMath.Shared(held.TryGetValue(d, out int others) ? others : 0)));
            }
            return result;
        }

        /// <summary>Sets their heart on it: journal line (tagged by what sparked it), a message, the chronicle.</summary>
        private Aspiration Begin(CouncilGameComponent comp, Pawn p, AspirationDef def, string spark, string inheritedFrom, string sparkName = null)
        {
            var a = new Aspiration { def = def, pawn = p, startedTick = Find.TickManager.TicksGame, spark = spark };
            if (!def.Worker.Init(a)) return null;
            if (inheritedFrom != null)
            {
                a.inherited = true;
                a.sparkName = inheritedFrom;
            }
            else if (sparkName != null) a.sparkName = sparkName;
            else if (spark == "fulfilled" && inspiredBy.TryGetValue(p.ThingID + "|" + def.defName, out string by)) a.sparkName = by;
            all.Add(a);
            var tags = new List<string>();
            if (spark != null)
            {
                tags.Add("sparked");
                tags.Add("spark:" + (spark.StartsWith("thought:") ? spark.Substring(8) : spark));
            }
            if (inheritedFrom != null) tags.Add("inherited");
            string line = Line(def.chosen, p, a, tags);
            if (!line.NullOrEmpty()) comp.journals.WriteText(p, line);
            string why = a.SparkText;
            string text = "CC_Asp_Chosen".Translate(p.Named("PAWN"), a.Goal.Named("GOAL")).Resolve() + (why.NullOrEmpty() ? "" : " (" + why + ")");
            ColonyCouncil.News.Post(text + (line.NullOrEmpty() ? "" : " \"" + line + "\""), p, NewsKind.People, MessageTypeDefOf.SilentInput, spark != null || inheritedFrom != null ? Importance.Notable : Importance.Flavor);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Life, text, p));
            return a;
        }

        /// <summary>
        /// A goal that grows up with them (<see cref="AspirationDef.growsInto"/>): once they are grown, the child's (or the
        /// youngster's) goal becomes the grown-up one, if they could want it; otherwise they have outgrown it.
        /// </summary>
        private bool TryGrowUp(CouncilGameComponent comp, Pawn p, Aspiration a)
        {
            var next = a.def.growsInto;
            if (next == null || !GrownOutOf(a.def, p)) return false;
            string old = a.Goal;
            all.Remove(a);
            Aspiration b = null;
            if (!Fulfilled(p).Any(x => x.def == next) && OldEnough(next, p) && !next.AgainstBeliefsOf(p) && SafeCanHave(next, p)) b = Begin(comp, p, next, "grewup", null, old);
            if (b == null) comp.journals.Write(p, "Council_Journal_GoalOutgrown", null, old.Named("OLDGOAL"));
            else comp.journals.Write(p, "Council_Journal_GoalGrewUp", null, old.Named("OLDGOAL"), b.Goal.Named("GOAL"));
            return true;
        }

        /// <summary>Old enough now for a goal that grows up with them: no longer a child, or the goal's own age.</summary>
        public static bool GrownOutOf(AspirationDef d, Pawn p) =>
            d != null && p != null && (d.grownAge > 0f ? Flavor.HumanAge(p) >= d.grownAge : !p.DevelopmentalStage.Juvenile());

        /// <summary>
        /// Something big happened (a brush with death, someone close lost) and points to a different goal than the one
        /// they've had for a few weeks and barely started: sometimes they change their mind, once (GoalMath.MayChangeHeart).
        /// A fight on its own never does.
        /// </summary>
        private bool TryChangeOfHeart(CouncilGameComponent comp, Pawn p, Aspiration a)
        {
            float days = (Find.TickManager.TicksGame - a.startedTick) / (float)GenDate.TicksPerDay;
            if (a.inherited || a.turned || days < GoalMath.HoldsDays || a.Progress >= GoalMath.SettledAt) return false;
            var sparked = Options(p).Where(o => o.spark != null && o.def != a.def && GoalMath.MayChangeHeart(days, a.Progress, a.inherited, a.turned, o.spark)).ToList();
            if (sparked.Count == 0 || !Rand.Chance(GoalMath.ChangeChance)) return false;
            var pick = sparked.RandomElementByWeight(o => o.weight);
            string old = a.Goal;
            all.Remove(a);
            var b = Begin(comp, p, pick.def, pick.spark, null);
            if (b == null)
            {
                all.Add(a);
                return false;
            }
            b.turned = true;
            // Tagged by what changed it ([loss] or [downed], the only sparks big enough), so the entry can say so.
            comp.journals.WriteTagged(p, "Council_Journal_GoalChanged", new[] { pick.spark }, null, old.Named("OLDGOAL"), b.Goal.Named("GOAL"));
            return true;
        }

        private static bool OldEnough(AspirationDef d, Pawn p) => d.minAge <= 0f || Flavor.HumanAge(p) >= d.minAge;

        private static bool SafeCanHave(AspirationDef d, Pawn p)
        {
            try
            {
                return d.Worker.CanHave(p);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("life goal " + d.defName, e);
                return false;
            }
        }

        private static string Line(ToneLines lines, Pawn p, Aspiration a, List<string> extraTags = null)
        {
            if (lines == null || !lines.Any) return null;
            var tags = Flavor.TagsFor(p);
            if (extraTags != null) foreach (var t in extraTags) tags.Add(t);
            string raw = lines.Pick(ToneUtility.ToneFor(p), tags, p);
            return raw.NullOrEmpty() ? null : a.def.InAge(raw).Formatted(p.Named("PAWN"), a.Goal.Named("GOAL"), (a.skill?.label ?? "").Named("SKILL"), (a.sparkName ?? "").Named("NAME")).Resolve();
        }

        private void Fulfil(CouncilGameComponent comp, Aspiration a)
        {
            using var _cause = Causes.Push("CC_Cause_GoalReached".Translate(a.pawn?.LabelShort ?? "?", a.Goal).Resolve());
            var p = a.pawn;
            a.done = true;
            a.doneTick = Find.TickManager.TicksGame;
            string quote = Line(a.def.achieved, p, a);
            string text = (a.inherited ? "CC_Asp_FulfilledFor" : "CC_Asp_FulfilledText").Translate(p.Named("PAWN"), a.Goal.Named("GOAL"), (a.sparkName ?? "").Named("NAME")).Resolve();
            if (!quote.NullOrEmpty()) text += "\n\n\"" + quote + "\"";
            // What it leaves behind: a toast, an inspiration that fits, a mark on the skill, a lesson, a title (GoalRewards).
            var rewards = GoalRewards.Reached(comp, a);
            if (rewards.Count > 0) text += "\n\n" + string.Join(" ", rewards);
            Tell.Letter(NewsKind.People, Importance.Notable, null, "CC_Asp_FulfilledLabel".Translate(p.LabelShort), text, LetterDefOf.PositiveEvent, p);
            if (!quote.NullOrEmpty()) comp.journals.WriteText(p, quote);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Life, "CC_Asp_FulfilledText".Translate(p.Named("PAWN"), a.Goal.Named("GOAL")).Resolve(), p));
            comp.annals.Notify_Aspiration(p, a.Goal);
            CouncilGameComponent.GiveThought(p, CouncilDefOf.Council_Asp_Fulfilled);
            // A turning point read by their nature (A22, LifeVariety/LifeMarksDeeds.cs).
            LifeMarks.GoalReached(p, a.Goal);
            comp.standings.Change(p, 10f, "CC_Log_Aspiration".Translate(a.Goal));
            // The people who love them are glad (they hear the news, wherever they are).
            foreach (var f in PawnsFinder.AllMaps_FreeColonists.ToList().Where(f => f != p && f.relations != null && (f.relations.OpinionOf(p) >= 40 || comp.social.Warmth(f, p) >= 40f)))
            {
                CouncilGameComponent.GiveThought(f, CouncilDefOf.Council_HappyForThem, p);
                // Hearing about it from them, face to face, can make someone want it too: when the two are next together,
                // within two days (Together).
                var friend = f;
                string goal = a.Goal, defName = a.def.defName;
                Together.When("goalspark|" + p.thingIDNumber + "|" + friend.thingIDNumber, friend, p, () =>
                {
                    Notify_Event(friend, "fulfilled:" + defName);
                    inspiredBy[friend.ThingID + "|" + defName] = p.LabelShort;
                    // Told in the voice of the one who reached it ({PAWN} in the pool); the keyed line names them OTHER.
                    string told = Interplay.Line("Council_Pool_Together_GoalShared", p, null, friend.Named("OTHER"), goal.Named("GOAL"))
                                  ?? "CC_Together_GoalShared".Translate(friend.Named("PAWN"), p.Named("OTHER"), goal.Named("GOAL")).Resolve();
                    SocialLog.Add(p, friend, told);
                }, 48f);
            }
        }

        /// <summary>They died before they got there: the chronicle says so, and their friends write about it.</summary>
        private void Mourn(CouncilGameComponent comp, Aspiration a)
        {
            var p = a.pawn;
            string text = "CC_Asp_DiedBefore".Translate(p.Named("PAWN"), a.Goal.Named("GOAL")).Resolve();
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Life, text, null));
            // A last wish left undone weighs on those who loved them (a memory, a small one beside the grief itself).
            // apart: a memory of someone dead, felt wherever the friend is.
            var unmet = a.def.lastWish ? DefDatabase<ThoughtDef>.GetNamedSilentFail("Council_Asp_LastWishUnmet") : null;
            foreach (var f in PawnsFinder.AllMaps_FreeColonists.ToList().Where(f => f != p && f.relations != null && (f.relations.OpinionOf(p) >= 30 || comp.social.Warmth(f, p) >= 35f)).Take(4))
            {
                comp.journals.Write(f, a.def.lastWish ? "Council_Journal_LastWishUnmet" : "Council_Journal_DiedDreaming", null, p.Named("OTHER"), a.Goal.Named("GOAL"));
                if (unmet != null)
                    using (Causes.Push("CC_Cause_LastWish".Translate(p.LabelShort, a.Goal).Resolve()))
                        CouncilGameComponent.GiveThought(f, unmet, p);
            }
            lastMourned[p] = a.Goal;
            // Someone who loved them may take it up and finish it for them.
            var heir = PawnsFinder.AllMaps_FreeColonists.Where(Eligible)
                .Where(f => f != p && f.relations != null && !f.DevelopmentalStage.Juvenile() && (f.relations.OpinionOf(p) >= 50 || comp.social.Warmth(f, p) >= 50f))
                .Where(f => Active(f) == null || (Active(f).Progress < 0.35f && !Active(f).inherited))
                // Anyone may finish a last wish for the old one who made it, whatever their own age.
                .Where(f => (a.def.lastWish || (DilemmaRole.Fits(a.def.who, f, a.def.children) && OldEnough(a.def, f))) && !a.def.AgainstBeliefsOf(f) && SafeCanHave(a.def, f) && !Fulfilled(f).Any(x => x.def == a.def))
                .OrderByDescending(f => f.relations.OpinionOf(p) + comp.social.Warmth(f, p)).FirstOrDefault();
            // A last wish is likelier to be taken up.
            if (heir == null || !Rand.Chance(a.def.lastWish ? 0.8f : 0.5f)) return;
            var old = Active(heir);
            if (old != null) all.Remove(old);
            if (Begin(comp, heir, a.def, null, p.LabelShort) != null) comp.journals.Write(heir, "Council_Journal_GoalInherited", null, p.Named("OTHER"), a.Goal.Named("GOAL"));
            else if (old != null) all.Add(old);
        }

        /// <summary>The goal someone died before reaching, for their eulogy.</summary>
        [Unsaved] public Dictionary<Pawn, string> lastMourned = new Dictionary<Pawn, string>();

        public void ExposeData()
        {
            Scribe_Collections.Look(ref all, "all", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                CouncilGameComponent.PruneByPawn(counters);
                CouncilGameComponent.PruneByPawn(inspiredBy);
                // Sparks only look back a few days; a month is plenty.
                int now = Find.TickManager.TicksGame;
                foreach (var k in events.Where(e => now - e.Value > GenDate.TicksPerDay * 30).Select(e => e.Key).ToList()) events.Remove(k);
            }
            Scribe_Collections.Look(ref counters, "counters", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref events, "events", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref inspiredBy, "inspiredBy", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (all == null) all = new List<Aspiration>();
                all.RemoveAll(a => a == null || a.def == null || a.pawn == null);
                if (counters == null) counters = new Dictionary<string, int>();
                if (events == null) events = new Dictionary<string, int>();
                if (inspiredBy == null) inspiredBy = new Dictionary<string, string>();
            }
        }
    }

    /// <summary>"Within reach": a small lift while a life goal is nearly done.</summary>
    public class ThoughtWorker_GoalInReach : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            var a = CouncilGameComponent.Instance?.aspirations.Active(p);
            if (a == null || !ColonyCouncilMod.Settings.aspirations || !ColonyCouncilMod.Settings.MoodEffects) return ThoughtState.Inactive;
            return a.Progress >= 0.75f ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
        }
    }
}
