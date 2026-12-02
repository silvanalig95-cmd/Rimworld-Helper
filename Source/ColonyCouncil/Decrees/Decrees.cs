using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    public enum DecreeReaction
    {
        Hate,
        Dislike,
        Neutral,
        Like,
        Love
    }

    /// <summary>Moments when a colonist may petition the council for a decree.</summary>
    public enum DecreeMoment
    {
        FoodLow,
        RecentThreat,
        Grief,
        ColonyHappy,
        ColonyMiserable,
        Spoiled,
        Dirty,
        Prisoners,
        Autumn,
        /// <summary>The colony is worn down: average strain 40 or more (Heart/).</summary>
        Strained,
        /// <summary>Someone is ill (see <see cref="LifeChecks.Illness"/>).</summary>
        Illness,
        Winter,
        /// <summary>Someone joined the colony in the last ten days.</summary>
        Newcomer,
        /// <summary>Good times: food for twenty days or more and the colony in a good mood.</summary>
        Plenty,
        /// <summary>The world event the decree is for is running (its <see cref="DecreeDef.situationKinds"/>).</summary>
        Situation,
        /// <summary>Many are hurt: two colonists or more, and at least a third of them, with wounds still healing (<see cref="LifeChecks.HurtFrom"/>).</summary>
        Wounded,
        /// <summary>Power short: the colony's batteries under a third full (<see cref="YearFourMath.PowerShort"/>).</summary>
        PowerShort,
        /// <summary>Someone here fewer than twenty days stands outside every group (a welcome for newcomers, CouncilLife/).</summary>
        Outsider
    }

    /// <summary>Who feels how about a decree: by trait (and degree), by passion for a skill, or by being unable to fight.</summary>
    public class DecreeReactionRule
    {
        // trait and passion are def references resolved when the XML loads: vanilla traits and skills only. A mod's
        // trait or skill here breaks the decree when that mod is missing; match those by name (a string field) instead.
        public TraitDef trait;
        /// <summary>Trait degree to match; leave out to match any degree.</summary>
        public int degree = int.MinValue;
        public SkillDef passion;
        public bool nonViolent;
        /// <summary>Someone who lost a friend or family member lately.</summary>
        public bool grieving;
        /// <summary>Someone hurt or ill and still healing (<see cref="LifeChecks.Healing"/>).</summary>
        public bool healing;
        /// <summary>
        /// Who they are, by name (see PeopleTags): "devout", "meme:NaturePrimacy", "trait:VTE_Workaholic". The way to
        /// name a mod's trait or a faith's meme: it simply never matches when that mod or DLC is missing.
        /// </summary>
        public string tags;
        /// <summary>Of the colony's own faith (Ideology), or of another one.</summary>
        public bool sameFaith;
        public bool otherFaith;
        /// <summary>
        /// Of the faith a "one faith for the colony" decree names, or of another one (Decrees/DecreeFaith.cs). Unlike the
        /// rest, these narrow the rule: with tags or beliefs as well, both must hold; on their own, they are the rule.
        /// </summary>
        public bool decreeFaith;
        public bool notDecreeFaith;
        /// <summary>Their faith frowns on being preached to (Faiths.DislikesPreaching).</summary>
        public bool dislikesPreaching;
        /// <summary>Whose faith, traits or habits rule out any of these (Wishes/Beliefs.cs): NoViolence, NoRecreation, NoReligion.</summary>
        public List<Belief> beliefs;
        public DecreeReaction reaction = DecreeReaction.Neutral;

        [Unsaved] private ulong beliefMask;
        [Unsaved] private bool beliefMaskSet;

        public bool Matches(Pawn p)
        {
            if (decreeFaith && !DecreeFaith.Believer(p)) return false;
            if (notDecreeFaith && !DecreeFaith.Outsider(p)) return false;
            if (dislikesPreaching && !Faiths.DislikesPreaching(p)) return false;
            if (!beliefs.NullOrEmpty())
            {
                if (!beliefMaskSet)
                {
                    beliefMask = BeliefMath.Mask(beliefs);
                    beliefMaskSet = true;
                }
                return Beliefs.ForbidsAny(p, beliefMask);
            }
            if (trait != null)
            {
                var traits = p.story?.traits;
                if (traits == null || !traits.HasTrait(trait)) return false;
                if (degree != int.MinValue && traits.DegreeOfTrait(trait) != degree) return false;
                return true;
            }
            if (passion != null)
            {
                var s = p.skills?.GetSkill(passion);
                return s != null && !s.TotallyDisabled && People.Passionate(s);
            }
            if (nonViolent) return p.WorkTagIsDisabled(WorkTags.Violent);
            if (grieving) return Flavor.IsGrieving(p);
            if (healing) return LifeChecks.Healing(p);
            if (!tags.NullOrEmpty()) return PeopleTags.Matches(p, tags);
            if (sameFaith) return DecreeWork.Believer(p);
            if (otherFaith) return DecreeWork.OtherFaith(p);
            return decreeFaith || notDecreeFaith || dislikesPreaching;
        }
    }

    /// <summary>
    /// A policy the council can put in force for a few days: trade the colony's good mood for work, food,
    /// training or learning (or the reverse). Each colonist reacts according to their nature.
    /// </summary>
    public class DecreeDef : Def
    {
        private static Dictionary<ThoughtDef, DecreeDef> byThought;

        /// <summary>The decree whose mood this is (the first, if two share one), or null. Looked up once per game session, not per mood.</summary>
        public static DecreeDef ForThought(ThoughtDef thought)
        {
            if (thought == null) return null;
            if (byThought == null)
            {
                var map = new Dictionary<ThoughtDef, DecreeDef>();
                foreach (var d in DefDatabase<DecreeDef>.AllDefsListForReading)
                    if (d.thought != null && !map.ContainsKey(d.thought))
                        map[d.thought] = d;
                byThought = map;
            }
            return byThought.TryGetValue(thought, out var found) ? found : null;
        }

        public float durationDays = 5f;
        public float cooldownDays = 7f;
        /// <summary>Applied to every free colonist while the decree holds.</summary>
        public HediffDef hediff;
        /// <summary>Situational thought; its stages are used as Hate, Dislike, Like, Love.</summary>
        public ThoughtDef thought;
        public DecreeReaction defaultReaction = DecreeReaction.Dislike;
        /// <summary>First match wins.</summary>
        public List<DecreeReactionRule> reactions = new List<DecreeReactionRule>();
        /// <summary>One line per effect, for the decrees tab.</summary>
        [MustTranslate] public List<string> effects = new List<string>();
        /// <summary>No new wishes while it holds.</summary>
        public bool suspendsWishes;
        /// <summary>Change to everyone's standards per day (austerity lowers them, festivals raise them).</summary>
        public float standardsPerDay;
        /// <summary>Hourly skill practice for everyone who can (drills, lessons).</summary>
        public List<SkillDef> practiceSkills;
        public float practiceXpPerHour;
        public bool practiceNeedsViolence;
        /// <summary>
        /// What it can bring on the body while it holds (Harm/): the drills' evening bouts, the militia's muster, a work
        /// injury on a long day. Named on its card and in its letter (Harm.DecreeLine).
        /// </summary>
        public DecreeHurt hurts;
        /// <summary>A work decree's tired hands: the work it drives (Field, Heavy...); none named, any work (long hours).</summary>
        public List<WorkHurtKind> hurtsAt;

        [Unsaved] private WorkHurtKind[] hurtsAtArray;

        /// <summary><see cref="hurtsAt"/> as an array, made once.</summary>
        public WorkHurtKind[] HurtsAt => hurtsAtArray ??= hurtsAt?.ToArray() ?? new WorkHurtKind[0];
        /// <summary>Only when someone in the colony is grieving (a day of mourning).</summary>
        public bool needsGrief;
        /// <summary>Fraction of grief memories' duration that passes each day the decree holds.</summary>
        public float griefFadePerDay;
        public ToneLines support = new ToneLines();
        public ToneLines oppose = new ToneLines();
        /// <summary>How enacting it shapes the colony's character.</summary>
        public WayShift ways;
        /// <summary>When someone who likes it may ask the council for it (any one is enough).</summary>
        public List<DecreeMoment> requestWhen;
        /// <summary>
        /// More moments that count toward its being needed now, though nobody asks for it then (a clean sweep after
        /// fighting). With these, requestWhen and orWhen, a decree that's needed and wanted can come again sooner.
        /// </summary>
        public List<DecreeMoment> neededWhen;
        public int order;
        /// <summary>Which part of the Decrees page it's listed under: work, stores, order, spirit, faith, world (UI/DecreePanel.cs).</summary>
        public string kind = "work";
        /// <summary>
        /// Feelings and strain (Heart/): strain a day for those who dislike it (half again for those who hate it), the
        /// factor on how fast strain drains while it holds, and a work speed factor carried by the heart's stat part
        /// rather than a hediff. A decree that needs the heart can't be declared while that feature is off.
        /// </summary>
        public float strainPerDay;
        public float strainRelief;
        public float workFactor;
        public bool needsHeart;
        /// <summary>
        /// The heart's advice (Heart/HeartAdvice.cs): what it eases for a strained colonist, by the strain sources it answers
        /// (days of rest, with its strainRelief, eases all of strain), what it does for them in a few words, and what it costs
        /// the colony ("everyone works 10% slower for three days").
        /// </summary>
        public List<StrainSource> heartEases;
        [MustTranslate] public string heartHelp;
        [MustTranslate] public string heartCost;
        /// <summary>
        /// The share of fuel that fires, torches and fueled heaters save while it holds (banked fires): handed back to them
        /// each hour, never to generators, stoves that only burn while cooking, or anything switched off.
        /// </summary>
        public float fuelSaving;
        /// <summary>
        /// What declaring it sets going on the map (a feast at noon, a song on the first evening), as an answer's effects
        /// (see PlayOut/): only with "Answers play out on the map" on. A is whoever asked for it, else someone at home.
        /// </summary>
        public List<DilemmaEffect> onEnact;

        // ---------------- When it can be declared at all (DecreeWork.cs) ----------------

        /// <summary>Only in these eras, named as the line tags name them (tribal, medieval, industrial, spacer, lowtech, !lowtech).</summary>
        public List<string> eras;
        /// <summary>Only once the colony has finished one of these research projects (defNames; a mod's that's missing never counts).</summary>
        public List<string> research;
        /// <summary>Only with Ideology, for a colony with a faith of its own.</summary>
        public bool needsIdeology;
        /// <summary>Only when the colony's faith holds one of these memes (defNames). Implies <see cref="needsIdeology"/>.</summary>
        public List<string> memes;
        /// <summary>Only while a world event of one of these kinds runs in the region (sickness, hunger, drought...).</summary>
        public List<string> situationKinds;
        /// <summary>...or while one of these moments holds (a quarantine also when someone at home is ill).</summary>
        public List<DecreeMoment> orWhen;
        /// <summary>Only when one of these mods or DLCs is active (package ids).</summary>
        public List<string> mods;
        /// <summary>Only for a colony of at least this many people.</summary>
        public int minColonists;

        // ---------------- What it does each day and hour (DecreeWork.cs) ----------------

        /// <summary>What it takes from the stores each morning (a tithe, alms, bread for the hungry).</summary>
        public DecreeTake take;
        /// <summary>Goodwill a day with <see cref="goodwillTo"/>, on a day something was given (or always, with nothing to take).</summary>
        public int goodwillPerDay;
        public DecreeGoodwillTo goodwillTo = DecreeGoodwillTo.Neighbour;
        /// <summary>Ideology: certainty a day for those of the colony's faith (0.02 = 2%).</summary>
        public float certaintyPerDay;
        /// <summary>A curfew: the night hours (22 to 5) are sleep for everyone but night owls and the sleepless, put back after.</summary>
        public bool nightSleep;
        /// <summary>Recreation an hour (a share of the bar) for everyone at work who doesn't mind it: a work song.</summary>
        public float joyWhileWorking;
        /// <summary>A quarantine: the factor on illnesses passing between people sharing a bedroom.</summary>
        public float contagionFactor = 1f;
        /// <summary>A quarantine: the factor on Rimfolk's visitor events while it holds.</summary>
        public float visitorFactor = 1f;
        /// <summary>A market day: word goes out, and a trade caravan of a friendly people comes that day.</summary>
        public bool callsTraders;
        /// <summary>Applied when it's declared, whether or not answers play out on the map (a gift, a thought).</summary>
        public List<DilemmaEffect> enactEffects;
        /// <summary>
        /// Ideology: one faith for the colony (Decrees/DecreeFaith.cs). The player names the faith when declaring it (the
        /// largest by default); while it holds, wavering colonists of other faiths are swayed toward it each day, those of
        /// other faiths trust the council a little less, and meetings open with a word from it. Never listed without
        /// Ideology, in classic mode, with "Faith in the colony" off, or with a single faith at home.
        /// </summary>
        public bool oneFaith;
        /// <summary>
        /// Ideology: every faith its evening (Decrees/DecreeWork.cs), the other way from one faith for the colony: declared,
        /// the largest faith that isn't the colony's holds an evening of faith; each morning those of other faiths trust the
        /// council a little more and the devout of the colony's own a little less. Listed only as one faith is (Ideology, faith
        /// life on, more than one faith at home), and never while one faith for the colony holds.
        /// </summary>
        public bool everyFaith;
        /// <summary>
        /// What it marks for the colony's own work each morning while it holds, as an answer's effects (the hunters' game, trees
        /// for the cutters, wild plants for the pickers): the game's own designations, done by whoever does that work.
        /// </summary>
        public List<DilemmaEffect> daily;
        /// <summary>
        /// Saving the power: the colony's lamps switched off from eleven at night to five in the morning (never one in a room
        /// with a patient abed), and on again as they were (Decrees/DecreeWork.cs).
        /// </summary>
        public bool lightsOut;

        /// <summary>Never possible in this game as it stands (another era, a DLC or mod missing, another faith): not listed.</summary>
        public bool Hidden => DecreeWork.Hidden(this);

        public DecreeReaction ReactionOf(Pawn p)
        {
            // Other mods' traits, classes and memes, by name (ModPeopleDef): some come first, the rest only decide
            // for people this decree's own list says nothing about.
            var first = ModPeople.DecreeFirst(this, p);
            if (first != null) return first.Value;
            foreach (var r in reactions)
                if (r.Matches(p)) return r.reaction;
            return ModPeople.DecreeAfter(this, p) ?? defaultReaction;
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (var e in base.ConfigErrors()) yield return e;
            if (thought != null && (thought.stages == null || thought.stages.Count < 4)) yield return "decree thought needs 4 stages (hate, dislike, like, love)";
            if (take != null && take.what.NullOrEmpty()) yield return "take needs a what";
            if (requestWhen != null && requestWhen.Contains(DecreeMoment.Situation) && situationKinds.NullOrEmpty()) yield return "requestWhen Situation needs situationKinds";
        }
    }

    public class ActiveDecree : IExposable
    {
        public DecreeDef def;
        public int startTick;
        public int endTick;
        /// <summary>How many times it had been enacted lately when this one began (and once more if forced): resentment.</summary>
        public int fatigue;
        public bool forced;
        /// <summary>How well the colony understood it coming again (DecreeMath.Understanding): that much of the repeat's resentment is let off.</summary>
        public float understood;

        /// <summary>How much more its bad mood weighs for coming again soon (0.35 a recent time, less as far as it was understood).</summary>
        public float Resentment => 0.35f * fatigue * DecreeMath.BacklashFactor(understood);

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref startTick, "startTick");
            Scribe_Values.Look(ref endTick, "endTick");
            Scribe_Values.Look(ref fatigue, "fatigue");
            Scribe_Values.Look(ref forced, "forced");
            Scribe_Values.Look(ref understood, "understood");
        }
    }

    /// <summary>A colonist asked the council for a decree.</summary>
    public class DecreeRequest : IExposable
    {
        public DecreeDef def;
        public Pawn pawn;
        public int tick;
        public string line;
        /// <summary>Asking for a decree in force to be lifted, rather than declared.</summary>
        public bool repeal;
        /// <summary>Read out at a council meeting (Ambitions/MeetingBusiness.cs): when (-1 never), the ayes and how many were there.</summary>
        public int heardTick = -1, ayes, present;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref tick, "tick");
            Scribe_Values.Look(ref line, "line");
            Scribe_Values.Look(ref repeal, "repeal");
            Scribe_Values.Look(ref heardTick, "heardTick", -1);
            Scribe_Values.Look(ref ayes, "ayes");
            Scribe_Values.Look(ref present, "present");
        }
    }

    public class DecreeTracker : IExposable
    {
        /// <summary>The colony these decrees are for (ColonyState.cs); set by it, not saved.</summary>
        internal ColonyState colony;

        /// <summary>The colony's home (as the busiest home was): where its needs are read and its petitions made.</summary>
        internal Map HomeMap => colony != null ? colony.Map : MapFacts.BusiestHome;

        /// <summary>The colony's home on the ground (as HappeningTracker.HomeMap was): where its stores are, and what's set going on enactment.</summary>
        internal Map Ground => colony != null ? colony.Ground : HappeningTracker.HomeMap();

        /// <summary>Someone of this colony, whom its decrees are for.</summary>
        internal bool Ours(Pawn p) => colony == null || colony.Has(p);

        /// <summary>The colony's quartermaster stretches what its decrees take from the stores.</summary>
        internal float CostFactor => (colony?.offices ?? CouncilGameComponent.Instance?.offices)?.CostFactor ?? 1f;

        /// <summary>The decrees of someone's own colony.</summary>
        public static DecreeTracker Of(Pawn p) => ColonyState.Of(p)?.decrees;

        /// <summary>The decrees of a colony (the seat's for a map that isn't a home).</summary>
        public static DecreeTracker For(Map map) => ColonyState.For(map)?.decrees;

        /// <summary>In force in any colony that's ours: a quick look before asking whose.</summary>
        public static bool AnyInForce(DecreeDef def)
        {
            var all = CouncilGameComponent.Instance?.colonies;
            if (def == null || all == null) return false;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c != null && c.lostAt == ColonyStateMath.NotLost && c.decrees.IsActive(def)) return true;
            }
            return false;
        }

        /// <summary>In force for someone: in their own colony.</summary>
        public static bool InForceFor(Pawn p, DecreeDef def) => p != null && AnyInForce(def) && (Of(p)?.IsActive(def) ?? false);

        public const int MaxActive = 2;

        public List<ActiveDecree> active = new List<ActiveDecree>();
        private Dictionary<string, int> readyAt = new Dictionary<string, int>();
        public List<DecreeRequest> requests = new List<DecreeRequest>();
        private int lastRequestTick = -999999;
        public const int RequestDays = 5;
        /// <summary>A curfew's night hours: each colonist's (by ThingID) hours turned to sleep, "hour=TimeAssignmentDef;...".</summary>
        public Dictionary<string, string> nightHours = new Dictionary<string, string>();
        /// <summary>Saving the power: the lamps (by ThingID) switched off for the night, to be switched on again at five.</summary>
        public List<string> lampsOff = new List<string>();
        private List<string> tmpNightKeys, tmpNightValues;

        public DecreeRequest RequestFor(DecreeDef def) => requests.FirstOrDefault(r => r.def == def);

        public bool IsActive(DecreeDef def) => Get(def) != null;

        /// <summary>The decree in force, or null. Asked by the decree moods for every colonist, so a plain loop.</summary>
        public ActiveDecree Get(DecreeDef def)
        {
            for (int i = 0; i < active.Count; i++)
                if (active[i].def == def)
                    return active[i];
            return null;
        }

        public bool SuspendsWishes => active.Any(a => a.def.suspendsWishes);

        /// <summary>
        /// When it can be declared again: its rest after it ended, shortened as far as the colony understands it coming
        /// again (needed now, and wanted), never to under a day or a third of its rest.
        /// </summary>
        public int ReadyAt(DecreeDef def)
        {
            if (!readyAt.TryGetValue(def.defName, out int t)) return 0;
            if (t <= Find.TickManager.TicksGame) return t;
            float u = NeedOf(def).understanding;
            if (u <= 0f) return t;
            float rest = DecreeMath.RestDays(def.cooldownDays);
            int full = Mathf.RoundToInt(rest * GenDate.TicksPerDay);
            return Mathf.Min(t, t - full + DecreeMath.CooldownTicks(rest, u, GenDate.TicksPerDay));
        }

        /// <summary>Its rest is shorter now than its own, because it's needed and wanted.</summary>
        public bool Sooner(DecreeDef def) => readyAt.TryGetValue(def.defName, out int t) && t > Find.TickManager.TicksGame && ReadyAt(def) < t;

        // ---------------- Needed and wanted ----------------

        /// <summary>How much a decree is needed and wanted now, and what holds: worked out at most every 250 ticks.</summary>
        public sealed class NeedNow
        {
            public int tick = int.MinValue;
            public float need, want, understanding;
            /// <summary>The moments that hold, and how strongly (DecreeMath.Holds or HoldsStrongly).</summary>
            public readonly List<(DecreeMoment moment, int strength)> holding = new List<(DecreeMoment, int)>();
        }

        [Unsaved] private readonly Dictionary<DecreeDef, NeedNow> needs = new Dictionary<DecreeDef, NeedNow>();

        public NeedNow NeedOf(DecreeDef def)
        {
            int now = Find.TickManager.TicksGame;
            if (needs.TryGetValue(def, out var n) && now >= n.tick && now - n.tick < Sched.RareTicks) return n;
            n = new NeedNow { tick = now };
            needs[def] = n;
            var map = HomeMap;
            if (map == null) return n;
            var pawns = map.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && People.HasInnerLife(p)).ToList();
            if (pawns.Count == 0) return n;
            int strength = 0;
            foreach (var m in MomentsOf(def))
            {
                int st = MomentStrength(m, map, pawns, def);
                if (st <= 0) continue;
                strength += st;
                n.holding.Add((m, st));
            }
            n.need = DecreeMath.Need(strength);
            if (n.need <= 0f) return n;
            int love = 0, like = 0, neutral = 0, dislike = 0, hate = 0;
            foreach (var p in pawns)
                switch (def.ReactionOf(p))
                {
                    case DecreeReaction.Love: love++; break;
                    case DecreeReaction.Like: like++; break;
                    case DecreeReaction.Dislike: dislike++; break;
                    case DecreeReaction.Hate: hate++; break;
                    default: neutral++; break;
                }
            var req = RequestFor(def);
            n.want = DecreeMath.Want(love, like, neutral, dislike, hate, req != null && !req.repeal);
            n.understanding = DecreeMath.Understanding(n.need, n.want, Fatigue(def));
            return n;
        }

        /// <summary>The moments a decree answers: when it's asked for, when it can be declared, and when it's needed besides.</summary>
        private static IEnumerable<DecreeMoment> MomentsOf(DecreeDef def)
        {
            var seen = new HashSet<DecreeMoment>();
            foreach (var list in new[] { def.requestWhen, def.orWhen, def.neededWhen })
                if (list != null)
                    foreach (var m in list)
                        if (seen.Add(m)) yield return m;
        }

        /// <summary>
        /// How strongly a moment holds now: 0, DecreeMath.Holds, or HoldsStrongly when it's bad (food for under three days,
        /// fight on fight, two grieving or ill, spirits very low, a filthy home, strain at 60, half the colony hurt).
        /// </summary>
        private int MomentStrength(DecreeMoment m, Map map, List<Pawn> pawns, DecreeDef def)
        {
            if (m == DecreeMoment.RecentThreat)
            {
                bool recent = MomentNow(m, map, pawns, def), many = ThreatsWithin(10f) >= 2;
                return recent && many ? DecreeMath.HoldsStrongly : recent || many ? DecreeMath.Holds : 0;
            }
            if (!MomentNow(m, map, pawns, def)) return 0;
            bool strong;
            switch (m)
            {
                case DecreeMoment.FoodLow: strong = MapFacts.Of(map).FoodDays < 3f; break;
                case DecreeMoment.Grief: strong = pawns.Count(Flavor.IsGrieving) >= 2; break;
                case DecreeMoment.ColonyMiserable: strong = pawns.Average(p => p.needs?.mood?.CurLevelPercentage ?? 0.5f) < 0.3f; break;
                case DecreeMoment.Dirty: strong = WishWorker_Tidy.Filth(map) > 150; break;
                case DecreeMoment.Strained: strong = Heart.ColonyStrain(pawns) >= 60f; break;
                case DecreeMoment.Illness: strong = pawns.Count(p => LifeChecks.Illness(p) != null) >= 2; break;
                case DecreeMoment.Wounded: strong = pawns.Count(p => LifeChecks.WoundSeverity(p) >= LifeChecks.HurtFrom) * 2 >= pawns.Count; break;
                default: strong = false; break;
            }
            return strong ? DecreeMath.HoldsStrongly : DecreeMath.Holds;
        }

        /// <summary>When the big threats at home came (raids, packs, drops), as the game marks them: the last eight, half a month.</summary>
        private List<int> threatTicks = new List<int>();

        public const int MaxThreats = 8;

        /// <summary>How many big threats came home in the last few days.</summary>
        public int ThreatsWithin(float days)
        {
            int now = Find.TickManager.TicksGame, n = 0;
            foreach (int t in threatTicks)
                if (now - t < days * GenDate.TicksPerDay) n++;
            return n;
        }

        private void NoteThreats()
        {
            int now = Find.TickManager.TicksGame;
            foreach (var map in Find.Maps)
            {
                // The threats to this colony's own home.
                if (!map.IsPlayerHome || map.storyState == null || (colony != null && map != colony.Map)) continue;
                int t = map.storyState.LastThreatBigTick;
                if (t > 0 && now - t < GenDate.TicksPerDay * 15 && (threatTicks.Count == 0 || t > threatTicks[threatTicks.Count - 1])) threatTicks.Add(t);
            }
            threatTicks.RemoveAll(t => now - t > GenDate.TicksPerDay * 15);
            while (threatTicks.Count > MaxThreats) threatTicks.RemoveAt(0);
        }

        public bool OnCooldown(DecreeDef def) => ReadyAt(def) > Find.TickManager.TicksGame;

        /// <summary>Ticks until its cooldown is over; 0 when it isn't on one (the page sorts by it).</summary>
        public int TicksUntilReady(DecreeDef def) => Mathf.Max(0, ReadyAt(def) - Find.TickManager.TicksGame);

        /// <summary>When each decree was enacted (parallel lists), for decree fatigue.</summary>
        private List<string> useDefs = new List<string>();
        private List<int> useTicks = new List<int>();
        public const float FatigueDays = 30f;

        /// <summary>How many times it has been enacted in the last month: each time again, people resent it more.</summary>
        public int Fatigue(DecreeDef def)
        {
            int now = Find.TickManager.TicksGame, n = 0;
            for (int i = 0; i < useDefs.Count; i++)
                if (useDefs[i] == def.defName && now - useTicks[i] < FatigueDays * GenDate.TicksPerDay) n++;
            return n;
        }

        /// <summary>Ticks until its last use this month is a month old and enacting it costs nothing extra; 0 when it already doesn't.</summary>
        public int TicksUntilFresh(DecreeDef def)
        {
            int now = Find.TickManager.TicksGame, window = Mathf.RoundToInt(FatigueDays * GenDate.TicksPerDay), left = 0;
            for (int i = 0; i < useDefs.Count; i++)
                if (useDefs[i] == def.defName && now - useTicks[i] < window) left = Mathf.Max(left, useTicks[i] + window - now);
            return left;
        }

        /// <summary>The chance that someone snaps when it's enacted (again, or forced through its cooldown).</summary>
        public float UnrestChance(DecreeDef def, bool force)
        {
            int fatigue = Fatigue(def) + (force ? 1 : 0);
            if (fatigue <= 0) return 0f;
            // A repeat the colony needs and wants is taken better.
            return Mathf.Clamp(0.2f * fatigue + (force ? 0.15f : 0f), 0f, 0.8f) * DecreeMath.BacklashFactor(NeedOf(def).understanding);
        }

        /// <summary>Why it can't be enacted right now, or null. <paramref name="force"/>: pushing it through its cooldown.</summary>
        /// <summary>
        /// Why the colony can't use this decree at all now, its timing apart (a cooldown, how many are in force, an overlap
        /// pass on their own): a research not done, too few people, no traders about, nothing in the stores to give, no
        /// world event it answers, no grief to mourn, the feelings it needs switched off. Null if it can. The Decrees page
        /// hides these behind "Show all" (the player, 28 November 2026: "Hide what can't be used").
        /// </summary>
        public string CannotUse(DecreeDef def)
        {
            if (def == null || IsActive(def)) return null;
            if (def.needsHeart && !Heart.On) return "CC_Decree_NeedsHeartWhatsOn".Translate();
            if (def.needsGrief && !PawnsFinder.AllMaps_FreeColonists.Any(p => Ours(p) && Flavor.IsGrieving(p))) return "CC_Decree_NeedsGrief".Translate();
            return DecreeWork.Blocked(def, this);
        }

        public string CannotEnact(DecreeDef def, bool force = false)
        {
            if (IsActive(def)) return null;
            int now = Find.TickManager.TicksGame;
            if (!ColonyCouncilMod.Settings.MoodEffects) return "CC_Decree_NoMood".Translate();
            if (def.needsHeart && !Heart.On) return "CC_Decree_NeedsHeartWhatsOn".Translate();
            if (!force && ReadyAt(def) > now) return (Sooner(def) ? "CC_Decree_CooldownSooner" : "CC_Decree_Cooldown").Translate(TextUtil.DaysString(ReadyAt(def) - now));
            if (active.Count >= MaxActive) return "CC_Decree_TooMany".Translate(MaxActive);
            // Decrees that overlap don't run together: one idea's other form, or the other of a pair (DecreeMath.Excludes).
            var over = active.FirstOrDefault(a => a.def != null && DecreeMath.Excludes(a.def.defName, def.defName));
            if (over != null) return "CC_Decree_Overlaps".Translate(over.def.label.Named("DECREE")).Resolve();
            if (def.needsGrief && !PawnsFinder.AllMaps_FreeColonists.Any(p => Ours(p) && Flavor.IsGrieving(p))) return "CC_Decree_NeedsGrief".Translate();
            return DecreeWork.Blocked(def, this);
        }

        public void Enact(DecreeDef def, CouncilGameComponent comp, bool force = false)
        {
            if (def == null || CannotEnact(def, force) != null || IsActive(def)) return;
            using var _cause = Causes.Push("CC_Cause_DecreeEnacted".Translate(def.label).Resolve());
            int now = Find.TickManager.TicksGame;
            force = force && OnCooldown(def);
            int fatigue = Fatigue(def) + (force ? 1 : 0);
            float unrest = UnrestChance(def, force);
            float understood = fatigue > 0 ? NeedOf(def).understanding : 0f;
            useDefs.Add(def.defName);
            useTicks.Add(now);
            while (useTicks.Count > 0 && now - useTicks[0] > FatigueDays * GenDate.TicksPerDay)
            {
                useDefs.RemoveAt(0);
                useTicks.RemoveAt(0);
            }
            active.Add(new ActiveDecree
            {
                def = def, startTick = now, endTick = now + Mathf.RoundToInt(def.durationDays * GenDate.TicksPerDay), fatigue = fatigue, forced = force, understood = understood
            });
            needs.Remove(def);
            SyncHediffs();
            comp.Notify_DecreeEnacted(def, colony);
            // The decreeing colony's own ways (each colony its own character).
            (colony?.Map != null ? CharacterTracker.For(colony.Map) : comp.character)?.Shift(def.ways, "CC_Ways_Why_Decree".Translate(def.label).Resolve());
            if (fatigue > 0) Backlash(def, fatigue, force, unrest, understood, comp);
            var req = RequestFor(def);
            var asker = req?.pawn != null && !req.pawn.Dead ? req.pawn : null;
            if (req != null)
            {
                requests.Remove(req);
                if (req.pawn != null && !req.pawn.Dead)
                {
                    comp.standings.Change(req.pawn, 5f, "CC_Log_DecreeHeeded".Translate(def.label));
                    CouncilGameComponent.GiveThought(req.pawn, CouncilDefOf.Council_DecreeHeeded);
                    // Lifting it early is going back on the council's word to them (Wishes/Kept.cs).
                    if (!req.repeal) comp.kept?.Notify_DecreeHeeded(req.pawn, def, Get(def)?.endTick ?? 0);
                }
            }
            if (!def.onEnact.NullOrEmpty() && PlayOuts.On)
            {
                var map = Ground;
                if (map != null)
                {
                    var a = asker != null && asker.Spawned && asker.Map == map ? asker : map.mapPawns.FreeColonistsSpawned.Where(PlayOuts.OurPerson).RandomElementWithFallback();
                    PlayOuts.Run(def.onEnact, new DilemmaContext { map = map, a = a, why = def.LabelCap }, "decree " + def.defName);
                }
            }
            DecreeWork.Enacted(this, def, asker);
            // A seat's holder who backed it while someone hates it has made the hard call of their new seat (Offices/SeatCalls.cs).
            SeatCalls.Notify_Decree(this, def, asker);
        }

        /// <summary>
        /// The same decree again (or forced through its cooldown): those against it trust the council less and resent
        /// it more, and someone may snap; less so as far as the colony understands it (needed now, and wanted).
        /// </summary>
        private void Backlash(DecreeDef def, int fatigue, bool forced, float unrest, float understood, CouncilGameComponent comp)
        {
            using var _cause = Causes.Push("CC_Cause_DecreeAgain".Translate(def.label).Resolve());
            var pawns = PawnsFinder.AllMaps_FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && People.HasInnerLife(p) && Ours(p)).ToList();
            var against = pawns.Where(p => def.ReactionOf(p) <= DecreeReaction.Dislike).ToList();
            float let = DecreeMath.BacklashFactor(understood);
            float scale = ColonyCouncilMod.Settings.ChosenPenaltyScale * Mathf.Min(fatigue, 3) * let;
            foreach (var p in against)
            {
                bool hate = def.ReactionOf(p) == DecreeReaction.Hate;
                comp.standings.Change(p, -(hate ? 3f : 2f) * fatigue * let, "CC_Log_DecreeAgain".Translate(def.label));
                if (scale > 0f) CouncilGameComponent.GiveThought(p, CouncilDefOf.Council_Decree_Again, null, scale);
            }
            if (!Rand.Chance(unrest)) return;
            var who = against.Where(p => def.ReactionOf(p) == DecreeReaction.Hate).Concat(against)
                .FirstOrDefault(p => p.Spawned && p.Awake() && !p.Downed && !p.InMentalState && !p.Drafted);
            if (who == null) return;
            var t = who.story?.traits;
            bool hot = !who.WorkTagIsDisabled(WorkTags.Violent) && t != null
                       && (t.HasTrait(TraitDefOf.Abrasive) || t.HasTrait(TraitDefOf.Bloodlust) || t.allTraits.Any(x => x.def.defName == "Brawler") || (t.allTraits.FirstOrDefault(x => x.def.defName == "Nerves")?.Degree ?? 0) < 0);
            var state = DefDatabase<MentalStateDef>.GetNamedSilentFail(hot ? "Tantrum" : "Wander_Sad") ?? DefDatabase<MentalStateDef>.GetNamedSilentFail("Wander_Sad");
            if (state == null || !(who.mindState?.mentalStateHandler?.TryStartMentalState(state, "CC_Decree_UnrestReason".Translate(def.label), true) ?? false)) return;
            string text = (forced ? "CC_Decree_UnrestForced" : "CC_Decree_Unrest").Translate(who.Named("PAWN"), def.label.Named("DECREE")).Resolve();
            Notify.Message(text, who, MessageTypeDefOf.NegativeEvent, Importance.Notable);
            comp.AddChronicle(new ChronicleEntry(ChronicleKind.Council, text, who));
            comp.journals.Write(who, "Council_Journal_DecreeUnrest", null, def.label.Named("DECREE"));
        }

        public void Repeal(DecreeDef def, CouncilGameComponent comp, bool early)
        {
            using var _cause = Causes.Push("CC_Cause_DecreeRepealed".Translate(def.label).Resolve());
            var a = Get(def);
            if (a == null) return;
            active.Remove(a);
            readyAt[def.defName] = Find.TickManager.TicksGame + Mathf.RoundToInt(DecreeMath.RestDays(def.cooldownDays) * GenDate.TicksPerDay);
            needs.Remove(def);
            SyncHediffs();
            DecreeWork.Ended(this, def);
            comp.Notify_DecreeEnded(def, early, HomeMap);
            comp.kept?.Notify_DecreeEnded(def, early);
            var req = RequestFor(def);
            if (req != null && req.repeal)
            {
                requests.Remove(req);
                if (early && req.pawn != null && !req.pawn.Dead)
                {
                    comp.standings.Change(req.pawn, 4f, "CC_Log_RepealHeeded".Translate(def.label));
                    CouncilGameComponent.GiveThought(req.pawn, CouncilDefOf.Council_DecreeHeeded);
                }
            }
        }

        /// <summary>The first hour after a load: an older save's decrees of one idea carried on as the form listed now (<see cref="CarryOn"/>).</summary>
        [Unsaved] private bool carried;

        /// <summary>
        /// An older save's decrees of one idea (decision 13 of the review): militia drills in force in an industrial colony
        /// carry on as its drills, for what was left of them and never longer than drills run; with both forms in force,
        /// the one listed now goes on (the later end of the two, as long as that form runs) and the other ends quietly. A
        /// request for a form not listed is let go quietly.
        /// </summary>
        private void CarryOn(CouncilGameComponent comp)
        {
            int now = Find.TickManager.TicksGame;
            var ground = Ground;
            foreach (var a in active.ToList())
            {
                if (a.def == null || !active.Contains(a) || DecreeMath.OtherForm(a.def.defName) == null) continue;
                var form = DefDatabase<DecreeDef>.GetNamedSilentFail(DecreeWork.FormNow(a.def, ground));
                if (form == null || form == a.def) continue;
                var both = Get(form);
                // Rationing by the moment: a form in force stays itself (it may have been declared for a famine since gone).
                bool byAge = a.def.defName == DecreeMath.Drills || a.def.defName == DecreeMath.Militia;
                if (both == null && !byAge) continue;
                var old = a.def;
                if (both != null)
                {
                    both.endTick = Mathf.Max(both.endTick, DecreeMath.CarriedEnd(now, a.endTick, form.durationDays, GenDate.TicksPerDay));
                    active.Remove(a);
                }
                else
                {
                    a.def = form;
                    a.endTick = DecreeMath.CarriedEnd(now, a.endTick, form.durationDays, GenDate.TicksPerDay);
                }
                DecreeWork.Ended(this, old);
                comp.kept?.Notify_DecreeEnded(old, false);
            }
            requests.RemoveAll(r => r?.def != null && !r.repeal && !IsActive(r.def) && DecreeMath.OtherForm(r.def.defName) != null && DecreeWork.FormNow(r.def, ground) != r.def.defName);
            SyncHediffs();
        }

        public void Hourly(CouncilGameComponent comp)
        {
            int now = Find.TickManager.TicksGame;
            if (!carried)
            {
                carried = true;
                CarryOn(comp);
            }
            NoteThreats();
            foreach (var a in active.Where(x => now >= x.endTick).ToList()) Repeal(a.def, comp, false);
            SyncHediffs();
            DecreeWork.Hourly(this);
            foreach (var a in active)
            {
                if (a.def.fuelSaving > 0f) SaveFuel(a.def.fuelSaving);
                if (a.def.practiceSkills == null || a.def.practiceXpPerHour <= 0f) continue;
                // The marshal speeds the fighting drills (the drills and the militia's), not the lessons of apprenticeships or shared meals.
                float xp = a.def.practiceXpPerHour * (a.def.practiceNeedsViolence ? (colony?.offices ?? CouncilGameComponent.Instance?.offices)?.DrillFactor ?? 1f : 1f);
                foreach (var p in PawnsFinder.AllMaps_FreeColonistsSpawned.ToList())
                {
                    if (p.skills == null || p.Downed || p.InBed() || p.InMentalState || !Ours(p)) continue;
                    if (a.def.practiceNeedsViolence && p.WorkTagIsDisabled(WorkTags.Violent)) continue;
                    foreach (var sk in a.def.practiceSkills)
                    {
                        var rec = p.skills.GetSkill(sk);
                        if (rec != null && !rec.TotallyDisabled) rec.Learn(xp);
                    }
                }
            }
        }

        /// <summary>
        /// An hour of banked fires: every lit fire, torch and fueled heater at home gets back this share of an hour's
        /// fuel. Not generators, not stoves that only burn while cooking, not mortars, not anything switched off.
        /// </summary>
        private void SaveFuel(float share)
        {
            try
            {
                foreach (var map in Find.Maps)
                {
                    // The fires of this colony's own home.
                    if (!map.IsPlayerHome || (colony != null && map != colony.Map)) continue;
                    foreach (var t in map.listerThings.ThingsInGroup(ThingRequestGroup.Refuelable))
                    {
                        if (t.Faction != Faction.OfPlayer || !(t is ThingWithComps tw)) continue;
                        var fuel = tw.GetComp<CompRefuelable>();
                        var props = fuel?.Props;
                        if (props == null || !fuel.HasFuel || props.fuelConsumptionRate <= 0f || props.consumeFuelOnlyWhenUsed || props.consumeFuelOnlyWhenPowered
                            || props.fuelIsMortarBarrel || props.destroyOnNoFuel) continue;
                        if (tw.GetComp<CompPowerPlant>() != null || !(tw.GetComp<CompFlickable>()?.SwitchIsOn ?? true)) continue;
                        float back = props.fuelConsumptionRate / 24f * share;
                        float room = props.fuelCapacity - fuel.Fuel;
                        float mult = props.FuelMultiplierCurrentDifficulty;
                        if (room <= 0f || mult <= 0.01f) continue;
                        fuel.Refuel(Mathf.Min(back, room) / mult);
                    }
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("decree fuel saving", e);
            }
        }

        /// <summary>
        /// Someone asks the council for a decree now, through the petitions' own path (the heart's advice puts a decree that
        /// would ease a strained colonist to the council this way): with a line of theirs for it, a message and their word said
        /// over their head. It lapses after a few days as any petition does. Returns the petition (the one there was, if any).
        /// </summary>
        public DecreeRequest Petition(DecreeDef def, Pawn asker)
        {
            if (def == null || asker == null || IsActive(def)) return null;
            var had = RequestFor(def);
            if (had != null) return had;
            int now = Find.TickManager.TicksGame;
            string line = def.support.Pick(ToneUtility.ToneFor(asker), Flavor.TagsFor(asker), asker);
            line = line.NullOrEmpty() ? null : line.Formatted(asker.Named("PAWN")).Resolve();
            var req = new DecreeRequest { def = def, pawn = asker, tick = now, line = line };
            requests.Add(req);
            lastRequestTick = now;
            string said = line != null ? " \"" + TextUtil.ShortSpeech(line, 120) + "\"" : "";
            Tell.Message(NewsKind.Colony, Importance.Notable, asker.MapHeld, "CC_Decree_Requested".Translate(asker.Named("PAWN"), def.label.Named("DECREE")).Resolve() + said,
                new LookTargets(asker), MessageTypeDefOf.NeutralEvent);
            CouncilGameComponent.Speak(asker, line, new Color(0.9f, 0.85f, 0.6f));
            return req;
        }

        /// <summary>Once a day: old petitions lapse (a little sourly), and someone may make a new one.</summary>
        public void DailyRequests(CouncilGameComponent comp)
        {
            int now = Find.TickManager.TicksGame;
            // A petition for a decree no longer listed (the other form of its idea now: the famine over) is let go quietly.
            requests.RemoveAll(r => r?.def != null && !r.repeal && !IsActive(r.def) && DecreeMath.OtherForm(r.def.defName) != null && r.def.Hidden);
            foreach (var r in requests.Where(r => r.def == null || r.pawn == null || r.pawn.Dead || now - r.tick > RequestDays * GenDate.TicksPerDay).ToList())
            {
                requests.Remove(r);
                if (r.def == null || r.pawn == null || r.pawn.Dead) continue;
                if (!r.repeal && !IsActive(r.def))
                {
                    comp.standings.Change(r.pawn, -2f, "CC_Log_DecreeIgnored".Translate(r.def.label));
                    // Harm, part 5: a petition to rest when ill or for a quarantine let lapse, and the sick work on.
                    Carriers.PetitionLapsed(r.def, r.pawn);
                }
                else if (r.repeal && IsActive(r.def))
                    comp.standings.Change(r.pawn, -2f, "CC_Log_RepealIgnored".Translate(r.def.label));
            }
            if (!ColonyCouncilMod.Settings.decreeRequests || requests.Count >= 2 || now - lastRequestTick < GenDate.TicksPerDay * 3 || !Rand.Chance(0.35f)) return;
            // The colony's own people at its own home ask.
            var map = HomeMap;
            if (map == null) return;
            var pawns = map.mapPawns.FreeColonistsSpawned.Where(p => !p.IsQuestLodger() && CouncilGameComponent.CanVoiceWishes(p)).ToList();
            if (pawns.Count == 0) return;
            // A decree half the colony resents: someone who hates it asks for it to be lifted.
            foreach (var a in active.InRandomOrder())
            {
                if (RequestFor(a.def) != null || now - a.startTick < GenDate.TicksPerDay) continue;
                int against = pawns.Count(p => a.def.ReactionOf(p) <= DecreeReaction.Dislike);
                if (against * 2 < pawns.Count) continue;
                var hater = pawns.Where(p => a.def.ReactionOf(p) == DecreeReaction.Hate).RandomElementWithFallback();
                if (hater == null) continue;
                string gripe = a.def.oppose.Pick(ToneUtility.ToneFor(hater), Flavor.TagsFor(hater), hater);
                gripe = gripe.NullOrEmpty() ? null : gripe.Formatted(hater.Named("PAWN")).Resolve();
                requests.Add(new DecreeRequest { def = a.def, pawn = hater, tick = now, line = gripe, repeal = true });
                lastRequestTick = now;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_Decree_RepealRequested".Translate(hater.Named("PAWN"), a.def.label.Named("DECREE")).Resolve() + (gripe != null ? " \"" + TextUtil.ShortSpeech(gripe, 120) + "\"" : ""),
                    new LookTargets(hater), MessageTypeDefOf.NeutralEvent);
                CouncilGameComponent.Speak(hater, gripe, new Color(0.95f, 0.6f, 0.5f));
                return;
            }
            foreach (var def in DefDatabase<DecreeDef>.AllDefsListForReading.Where(d => !d.requestWhen.NullOrEmpty() && !d.Hidden).InRandomOrder())
            {
                if (IsActive(def) || RequestFor(def) != null || CannotEnact(def) != null) continue;
                if (!def.requestWhen.Any(m => MomentNow(m, map, pawns, def))) continue;
                var asker = pawns.Where(p => def.ReactionOf(p) == DecreeReaction.Love).RandomElementWithFallback()
                            ?? pawns.Where(p => def.ReactionOf(p) == DecreeReaction.Like).RandomElementWithFallback();
                if (asker == null) continue;
                string line = def.support.Pick(ToneUtility.ToneFor(asker), Flavor.TagsFor(asker), asker);
                line = line.NullOrEmpty() ? null : line.Formatted(asker.Named("PAWN")).Resolve();
                requests.Add(new DecreeRequest { def = def, pawn = asker, tick = now, line = line });
                lastRequestTick = now;
                Tell.Message(NewsKind.Colony, Importance.Notable, map, "CC_Decree_Requested".Translate(asker.Named("PAWN"), def.label.Named("DECREE")).Resolve() + (line != null ? " \"" + TextUtil.ShortSpeech(line, 120) + "\"" : ""),
                    new LookTargets(asker), MessageTypeDefOf.NeutralEvent);
                CouncilGameComponent.Speak(asker, line, new Color(0.9f, 0.85f, 0.6f));
                return;
            }
        }

        /// <summary>Whether a moment holds now at the home map (<paramref name="def"/>: the decree, for its world event).</summary>
        internal static bool MomentNow(DecreeMoment m, Map map, List<Pawn> pawns, DecreeDef def)
        {
            if (map == null || pawns == null || pawns.Count == 0) return false;
            switch (m)
            {
                case DecreeMoment.FoodLow:
                    return MapFacts.Of(map).FoodDays < 8f;
                case DecreeMoment.RecentThreat:
                    int last = map.storyState.LastThreatBigTick;
                    return last > 0 && Find.TickManager.TicksGame - last < GenDate.TicksPerDay * 3;
                case DecreeMoment.Grief:
                    return pawns.Any(Flavor.IsGrieving);
                case DecreeMoment.ColonyHappy:
                    return pawns.Average(p => p.needs?.mood?.CurLevelPercentage ?? 0.5f) > 0.75f;
                case DecreeMoment.ColonyMiserable:
                    return pawns.Average(p => p.needs?.mood?.CurLevelPercentage ?? 0.5f) < 0.4f;
                case DecreeMoment.Spoiled:
                    return pawns.Average(p => Standards.Of(p)) > 0.6f;
                case DecreeMoment.Dirty:
                    return WishWorker_Tidy.Filth(map) > 60;
                case DecreeMoment.Prisoners:
                    return map.mapPawns.PrisonersOfColonySpawnedCount > 0;
                case DecreeMoment.Autumn:
                    return GenLocalDate.Season(map) == Season.Fall;
                case DecreeMoment.Strained:
                    return Heart.On && Heart.ColonyStrain(pawns) >= 40f;
                case DecreeMoment.Illness:
                    return pawns.Any(p => LifeChecks.Illness(p) != null);
                case DecreeMoment.Winter:
                {
                    var season = GenLocalDate.Season(map);
                    return season == Season.Winter || season == Season.PermanentWinter;
                }
                case DecreeMoment.Newcomer:
                    return pawns.Any(p => p.records != null && p.records.GetAsInt(RecordDefOf.TimeAsColonistOrColonyAnimal) < GenDate.TicksPerDay * 10);
                case DecreeMoment.Plenty:
                    return AdvisorWorker_Food.DaysOfFood(map) >= 20f && pawns.Average(p => p.needs?.mood?.CurLevelPercentage ?? 0.5f) > 0.6f;
                case DecreeMoment.Situation:
                    return def != null && DecreeWork.SituationRunning(def) != null;
                case DecreeMoment.Wounded:
                    return DecreeMath.ManyHurt(pawns.Count(p => LifeChecks.WoundSeverity(p) >= LifeChecks.HurtFrom), pawns.Count);
                case DecreeMoment.PowerShort:
                {
                    float stored = 0f, capacity = 0f;
                    foreach (var net in map.powerNetManager.AllNetsListForReading)
                    {
                        if (net?.batteryComps == null) continue;
                        foreach (var b in net.batteryComps)
                        {
                            stored += b.StoredEnergy;
                            capacity += b.Props.storedEnergyMax;
                        }
                    }
                    return YearFourMath.PowerShort(stored, capacity);
                }
                case DecreeMoment.Outsider:
                {
                    var groups = GroupTracker.Instance;
                    return groups != null && pawns.Any(p => WelcomeMath.Newcomer(Life.DaysHere(p)) && groups.Of(p).Count == 0);
                }
                default:
                    return false;
            }
        }

        /// <summary>Once a day: grief fades faster under a day of mourning; tithes, alms and the faith's days do their day's work.</summary>
        public void Daily()
        {
            foreach (var a in active.ToList()) DecreeWork.Daily(this, a);
            foreach (var a in active)
            {
                if (a.def.griefFadePerDay <= 0f) continue;
                foreach (var p in PawnsFinder.AllMaps_FreeColonists.ToList())
                {
                    if (!Ours(p)) continue;
                    var mem = p.needs?.mood?.thoughts?.memories;
                    if (mem == null) continue;
                    foreach (var m in mem.Memories)
                    {
                        if (!Flavor.GriefThoughts.Contains(m.def.defName)) continue;
                        int duration = m.DurationTicks;
                        if (duration > 0) m.age = Mathf.Min(duration - 1, m.age + (int)(duration * a.def.griefFadePerDay));
                    }
                }
            }
        }

        /// <summary>
        /// Puts the decrees' hediffs on everyone of the colony they apply to, and takes off the ones that ended. Someone no
        /// longer one of the colony's free people (arrested and held, gone over to another people, still on a map or in a
        /// caravan) keeps none of them: the list of the colony's people never reached them, so a fast or long hours stayed on
        /// an arrested colonist for good.
        /// </summary>
        public void SyncHediffs()
        {
            var wanted = new HashSet<HediffDef>(active.Where(a => a.def.hediff != null).Select(a => a.def.hediff));
            var people = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists.Where(Ours).ToList();
            foreach (var def in DefDatabase<DecreeDef>.AllDefsListForReading)
            {
                var h = def.hediff;
                if (h == null) continue;
                bool on = wanted.Contains(h);
                foreach (var p in people)
                {
                    var set = p.health?.hediffSet;
                    if (set == null) continue;
                    var existing = set.GetFirstHediffOfDef(h);
                    // A baby has no part in a decree's drills, rations or mourning: nothing shows in their health.
                    bool applies = on && !p.IsQuestLodger() && !p.DevelopmentalStage.Baby();
                    if (applies && existing == null) p.health.AddHediff(HediffMaker.MakeHediff(h, p));
                    else if (!applies && existing != null) p.health.RemoveHediff(existing);
                }
            }
            TakeOffOthers();
        }

        private static HashSet<HediffDef> decreeHediffs;
        private static int decreeHediffsGeneration = -1;

        /// <summary>Every decree's hediff, gathered once a game's defs.</summary>
        private static HashSet<HediffDef> DecreeHediffs
        {
            get
            {
                if (decreeHediffs == null || decreeHediffsGeneration != DefRefs.Generation)
                {
                    decreeHediffs = new HashSet<HediffDef>(DefDatabase<DecreeDef>.AllDefsListForReading.Where(d => d.hediff != null).Select(d => d.hediff));
                    decreeHediffsGeneration = DefRefs.Generation;
                }
                return decreeHediffs;
            }
        }

        private static readonly List<Hediff> takeOffTmp = new List<Hediff>();

        /// <summary>A decree's hediff on anyone on the maps or in caravans who isn't one of the colony's free people comes off.</summary>
        private static void TakeOffOthers()
        {
            var defs = DecreeHediffs;
            if (defs.Count == 0) return;
            foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive)
            {
                if (p?.RaceProps == null || !p.RaceProps.Humanlike || p.IsFreeColonist) continue;
                var hs = p.health?.hediffSet?.hediffs;
                if (hs == null) continue;
                takeOffTmp.Clear();
                for (int i = 0; i < hs.Count; i++)
                    if (hs[i]?.def != null && defs.Contains(hs[i].def)) takeOffTmp.Add(hs[i]);
                foreach (var h in takeOffTmp) p.health.RemoveHediff(h);
            }
            takeOffTmp.Clear();
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref useDefs, "useDefs", LookMode.Value);
            Scribe_Collections.Look(ref useTicks, "useTicks", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && (useDefs == null || useTicks == null || useDefs.Count != useTicks.Count))
            {
                useDefs = new List<string>();
                useTicks = new List<int>();
            }
            Scribe_Collections.Look(ref active, "active", LookMode.Deep);
            Scribe_Collections.Look(ref readyAt, "readyAt", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref requests, "requests", LookMode.Deep);
            Scribe_Values.Look(ref lastRequestTick, "lastRequestTick", -999999);
            Scribe_Collections.Look(ref threatTicks, "threatTicks", LookMode.Value);
            Scribe_Collections.Look(ref nightHours, "nightHours", LookMode.Value, LookMode.Value, ref tmpNightKeys, ref tmpNightValues);
            Scribe_Collections.Look(ref lampsOff, "lampsOff", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (nightHours == null) nightHours = new Dictionary<string, string>();
                if (lampsOff == null) lampsOff = new List<string>();
                if (threatTicks == null) threatTicks = new List<int>();
                if (active == null) active = new List<ActiveDecree>();
                active.RemoveAll(a => a?.def == null);
                if (readyAt == null) readyAt = new Dictionary<string, int>();
                if (requests == null) requests = new List<DecreeRequest>();
                requests.RemoveAll(r => r?.def == null || r.pawn == null);
            }
        }
    }

    /// <summary>Decree moods: the bad ones follow the stakes setting and the penalty slider.</summary>
    public class Thought_Decree : Thought_Situational, IExplainedThought
    {
        /// <summary>Which decree, and how long it has left.</summary>
        public string Why
        {
            get
            {
                // The decree as their own colony has it.
                var decree = DecreeDef.ForThought(def);
                var active = decree != null ? DecreeTracker.Of(pawn)?.Get(decree) : null;
                string cause = active == null ? null
                    : "CC_Cause_Decree".Translate(decree.label, TextUtil.DaysString(Mathf.Max(0, active.endTick - Find.TickManager.TicksGame))).Resolve();
                if (active != null && active.fatigue > 0)
                {
                    string key = active.forced ? "CC_Cause_DecreeForcedNote" : active.understood >= 0.1f ? "CC_Cause_DecreeAgainUnderstood" : "CC_Cause_DecreeAgainNote";
                    cause += " " + key.Translate(active.Resentment.ToStringPercent()).Resolve();
                }
                return cause;
            }
        }

        public override string Description => Causes.Append(base.Description, Why);

        private ActiveDecree Active
        {
            get
            {
                // Asked each time the mood is added up when it's a bad one: the decree is looked up once, not searched for.
                var decree = DecreeDef.ForThought(def);
                return decree != null && DecreeTracker.AnyInForce(decree) ? DecreeTracker.Of(pawn)?.Get(decree) : null;
            }
        }

        public override float MoodOffset()
        {
            float m = base.MoodOffset();
            if (m >= 0f) return m;
            return m * ColonyCouncilMod.Settings.ChosenPenaltyScale * (1f + (Active?.Resentment ?? 0f));
        }
    }

    /// <summary>How a colonist feels about the decrees in force: the thought's stages are hate, dislike, like, love.</summary>
    public class ThoughtWorker_Decree : ThoughtWorker
    {
        private DecreeDef decree;

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            var s = ColonyCouncilMod.Settings;
            if (!s.MoodEffects || !p.IsFreeNonSlaveColonist || p.DevelopmentalStage.Baby()) return ThoughtState.Inactive;
            var comp = CouncilGameComponent.Instance;
            if (comp == null) return ThoughtState.Inactive;
            if (decree == null) decree = DecreeDef.ForThought(def);
            // The decrees of their own colony.
            if (decree == null || !DecreeTracker.InForceFor(p, decree)) return ThoughtState.Inactive;
            switch (decree.ReactionOf(p))
            {
                case DecreeReaction.Hate: return ThoughtState.ActiveAtStage(0);
                case DecreeReaction.Dislike: return ThoughtState.ActiveAtStage(1);
                case DecreeReaction.Like: return ThoughtState.ActiveAtStage(2);
                case DecreeReaction.Love: return ThoughtState.ActiveAtStage(3);
                default: return ThoughtState.Inactive;
            }
        }
    }
}
