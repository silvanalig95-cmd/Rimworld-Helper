using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The heart of the mod: owns open wishes, the ambition tracker and personal touches, tells the chronicle (kept by the
    /// one history), and runs everything once per in-game hour.
    /// </summary>
    public partial class CouncilGameComponent : GameComponent
    {
        private static HashSet<string> knownPawnIds;
        private static int knownPawnIdsFrame = -1;

        /// <summary>Every pawn the game still knows (alive or dead), by ThingID. Computed once per save.</summary>
        public static HashSet<string> KnownPawnIds()
        {
            if (knownPawnIds == null || knownPawnIdsFrame != UnityEngine.Time.frameCount)
            {
                knownPawnIds = new HashSet<string>(PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead
                    .Concat(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive).Concat(People.OffMapColonists())
                    .Where(p => p != null).Select(p => p.ThingID));
                knownPawnIdsFrame = UnityEngine.Time.frameCount;
            }
            return knownPawnIds;
        }

        private static HashSet<int> knownPawnNumbers;
        private static int knownPawnNumbersFrame = -1;

        /// <summary>The same as <see cref="KnownPawnIds"/>, by thingIDNumber.</summary>
        public static HashSet<int> KnownPawnNumbers()
        {
            if (knownPawnNumbers == null || knownPawnNumbersFrame != UnityEngine.Time.frameCount)
            {
                var set = new HashSet<int>();
                foreach (var p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.ToList()) if (p != null) set.Add(p.thingIDNumber);
                foreach (var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive.ToList()) if (p != null) set.Add(p.thingIDNumber);
                foreach (var p in People.OffMapColonists()) if (p != null) set.Add(p.thingIDNumber);
                knownPawnNumbers = set;
                knownPawnNumbersFrame = UnityEngine.Time.frameCount;
            }
            return knownPawnNumbers;
        }

        /// <summary>Drops "pawnId|..." entries for pawns the game has forgotten.</summary>
        public static void PruneByPawn<V>(Dictionary<string, V> dict)
        {
            if (dict == null || dict.Count == 0) return;
            var ids = KnownPawnIds();
            foreach (var k in dict.Keys.Where(k =>
                     {
                         int i = k?.IndexOf('|') ?? -1;
                         return i <= 0 || !ids.Contains(k.Substring(0, i));
                     }).ToList())
                dict.Remove(k);
        }

        public List<Wish> wishes = new List<Wish>();
        /// <summary>
        /// An older save's chronicle, read on load and taken into the history (World/Ledger/History.cs, where every line
        /// already was or is now); never saved again. The chronicle shown is the history's view (<see cref="Chronicle"/>).
        /// </summary>
        public List<ChronicleEntry> chronicle = new List<ChronicleEntry>();
        /// <summary>Pregnancies already told to the family (their hediff's load id; Social/FamilyLife.cs).</summary>
        public List<int> expectingTold = new List<int>();
        /// <summary>Children the council was asked about, who raises them (thing ids; Social/FamilyGuardians.cs).</summary>
        public List<int> guardianAsked = new List<int>();
        /// <summary>Couples the council was asked about, whether they take one name (their pair key; Social/FamilyNames.cs).</summary>
        public List<string> sharedNameAsked = new List<string>();
        /// <summary>Who the council was asked about moving on, and why (keys; Social/MovingOn.cs).</summary>
        public List<string> movingOnAsked = new List<string>();
        /// <summary>Those the council kept from moving on, and what it owes them (Social/MovingOnHeld.cs).</summary>
        public List<HeldBack> movingOnHeld = new List<HeldBack>();
        /// <summary>Those who joined from a Hospitality visit, whose family may come to ask for them back (Integrations/GuestWill.cs).</summary>
        /// <summary>An older save's guest kin, read on load and moved into the world ledger (Claim ties: GuestKin).</summary>
        private List<GuestKin> oldGuestKin;
        /// <summary>Weddings the council planned with the couple, and which couples it asked (Social/WeddingPlans.cs).</summary>
        public List<WeddingPlan> weddingPlans = new List<WeddingPlan>();
        public List<string> weddingAsked = new List<string>();
        /// <summary>The colony's next steps: the plan and what the council proposes (Building/NextSteps.cs).</summary>
        public List<NextStep> nextSteps = new List<NextStep>();
        public PersonalTouchTracker touches = new PersonalTouchTracker();
        public StandingTracker standings = new StandingTracker();
        public AnnalsTracker annals = new AnnalsTracker();
        /// <summary>The council's automations, each its own switch (Building/Automations.cs).</summary>
        public AutomationTracker automations = new AutomationTracker();
        /// <summary>Lines being laid again under the walls, their old ones to take up once the new stand (Building/LineRoutes.cs).</summary>
        public LineRelayTracker relays = new LineRelayTracker();
        /// <summary>What the colony used and made over the last few days, for the chains' rates (Building/ColonyUse.cs).</summary>
        public ColonyUse use = new ColonyUse();
        /// <summary>The council's suggestions: what was set aside with "Not this", and the steps done with their undo and check (Building/Suggest/).</summary>
        public SuggestTracker suggest = new SuggestTracker();
        /// <summary>Building ahead: the rooms placed and followed in stages, and the most laid up at once lately (Building/BuildProjects.cs).</summary>
        public BuildAheadTracker buildAhead = new BuildAheadTracker();
        /// <summary>The last year since the landing a year's letter was written for (World/YearLetter.cs).</summary>
        public int yearLetterLast;
        public EpithetTracker epithets = new EpithetTracker();
        public JournalTracker journals = new JournalTracker();
        public SocialWeb social = new SocialWeb();
        public DreamTracker dreams = new DreamTracker();
        public AspirationTracker aspirations = new AspirationTracker();
        public SecretTracker secrets = new SecretTracker();
        public VendettaTracker vendettas = new VendettaTracker();
        public QuirkTracker quirks = new QuirkTracker();
        public LegacyTracker legacy = new LegacyTracker();
        public EncounterTracker encounters = new EncounterTracker();
        public NemesisTracker nemeses = new NemesisTracker();
        public PetTracker pets = new PetTracker();
        /// <summary>The herd's year and the wild beast that stays (Animals/HerdStory.cs, Animals/ResidentBeast.cs).</summary>
        /// <summary>One per colony (stage 0, step 7b), kept by the council's rules (ColonyBook): an old save's are the seat's.</summary>
        public List<HerdStory> herds = new List<HerdStory>();
        public List<ResidentBeast> beasts = new List<ResidentBeast>();

        /// <summary>The herd's year of the colony of this map (the seat's for a map that isn't a home).</summary>
        public HerdStory HerdOf(Map map)
        {
            herds ??= new List<HerdStory>();
            return ColonyBook.Entry(herds, map, () => new HerdStory());
        }

        /// <summary>The beast that stays on the land of the colony of this map (the seat's for a map that isn't a home).</summary>
        public ResidentBeast BeastOf(Map map)
        {
            beasts ??= new List<ResidentBeast>();
            return ColonyBook.Entry(beasts, map, () => new ResidentBeast());
        }
        public AutonomyTracker autonomy = new AutonomyTracker();
        public HappeningTracker happenings = new HappeningTracker();
        /// <summary>Everyday pressures: the same meal, the same work, someone away, crowded rooms, half-built work.</summary>
        public PressureTracker pressures = new PressureTracker();
        /// <summary>A Rimfolk scenario's stakes (its enemy, debt, families...) have been set up for this game.</summary>
        public bool scenarioSetUp;
        /// <summary>The "Fungus diet" food policy has been made for this game (Integrations/FungusDiet.cs): never made twice.</summary>
        public bool fungusDietMade;
        /// <summary>The colony's era, set by hand in the mod settings or detected (Auto). Saved with each colony.</summary>
        public EraMode era = EraMode.Auto;
        // The colony's character, one per colony: Character/ColonyCharacters.cs (character is the seat's).
        public int nextWishId = 1;
        /// <summary>Animals the colony has tamed, ever (Wishes/Tamings.cs).</summary>
        public int animalsTamed;
        /// <summary>1 once tamings are counted (an older save's open taming wish and goal count from its load).</summary>
        public int tamingsVersion = 1;
        /// <summary>
        /// 1 once the meal bills already queued have fungus unticked (Integrations/FungusMeals.cs): an older save's on its
        /// first load, a new game's (none yet) at its start.
        /// </summary>
        public int fungusBillsVersion;

        /// <summary>1: the vegetarian and carnivore simple meals were let in wherever simple meals are (DietMeals.AllowWhereSimple).</summary>
        public int dietMealsVersion;
        /// <summary>1: the shelves already built took PokéWorld's items where they take the whole of their kind (PokeWorldShelves.AllowOnBuilt).</summary>
        public int pokeShelvesVersion;
        /// <summary>The medics Rimfolk set a medicine stock for ("id|def|count"), and those the player took over (count -1): Health/MedicKits.cs.</summary>
        public List<string> medicKits = new List<string>();

        private Dictionary<string, int> cooldowns = new Dictionary<string, int>();
        /// <summary>Recent wishes colony-wide (defName and tick), so the same wish doesn't come round again and again.</summary>
        private List<string> recentWishDefs = new List<string>();
        private List<int> recentWishTicks = new List<int>();
        private HashSet<string> everWished = new HashSet<string>();
        private List<string> tmpKeys;
        private List<int> tmpValues;

        private const int HourTicks = 2500;

        private static CouncilGameComponent cachedInstance;
        private static Game cachedGame;

        /// <summary>The component of the current game (looked up once per game; thought workers ask a lot).</summary>
        public static CouncilGameComponent Instance
        {
            get
            {
                var game = Current.Game;
                if (game == null) return null;
                if (cachedGame != game || cachedInstance == null)
                {
                    cachedInstance = game.GetComponent<CouncilGameComponent>();
                    cachedGame = game;
                }
                return cachedInstance;
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            // A loaded save that changed Rimfolk's settings: written to the settings file and applied again once the load is done.
            SettingsInSave.Loaded();
            // A pawn left with a job of no kind by an older version (the map grey while time ran, the pawn drawn as its name only): back to choosing a job.
            try
            {
                JobGuard.Repair();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("mending pawns' jobs at load", e);
            }
            // A different game: forget what the last one knew about tech and research, and the last game's people.
            Avail.ResetCache();
            MoodsPanel.Reset();
            StoryView.Reset();
            // The cards, the way back and the drawers named the last game's things.
            Cards.Reset();
            Nav.Reset();
            Drawer.Reset();
            Previews.Hide();
            // The region's lens and modes, and the lens's model of the last game's places.
            RegionView.Reset();
            LensModel.Dirty();
            SocialColumn.Reset();
            Bonds.ResetCaches();
            // What each speaker said lately was the last game's people's (a speaker's journal is read again from this game).
            Flavor.Memory.ForgetSpeakers();
            FightSides.Clear();
            CultureView.Reset();
            UiCache.Clear();
            InteractionWorker_Moment.Reset();
            Interplay.Reset();
            Together.Reset();
            FamilyYears.Reset();
            Family.Reset();
            Guardians.Reset();
            Inheritance.Reset();
            FamilyNames.Reset();
            FamilyBonds.Reset();
            LifeRisks.Reset();
            MarketGuests.Reset();
            GoalRewards.Reset();
            GuestWill.Reset();
            GuestCheck.Reset();
            WeaponLive.Reset();
            ApparelLive.Reset();
            PlayStrangers.Reset();
            Guests.ForgetLastGame();
            // Lean/: the map facts and every def kept by name are worked out again for this game.
            MapFacts.Clear();
            DefRefs.ResetAll();
            cachedInstance = this;
            cachedGame = Current.Game;
            // A milestone memory shrunk or shortened before it counted in full is set right (Moods/Milestone.cs).
            try
            {
                Milestone.Restore();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("milestone memories", e);
            }
            // A save from before other meal bills started with fungus unticked: the bills already queued get it unticked once.
            if (fungusBillsVersion < 1)
            {
                fungusBillsVersion = 1;
                try
                {
                    FungusMeals.UntickQueued();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("fungus on queued meal bills", e);
                }
            }
            // A save from before the vegetarian and carnivore simple meals: every policy, shelf and stockpile that takes simple meals takes them.
            if (dietMealsVersion < 1)
            {
                dietMealsVersion = 1;
                try
                {
                    DietMeals.AllowWhereSimple();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("vegetarian and carnivore simple meals in older policies and storage", e);
                }
            }
            // A save from before PokéWorld's items were placed beside the game's own: the shelves already built take them (once).
            PokeShelvesOnce();
            // Rimfolk's groups an older version left with nobody in them, ticking for good: ended now (Lean/Lords.cs).
            Safe("empty groups left in the save", () => Lords.Sweep());
            // An older save's ties (grudges, guest kin, the scenario's debt) go into the world ledger, now the homes are known.
            try
            {
                happenings?.MoveToLedger();
                MoveToLedger();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving an older save's ties into the world ledger", e);
            }
        }

        /// <summary>
        /// Once a save, while PokéWorld's items are placed (Integrations/PokeWorldShelves.cs): the shelves already built that
        /// take the whole of a kind take PokéWorld's items of it. At load, or when the setting is switched on in a game.
        /// </summary>
        public void PokeShelvesOnce()
        {
            if (pokeShelvesVersion >= 1 || !PokeWorldShelves.Applied) return;
            pokeShelvesVersion = 1;
            Safe("PokéWorld's items on the shelves already built", () => PokeWorldShelves.AllowOnBuilt());
        }

        private static CouncilSettings Settings => ColonyCouncilMod.Settings;

        public CouncilGameComponent(Game game)
        {
            // Before the save's pawns load, so none of them is read from the last game's guest records.
            Guests.ForgetLastGame();
        }

        /// <summary>An older save's guest kin, moved into the world ledger (GuestWill.cs, GuestKin).</summary>
        private void MoveToLedger()
        {
            if (oldGuestKin != null) GuestKin.Adopt(oldGuestKin);
            oldGuestKin = null;
            // The grant of land of a "beholden" start (its deed stays the people's memory; the fealty is the ledger's).
            ScenPart_CouncilBeholden.MoveToLedger();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Rimfolk's settings, kept in each save and put in force as it loads, before anything of the colony's is read (SettingsInSave.cs).
            SettingsInSave.Expose();
            if (Scribe.mode == LoadSaveMode.Saving) PruneCooldowns();
            Scribe_Collections.Look(ref wishes, "wishes", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.Saving) Scribe_Collections.Look(ref chronicle, "chronicle", LookMode.Deep);
            Scribe_Collections.Look(ref expectingTold, "expectingTold", LookMode.Value);
            Scribe_Collections.Look(ref guardianAsked, "guardianAsked", LookMode.Value);
            Scribe_Collections.Look(ref sharedNameAsked, "sharedNameAsked", LookMode.Value);
            Scribe_Collections.Look(ref movingOnAsked, "movingOnAsked", LookMode.Value);
            Scribe_Collections.Look(ref movingOnHeld, "movingOnHeld", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.Saving) Scribe_Collections.Look(ref oldGuestKin, "guestKin", LookMode.Deep);
            Scribe_Collections.Look(ref weddingPlans, "weddingPlans", LookMode.Deep);
            Scribe_Collections.Look(ref weddingAsked, "weddingAsked", LookMode.Value);
            Scribe_Collections.Look(ref nextSteps, "nextSteps", LookMode.Deep);
            Scribe_Deep.Look(ref touches, "touches");
            Scribe_Deep.Look(ref standings, "standings");
            Scribe_Deep.Look(ref annals, "annals");
            Scribe_Deep.Look(ref automations, "automations");
            Scribe_Deep.Look(ref relays, "relays");
            Scribe_Deep.Look(ref use, "use");
            Scribe_Deep.Look(ref suggest, "suggest");
            Scribe_Deep.Look(ref buildAhead, "buildAhead");
            Scribe_Values.Look(ref yearLetterLast, "yearLetterLast");
            Scribe_Deep.Look(ref epithets, "epithets");
            Scribe_Deep.Look(ref journals, "journals");
            // Offices, decrees, ambitions and dilemmas: one council per colony (ColonyState.cs).
            ExposeColonies();
            Scribe_Deep.Look(ref social, "social");
            Scribe_Deep.Look(ref dreams, "dreams");
            Scribe_Deep.Look(ref aspirations, "aspirations");
            Scribe_Deep.Look(ref secrets, "secrets");
            Scribe_Deep.Look(ref vendettas, "vendettas");
            Scribe_Deep.Look(ref quirks, "quirks");
            Scribe_Deep.Look(ref legacy, "legacy");
            Scribe_Deep.Look(ref encounters, "encounters");
            Scribe_Deep.Look(ref nemeses, "nemeses");
            Scribe_Deep.Look(ref pets, "pets");
            Scribe_Collections.Look(ref herds, "herds", LookMode.Deep);
            Scribe_Collections.Look(ref beasts, "beasts", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                // A save from before there was one per colony: its herd's year and its beast are the seat's.
                if (herds == null)
                {
                    HerdStory oldHerd = null;
                    Scribe_Deep.Look(ref oldHerd, "herd");
                    herds = new List<HerdStory>();
                    if (oldHerd != null) herds.Add(oldHerd);
                }
                if (beasts == null)
                {
                    ResidentBeast oldBeast = null;
                    Scribe_Deep.Look(ref oldBeast, "beast");
                    beasts = new List<ResidentBeast>();
                    if (oldBeast != null) beasts.Add(oldBeast);
                }
            }
            Scribe_Deep.Look(ref autonomy, "autonomy");
            Scribe_Deep.Look(ref happenings, "happenings");
            Scribe_Deep.Look(ref pressures, "pressures");
            Scribe_Deep.Look(ref kept, "kept");
            Scribe_Values.Look(ref scenarioSetUp, "scenarioSetUp");
            Scribe_Values.Look(ref fungusDietMade, "fungusDietMade");
            ExposeWelcome();
            // The record of the start, while another landing site is offered (Colonies/LandingRecord.cs).
            ExposeLanding();
            // Colony life's try-outs, readings, the year's aims and the record keeper (ColonyLife/LifeBook.cs).
            ExposeLife();
            // Colony life's variety, part 2: customs' first askers, the promises' season, toys, the giving day (LifeVariety/).
            ExposeLifeVariety();
            Scribe_Collections.Look(ref history, "history", LookMode.Deep);
            Scribe_Values.Look(ref era, "era", EraMode.Auto);
            if (Scribe.mode == LoadSaveMode.Saving) lastAtHome.RemoveAll(kv => kv.Key == null || kv.Key.Dead || kv.Key.Discarded);
            Scribe_Collections.Look(ref lastAtHome, "lastAtHome", LookMode.Reference, LookMode.Value, ref tmpHomePawns, ref tmpHomeTicks);
            // Each colony's character: the seat's as "character", as always; the others' only when there are any.
            ExposeCharacters();
            Scribe_Values.Look(ref nextWishId, "nextWishId", 1);
            Scribe_Values.Look(ref animalsTamed, "animalsTamed");
            Scribe_Values.Look(ref tamingsVersion, "tamingsVersion");
            Scribe_Values.Look(ref fungusBillsVersion, "fungusBillsVersion");
            Scribe_Values.Look(ref dietMealsVersion, "dietMealsVersion");
            Scribe_Values.Look(ref pokeShelvesVersion, "pokeShelvesVersion");
            Scribe_Collections.Look(ref medicKits, "medicKits", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) medicKits ??= new List<string>();
            Scribe_Collections.Look(ref cooldowns, "cooldowns", LookMode.Value, LookMode.Value, ref tmpKeys, ref tmpValues);
            Scribe_Collections.Look(ref recentWishDefs, "recentWishDefs", LookMode.Value);
            Scribe_Collections.Look(ref recentWishTicks, "recentWishTicks", LookMode.Value);
            Scribe_Collections.Look(ref everWished, "everWished", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (wishes == null) wishes = new List<Wish>();
                // A save from before tamings were counted: an open wish or goal for a new animal counts from now.
                if (tamingsVersion < 1)
                {
                    tamingsVersion = 1;
                    foreach (var w in wishes)
                        if (w?.def?.Worker is WishWorker_Companion) w.baseline = 0f;
                    foreach (var c in colonies)
                    {
                        var a = c.ambitions?.active;
                        if (a?.def?.goals != null && a.baselines != null)
                            for (int i = 0; i < a.def.goals.Count && i < a.baselines.Count; i++)
                                if (a.def.goals[i] is Goal_Animals) a.baselines[i] = 0f;
                    }
                }
                if (chronicle == null) chronicle = new List<ChronicleEntry>();
                if (expectingTold == null) expectingTold = new List<int>();
                if (guardianAsked == null) guardianAsked = new List<int>();
                if (sharedNameAsked == null) sharedNameAsked = new List<string>();
                if (movingOnAsked == null) movingOnAsked = new List<string>();
                movingOnHeld ??= new List<HeldBack>();
                movingOnHeld.RemoveAll(h => h?.pawn == null || h.kind == null);
                oldGuestKin?.RemoveAll(k => k?.pawn == null || k.faction == null);
                weddingPlans ??= new List<WeddingPlan>();
                weddingPlans.RemoveAll(w => w?.a == null || w.b == null);
                weddingAsked ??= new List<string>();
                nextSteps ??= new List<NextStep>();
                nextSteps.RemoveAll(s => s == null || s.key.NullOrEmpty());
                chronicle.RemoveAll(e => e == null);
                if (cooldowns == null) cooldowns = new Dictionary<string, int>();
                if (recentWishDefs == null || recentWishTicks == null || recentWishDefs.Count != recentWishTicks.Count)
                {
                    recentWishDefs = new List<string>();
                    recentWishTicks = new List<int>();
                }
                if (everWished == null) everWished = new HashSet<string>();
                if (touches == null) touches = new PersonalTouchTracker();
                if (standings == null) standings = new StandingTracker();
                if (annals == null) annals = new AnnalsTracker();
                if (automations == null) automations = new AutomationTracker();
                if (relays == null) relays = new LineRelayTracker();
                use ??= new ColonyUse();
                suggest ??= new SuggestTracker();
                buildAhead ??= new BuildAheadTracker();
                if (epithets == null) epithets = new EpithetTracker();
                if (journals == null) journals = new JournalTracker();
                if (social == null) social = new SocialWeb();
                if (dreams == null) dreams = new DreamTracker();
                if (aspirations == null) aspirations = new AspirationTracker();
                if (secrets == null) secrets = new SecretTracker();
                if (vendettas == null) vendettas = new VendettaTracker();
                if (quirks == null) quirks = new QuirkTracker();
                if (legacy == null) legacy = new LegacyTracker();
                if (encounters == null) encounters = new EncounterTracker();
                if (nemeses == null) nemeses = new NemesisTracker();
                if (pets == null) pets = new PetTracker();
                herds ??= new List<HerdStory>();
                herds.RemoveAll(h => h == null);
                beasts ??= new List<ResidentBeast>();
                beasts.RemoveAll(b => b == null);
                if (autonomy == null) autonomy = new AutonomyTracker();
                if (happenings == null) happenings = new HappeningTracker();
                if (pressures == null) pressures = new PressureTracker();
                if (kept == null) kept = new KeptTracker();
                if (history == null) history = new List<DaySample>();
                history.RemoveAll(h => h == null);
                if (lastAtHome == null) lastAtHome = new Dictionary<Pawn, int>();
                lastAtHome.RemoveAll(kv => kv.Key == null);
                // A wish about a thing whose mod was removed can't be granted any more: let it go without a word.
                wishes.RemoveAll(w => w == null || w.def == null || w.pawn == null || w.thingLost);
            }
        }

        public override void GameComponentTick()
        {
            int t = Find.TickManager.TicksGame;
            // Something was just built (a Harmony hook tells us): see right away whether it makes a wish come true.
            if (builtSomething && t % 30 == 0)
            {
                builtSomething = false;
                Safe("wishes after building", GrantFulfilledWishes);
            }
            // A called council meeting: its start time, reminder, sleepers being fetched and anyone drafted away. One already
            // under way is looked after even if ambitions were just turned off, so nobody is left in it against the player.
            // Each colony's own (ColonyState.cs); one that lost its home lets its meeting go here.
            if (t % 60 == 23)
                for (int i = 0; i < colonies.Count; i++)
                {
                    var amb = colonies[i].ambitions;
                    if (amb.meeting != null && (Settings.enableAmbitions || amb.meeting.Started)) Safe("council meeting", () => amb.MeetingTick(this));
                }
            // The hour's work in four parts and the day's in two, each on its own tick of the hour (Sched), in the order
            // they always ran, so no single tick carries all of it.
            // Each part is timed for Rimfolk's clock (Lean/PassClock.cs), which changes nothing it does.
            if (Settings.quirks && Sched.Every(t, Sched.RareTicks, Sched.RareSmoke))
                using (PassClock.Time(Pass.RareSmoke))
                    Safe("light sleepers", QuirkMoments.Smoke);
            int hourTick = t % HourTicks;
            if (hourTick == Sched.CouncilWishes)
            {
                using (PassClock.Time(Pass.CouncilWishes)) HourlyWishes();
            }
            else if (hourTick == Sched.CouncilDayFirst)
            {
                if (Sched.FirstHourOfDay(t))
                    using (PassClock.Time(Pass.CouncilDayFirst))
                        Safe("daily", DailyFirst);
            }
            else if (hourTick == Sched.CouncilDaySecond)
            {
                if (Sched.FirstHourOfDay(t))
                    using (PassClock.Time(Pass.CouncilDaySecond))
                        Safe("daily", DailySecond);
            }
            else if (hourTick == Sched.CouncilLife)
            {
                using (PassClock.Time(Pass.CouncilLife)) HourlyLife();
                if (t / HourTicks % MedicKits.EveryHours == 0) Safe("medics' medicine", () => MedicKits.Update(this));
            }
            else if (hourTick == Sched.CouncilPeople)
            {
                using (PassClock.Time(Pass.CouncilPeople)) HourlyPeople();
            }
            else if (hourTick == Sched.CouncilEvents)
            {
                using (PassClock.Time(Pass.CouncilEvents)) HourlyEvents();
            }
        }

        [Unsaved] private bool builtSomething;

        // When each colonist was last at home (for homecomings: a stop at a site on the way doesn't reset it).
        private Dictionary<Pawn, int> lastAtHome = new Dictionary<Pawn, int>();
        private List<Pawn> tmpHomePawns;
        private List<int> tmpHomeTicks;

        /// <summary>How long since this colonist was last on a home map, or -1 if unknown.</summary>
        public int AwayTicks(Pawn p) => p != null && lastAtHome.TryGetValue(p, out int t) ? Find.TickManager.TicksGame - t : -1;

        private void NoteWhoIsHome()
        {
            int now = Find.TickManager.TicksGame;
            foreach (var map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                foreach (var p in map.mapPawns.FreeColonistsSpawned) lastAtHome[p] = now;
            }
        }

        /// <summary>Construction just finished (from Patch_ConstructionDone).</summary>
        public void Notify_Constructed() => builtSomething = true;

        /// <summary>Grants every open wish that is now fulfilled; the rest waits for the hourly upkeep.</summary>
        private void GrantFulfilledWishes()
        {
            if (!Settings.enableWishes) return;
            foreach (var w in wishes.Where(x => x.state == WishState.Open).ToList())
            {
                var home = w.Beneficiary?.MapHeld;
                if (home == null || !home.IsPlayerHome || w.def == null) continue;
                bool fulfilled;
                try
                {
                    fulfilled = w.Worker.StillValid(w) && w.Worker.IsFulfilled(w);
                }
                catch
                {
                    fulfilled = false;
                }
                if (fulfilled) Grant(w);
            }
        }

        // The council's hour, in the order it has always run (the day's two halves come between the first part and the
        // second, on the first hour of each day), spread over the hour (Sched).

        private void HourlyWishes()
        {
            // Fights and deaths first, while the dead still have their bonds and goals on record.
            Safe("battles", () => social.Hourly(this));
            Safe("bonds", Bonds.Hourly);
            Safe("losses", () => vendettas.Hourly(this));
            // Each colony's council in turn, in the order the homes were founded (ColonyState.cs).
            foreach (var c in ColonyState.Ticking()) Safe("decrees", () => c.decrees.Hourly(this));
            Safe("wish upkeep", UpdateWishes);
            if (Settings.enableWishes) Safe("promises kept", () => kept.Hourly(this));
            if (Settings.enableWishes) Safe("event wishes", CheckTriggers);
            if (Settings.enableWishes) Safe("wish generation", () => TryGenerateWish(false));
        }

        private void HourlyLife()
        {
            var councils = ColonyState.Ticking();
            if (Settings.enableAmbitions)
                foreach (var c in councils) Safe("ambitions", () => c.ambitions.HourlyTick(this));
            if (Settings.enablePersonalTouches) Safe("personal touches", () => touches.HourlyTick(this));
            foreach (var c in councils) Safe("dilemmas", c.dilemmas.Hourly);
            Safe("annals", () => annals.Hourly(this));
            Safe("dreams", () => dreams.Hourly(this));
            Safe("quirks", quirks.Hourly);
            Safe("habit bubbles", HabitBubbles.Hourly);
            // A cup for one who is ill (Immersion/SickCup.cs).
            Safe("a cup for the sick", SickCup.Hourly);
            // The bees told of a death or someone new (Immersion/TellingBees.cs).
            Safe("telling the bees", TellingBees.Hourly);
            // The giving day under way (LifeVariety/GivingDay.cs).
            Safe("colony life, part 2", () => LifeVariety.Hourly(this));
            // The colony's names for its places: graves, gatherings by a tree, a flood, places gone, supper talk (Places/PlaceNames.cs).
            Safe("names for places", PlaceNames.Hourly);
        }

        private void HourlyPeople()
        {
            Safe("nemeses", () => nemeses.Hourly(this));
            Safe("pets", () => pets.Hourly(this));
            Safe("interplay", () => Interplay.Hourly(this));
            if (PokeWorldLink.Active) Safe("pokeworld", () => PokeWorldLink.Hourly(this));
            // Alpha Skills' forbidden passion on a skill someone can never work at: only its mood, so it is cleared.
            if (ForbiddenPassions.Active) Safe("forbidden passions", ForbiddenPassions.Hourly);
            Safe("animal life", () => AnimalLife.Hourly(this));
            // A fed hunter of the colony's out after small game now and then (Animals/PetHunts.cs).
            Safe("pets hunting", PetHunts.Hourly);
            Safe("autonomy", () => autonomy.Hourly(this));
            Safe("who is home", NoteWhoIsHome);
            // Which home is whose (the last home each lived on for a day), and a home founded or lost (Lean/Homes.cs).
            Safe("homes", Homes.Hourly);
            // A fresh start under way: a caravan at the place asked to settle, the new colony noticed, what comes after (Colonies/Foundings.cs).
            Safe("foundings", Foundings.Hourly);
            // The record of the start let go once its first days are over (Colonies/Landing.cs).
            Safe("landing", () => Landing.Expire(this));
            Safe("tamings", () => Tamings.Hourly(this));
            Safe("everyday pressures", () => pressures.Hourly(this));
            Safe("social events", () => SocialEvents.Hourly(this));
            // Banishment by the council: a word said face to face, someone sent away told, gathering their things, walking out (Social/Banishment.cs).
            Safe("banishment", () => BanishTracker.Hourly(this));
            // An election under way: the campaign, the hustings, polling day and the count (Offices/OfficesElection.cs).
            foreach (var c in ColonyState.Ticking())
                if (c.offices.election != null) Safe("election", () => c.offices.ElectionHourly(this));
            // Moments waiting for two people to be together (Social/Together.cs).
            Safe("together", () =>
            {
                secrets.Rewait(this);
                Together.Hourly(this);
            });
            Safe("family", () => Family.Hourly(this));
            Safe("next steps", () => NextSteps.Hourly(this));
            Safe("automations", () => automations.Hourly(this));
            Safe("suggestions", Ahead.Hourly);
            Safe("lines under the walls", () => relays.Hourly(this));
            // Books being read, benches worked in the dark, coming in soaked (Lives/LifeNew.cs).
            Safe("life moments", () => LifeNewTracker.Hourly(this));
            // What was done with outsiders: good words carried home, favours brought, bonds fading (Outsiders/).
            Safe("outsiders", () => OutsiderBook.Instance?.Hourly());
        }

        private void HourlyEvents()
        {
            Safe("encounters", () => encounters.Hourly(this));
            Safe("world events", () => happenings.Hourly(this));
        }

        /// <summary>A dream leaves someone wanting something: raises that wish if it makes sense for them now.</summary>
        public Wish TryWishFromDream(Pawn p, WishDef def)
        {
            // Their own colony's decrees and its share of the wishes (ColonyState.cs).
            var colony = ColonyState.Of(p);
            // A retired wish (weight 0, kept loadable for old saves) never comes, not from a dream either.
            if (!Settings.enableWishes || def == null || def.weight <= 0f || (colony?.decrees ?? decrees).SuspendsWishes || OpenWishBy(p) != null || OnCooldown(p, def) || !CanVoiceWishes(p)) return null;
            if (OpenWishCount(colony) >= Settings.maxOpenWishes + 1) return null;
            var c = SafeCandidates(def, p).OrderByDescending(x => x.weight).FirstOrDefault();
            if (c == null) return null;
            var w = CreateWish(def, p, p, c, "dream");
            string line = Flavor.FromPool("Council_Pool_DreamWish", p, w, w?.tone);
            if (w != null && !line.NullOrEmpty()) w.quote = w.Format(line) + " " + w.quote;
            return w;
        }

        private static void Safe(string context, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce(context, e);
            }
        }

        // ================= Queries =================

        public IEnumerable<Wish> OpenWishes => wishes.Where(w => w.state == WishState.Open);

        /// <summary>
        /// The open wishes of one colony's people (those who asked), for the cap on how many wait at once, which is each
        /// colony's own; every colony's with none given. A petition of several counts once (Wishes/Petitions.cs).
        /// </summary>
        public int OpenWishCount(ColonyState colony)
        {
            int n = 0;
            for (int i = 0; i < wishes.Count; i++)
            {
                var w = wishes[i];
                if (w.state == WishState.Open && (colony == null || colony.Has(w.pawn)) && LeadsPetition(w)) n++;
            }
            return n;
        }

        public Wish OpenWishBy(Pawn p)
        {
            for (int i = 0; i < wishes.Count; i++)
            {
                var w = wishes[i];
                if (w.state == WishState.Open && w.pawn == p) return w;
            }
            return null;
        }

        public Wish OpenWishInvolving(Pawn p)
        {
            for (int i = 0; i < wishes.Count; i++)
            {
                var w = wishes[i];
                if (w.state == WishState.Open && w.Involves(p)) return w;
            }
            return null;
        }

        /// <summary>
        /// A line told for the chronicle, through the teller (<see cref="Tell.Chronicle"/>): written into the world's one
        /// history, which keeps it by its own rules (World/Ledger/History.cs); the chronicle shown is the history's view of
        /// the colony (<see cref="Chronicle"/>).
        /// </summary>
        public void AddChronicle(ChronicleEntry entry) => Tell.Chronicle(entry);

        // ================= Eligibility =================

        public static bool CanVoiceWishes(Pawn p)
        {
            if (p == null || p.Dead || !p.Spawned || p.Map == null || !p.Map.IsPlayerHome) return false;
            if (!p.IsFreeNonSlaveColonist || p.IsQuestLodger()) return false;
            if (!People.HasInnerLife(p)) return false;
            if (p.DevelopmentalStage.Baby()) return false;
            if (p.InMentalState || p.Downed || p.Drafted) return false;
            if (MapFacts.DangerOf(p.Map) == StoryDanger.High) return false;
            return true;
        }

        private static bool StillColonist(Pawn p) =>
            p != null && !p.Dead && !p.Destroyed && p.IsColonist && !p.IsSlaveOfColony;

        // ================= Cooldowns =================

        private static string CooldownKey(Pawn p, WishDef def) => p.ThingID + "|" + def.defName;

        private bool OnCooldown(Pawn p, WishDef def)
        {
            // While something they were given is missing (the grace period), they don't ask for it again (Wishes/Kept.cs).
            return (cooldowns.TryGetValue(CooldownKey(p, def), out int until) && until > Find.TickManager.TicksGame) || kept.Blocks(p, def);
        }

        private void SetCooldown(Pawn p, WishDef def, float factor = 1f)
        {
            if (p == null || def == null) return;
            cooldowns[CooldownKey(p, def)] = Find.TickManager.TicksGame + (int)(def.cooldownDays * factor * GenDate.TicksPerDay);
        }

        private void PruneCooldowns()
        {
            if (cooldowns == null) return;
            int now = Find.TickManager?.TicksGame ?? 0;
            foreach (var k in cooldowns.Where(kv => kv.Value < now).Select(kv => kv.Key).ToList())
                cooldowns.Remove(k);
        }

        // ================= Generation =================

        private struct Option
        {
            public WishDef def;
            public Pawn requester;
            public Pawn beneficiary;
            public WishCandidate candidate;
            public Wish petitionTarget;
            public float weight;
        }

        /// <summary>
        /// Rolls for a new wish in each colony, with its own people, its own decrees and its own cap (or forces one, in
        /// <paramref name="colony"/>, or <paramref name="onlyFrom"/>'s). Returns the new wish, if any (the first colony's).
        /// </summary>
        public Wish TryGenerateWish(bool force, Pawn onlyFrom = null, ColonyState colony = null)
        {
            if (colony != null || onlyFrom != null) return TryGenerateWishIn(force, onlyFrom, colony ?? ColonyState.Of(onlyFrom));
            Wish made = null;
            foreach (var c in ColonyState.Ticking())
            {
                var w = TryGenerateWishIn(force, null, c);
                made ??= w;
            }
            return made;
        }

        private Wish TryGenerateWishIn(bool force, Pawn onlyFrom, ColonyState colony)
        {
            var s = Settings;
            // Let a new colony settle in before anyone starts asking for things.
            if (!force && Find.TickManager.TicksGame < GenDate.TicksPerDay * 3) return null;
            if (!force && (colony?.decrees ?? decrees).SuspendsWishes) return null;
            var pawns = PawnsFinder.AllMaps_FreeColonistsSpawned.Where(p => CanVoiceWishes(p) && (colony == null || colony.Has(p))).ToList();
            if (pawns.Count == 0) return null;
            if (!force && !Rand.Chance(Standards.WishRateFactor(pawns) / (Mathf.Max(0.25f, s.daysBetweenWishes) * 24f))) return null;
            if (OpenWishCount(colony) >= s.maxOpenWishes && !force) return null;

            var options = new List<Option>();
            // Each roll asks every wish about every colonist; remember the answers so kind colonists speaking up
            // for others don't ask again, and work out how fresh each wish is only once.
            var memo = new Dictionary<(WishDef, Pawn), List<WishCandidate>>();
            List<WishCandidate> Candidates(WishDef def, Pawn p)
            {
                if (!memo.TryGetValue((def, p), out var list)) memo[(def, p)] = list = SafeCandidates(def, p).ToList();
                return list;
            }
            var novelty = new Dictionary<WishDef, float>();
            foreach (var requester in pawns)
            {
                if (onlyFrom != null && requester != onlyFrom) continue;
                if (OpenWishBy(requester) != null) continue;
                float personal = PersonalityFactor(requester) * TrustFactor(requester);

                foreach (var def in DefDatabase<WishDef>.AllDefsListForReading)
                {
                    if (OnCooldown(requester, def)) continue;
                    if (!novelty.TryGetValue(def, out float fresh)) novelty[def] = fresh = Novelty(def);
                    // Feelings and the heart's needs nudge toward what answers them (at most half again; Heart/).
                    float defFactor = def.weight * personal * CategoryFactor(requester, def) * kept.Fresh(requester, def, fresh) * Heart.WishFactor(requester, def)
                                      * Interplay.WishFactor(requester, def);
                    if (defFactor <= 0f) continue;
                    foreach (var c in Candidates(def, requester))
                    {
                        AddOption(options, def, requester, requester, c, defFactor, colony);
                    }
                }

                // Kind colonists speak up for others.
                if (s.wishesForOthers && requester.story?.traits != null && requester.story.traits.HasTrait(TraitDefOf.Kind))
                {
                    foreach (var other in pawns)
                    {
                        if (other == requester || OpenWishInvolving(other) != null) continue;
                        foreach (var def in DefDatabase<WishDef>.AllDefsListForReading)
                        {
                            // A retired wish (weight 0, kept loadable for old saves) is never asked for.
                            if (!def.allowForOthers || def.weight <= 0f || OnCooldown(other, def)) continue;
                            foreach (var c in Candidates(def, other))
                            {
                                AddOption(options, def, requester, other, c, def.weight * 0.5f, colony);
                            }
                        }
                    }
                }
            }

            if (options.Count == 0) return null;
            var pick = options.RandomElementByWeight(o => o.weight);
            if (pick.petitionTarget != null)
            {
                CoSign(pick.petitionTarget, pick.requester);
                return pick.petitionTarget;
            }
            return CreateWish(pick.def, pick.requester, pick.beneficiary, pick.candidate);
        }

        /// <summary>
        /// Variety: a wish the colony has heard several times lately is much less likely to come up again, and so,
        /// a little, is its kind; one nobody here has ever made is a little more likely.
        /// </summary>
        private float Novelty(WishDef def)
        {
            int now = Find.TickManager.TicksGame;
            int same = 0, kind = 0;
            for (int i = 0; i < recentWishDefs.Count; i++)
            {
                int age = now - recentWishTicks[i];
                if (recentWishDefs[i] == def.defName && age < GenDate.TicksPerDay * 12) same++;
                else if (age < GenDate.TicksPerDay * 5 && DefDatabase<WishDef>.GetNamedSilentFail(recentWishDefs[i])?.category == def.category) kind++;
            }
            float f = Mathf.Pow(0.45f, same) * Mathf.Pow(0.8f, kind);
            if (!everWished.Contains(def.defName)) f *= 1.25f;
            return f;
        }

        private void NoteWish(WishDef def)
        {
            int now = Find.TickManager.TicksGame;
            recentWishDefs.Add(def.defName);
            recentWishTicks.Add(now);
            everWished.Add(def.defName);
            while (recentWishTicks.Count > 0 && (now - recentWishTicks[0] > GenDate.TicksPerDay * 20 || recentWishTicks.Count > 60))
            {
                recentWishDefs.RemoveAt(0);
                recentWishTicks.RemoveAt(0);
            }
        }

        private void AddOption(List<Option> options, WishDef def, Pawn requester, Pawn beneficiary, WishCandidate c, float factor, ColonyState colony)
        {
            if (c == null || c.weight <= 0f) return;
            // A petition is joined only within the colony: another colony's wish is theirs to ask for.
            var existing = wishes.FirstOrDefault(w => w.state == WishState.Open && w.def == def && w.subjectKey == (c.subjectKey ?? "")
                                                      && (def.allowPetition || w.Beneficiary == beneficiary) && (colony == null || colony.Has(w.pawn)));
            if (existing != null)
            {
                if (!Settings.petitions || !def.allowPetition || existing.Involves(requester) || beneficiary != requester) return;
                // Friends back each other's petitions; rivals don't.
                float bond = UnityEngine.Mathf.Clamp(1f + social.Warmth(requester, existing.pawn) / 60f, 0.2f, 2.5f);
                options.Add(new Option { def = def, requester = requester, petitionTarget = existing, weight = c.weight * factor * 0.6f * bond });
                return;
            }
            // The spoiled reach for luxuries.
            float luxury = def.luxury ? 1f + 1.5f * Standards.Of(beneficiary) : 1f;
            options.Add(new Option { def = def, requester = requester, beneficiary = beneficiary, candidate = c, weight = c.weight * factor * luxury });
        }

        private static IEnumerable<WishCandidate> SafeCandidates(WishDef def, Pawn pawn)
        {
            // A bed for someone whose genes never let them sleep, a meal for someone who never eats (ModPeopleDef).
            if (!ModPeople.WishFits(def, pawn)) yield break;
            // Nothing their beliefs rule out: a shared bed before the wedding, meat for a vegetarian (Wishes/Beliefs.cs).
            if (Beliefs.ForbidsAny(pawn, def.ForbiddenMask)) yield break;
            List<WishCandidate> list;
            try
            {
                list = def.Worker.CandidatesFor(pawn)?.Where(c => c != null && !def.Worker.AgainstBeliefs(pawn, c.other, c.thingDef)).ToList();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("candidates for " + def.defName, e);
                yield break;
            }
            if (list == null) yield break;
            foreach (var c in list) yield return c;
        }

        private static float PersonalityFactor(Pawn p)
        {
            float f = 1f;
            var traits = p.story?.traits;
            if (traits != null)
            {
                if (traits.HasTrait(TraitDefOf.Abrasive)) f *= 1.3f;
                if (traits.HasTrait(TraitDefOf.Greedy)) f *= 1.25f;
                if (traits.HasTrait(TraitDefOf.Jealous)) f *= 1.15f;
                if (traits.HasTrait(TraitDefOf.Kind)) f *= 0.85f;
            }
            float mood = p.needs?.mood?.CurLevelPercentage ?? 0.5f;
            if (mood < 0.35f) f *= 1.3f;
            else if (mood > 0.8f) f *= 0.8f;
            return f;
        }

        /// <summary>
        /// Bitter colonists mostly stop asking (they grumble instead); doubtful ones push harder; recently
        /// spoiled ones come back sooner.
        /// </summary>
        private float TrustFactor(Pawn p)
        {
            var st = standings.For(p, false);
            if (st == null) return 1f;
            float f = 1f;
            switch (st.Level)
            {
                case TrustLevel.Bitter: f = 0.5f; break;
                case TrustLevel.Doubtful: f = 1.25f; break;
                case TrustLevel.Devoted: f = 0.85f; break;
            }
            return f * (1f + 0.12f * st.RecentGrants());
        }

        private static float CategoryFactor(Pawn p, WishDef def)
        {
            var traits = p.story?.traits;
            if (traits == null) return 1f;
            float f = 1f;
            if (def.luxury && traits.HasTrait(TraitDefOf.Ascetic)) f *= 0.1f;
            if (def.luxury && traits.HasTrait(TraitDefOf.Greedy)) f *= 1.5f;
            int industry = traits.HasTrait(TraitDefOf.Industriousness) ? traits.DegreeOfTrait(TraitDefOf.Industriousness) : 0;
            if (def.category == WishCategory.Work) f *= industry > 0 ? 1.6f : industry < 0 ? 0.5f : 1f;
            if (def.category == WishCategory.Comfort && industry < 0) f *= 1.3f;
            return f;
        }

        // ================= Lifecycle =================

        public Wish CreateWish(WishDef def, Pawn requester, Pawn beneficiary, WishCandidate c, string trigger = null, Pawn envied = null)
        {
            var standing = standings.For(beneficiary ?? requester);
            NoteWish(def);
            // Trusting colonists are patient; bitter ones aren't.
            float patience = def.fixedPatience ? 1f : Mathf.Clamp(1f + standing.trust / 200f, 0.6f, 1.4f) * Standards.PatienceFactor(beneficiary ?? requester)
                * Heart.PatienceFactor(beneficiary ?? requester);
            var w = new Wish
            {
                id = nextWishId++,
                def = def,
                pawn = requester,
                beneficiary = beneficiary == requester ? null : beneficiary,
                other = c.other,
                thingDef = c.thingDef,
                subjectKey = c.subjectKey ?? "",
                subjectLabel = c.subjectLabel,
                targetValue = c.targetValue,
                baseline = c.baseline,
                createdTick = Find.TickManager.TicksGame,
                expiresTick = Find.TickManager.TicksGame + (int)(def.expiryDays * Settings.wishDurationFactor * patience * GenDate.TicksPerDay),
                tone = ToneUtility.ToneFor(requester),
                trigger = trigger,
                envied = envied,
                repeat = standing.asked.Contains(def.defName)
            };
            if (!standing.asked.Contains(def.defName)) standing.asked.Add(def.defName);
            w.reason = w.Format(c.reason);
            var tags = Flavor.TagsFor(requester, w);
            var lines = w.ForSomeoneElse && def.requestForOther.Any ? def.requestForOther : def.request;
            w.quote = w.Format(lines.Pick(w.tone, tags, requester));
            if (envied != null)
            {
                string envyLine = Flavor.FromPool("Council_Pool_MeToo", requester, w, w.tone);
                if (!envyLine.NullOrEmpty()) w.quote = w.Format(envyLine) + " " + w.quote;
            }
            if (w.ForSomeoneElse && !def.requestForOther.Any)
                w.quote = "CC_ForOtherFallback".Translate(beneficiary.Named("FOR"), w.Label.Named("WISH")).Resolve();
            NoteRenewed(w);
            // Someone else in the colony already waits for the same thing: this want joins theirs, one petition to the
            // council, never a wish of its own beside it (Wishes/Petitions.cs).
            var lead = ShareWith(w);
            if (lead != null)
            {
                JoinPetition(w, lead);
                return w;
            }
            wishes.Add(w);
            Safe("wish made", () => w.Worker.OnMade(w));

            AnnounceNewWish(w);
            Safe("objection", () => MaybeObject(w));
            return w;
        }

        private void AnnounceNewWish(Wish w)
        {
            var s = Settings;
            w.scene = Scene(w.trigger.NullOrEmpty() ? "Council_Pool_Scene" : "Council_Pool_Scene_Trigger", w.pawn, w);
            string title = w.ForSomeoneElse
                ? "CC_WishLetterTitleForOther".Translate(w.pawn.Named("PAWN"), w.Beneficiary.Named("FOR"), w.Label.Named("WISH")).Resolve()
                : "CC_WishLetterTitle".Translate(w.pawn.Named("PAWN"), w.Label.Named("WISH")).Resolve();

            if (s.wishLetters)
            {
                Tell.Letter(NewsKind.Colony, Importance.Notable, null, title, DescribeForLetter(w), LetterDefOf.NeutralEvent, w.Worker.LookAt(w));
            }
            else
            {
                Tell.Message(NewsKind.Colony, Importance.Notable, null, title + ": \"" + TextUtil.ShortSpeech(w.quote, 120) + "\"", w.Worker.LookAt(w), MessageTypeDefOf.NeutralEvent);
            }

            Speak(w.pawn, w.quote, new Color(1f, 0.92f, 0.6f));
            AddChronicle(new ChronicleEntry(ChronicleKind.WishMade,
                "CC_Chronicle_WishMade".Translate(w.pawn.LabelShort, w.LabelInline, w.reason ?? "").Resolve(), w.pawn));
        }

        public string DescribeForLetter(Wish w)
        {
            var sb = new StringBuilder();
            if (!w.scene.NullOrEmpty())
            {
                sb.AppendLine(w.scene);
                sb.AppendLine();
            }
            sb.AppendLine("\"" + w.quote + "\"");
            sb.AppendLine();
            if (!w.reason.NullOrEmpty()) sb.AppendLine("CC_Why".Translate() + ": " + w.reason);
            string when = w.Worker.FulfilledWhen(w);
            if (!when.NullOrEmpty()) sb.AppendLine("CC_FulfilledWhen".Translate() + ": " + when);
            sb.AppendLine("CC_Reward".Translate() + ": " + RewardText(w));
            sb.AppendLine("CC_Expires".Translate() + ": " + TextUtil.DaysString(w.TicksLeft));
            sb.AppendLine();
            sb.Append("CC_SeeCouncilTab".Translate());
            return sb.ToString();
        }

        public string RewardText(Wish w)
        {
            if (!Settings.MoodEffects) return "CC_RewardNone".Translate();
            var t = w.def.grantedThought;
            if (t == null || t.stages == null || t.stages.Count == 0) return "CC_RewardSmall".Translate();
            float mood = t.stages[0].baseMoodEffect * Settings.rewardFactor;
            string s = "CC_RewardMood".Translate(mood.ToString("+0;-0"), t.durationDays.ToString("0.#"));
            if (w.def.inspirationChance > 0f) s += ", " + "CC_RewardInspiration".Translate(w.def.inspirationChance.ToStringPercent());
            return s;
        }

        private void UpdateWishes()
        {
            int now = Find.TickManager.TicksGame;
            for (int i = wishes.Count - 1; i >= 0; i--)
            {
                var w = wishes[i];
                if (w.state != WishState.Open)
                {
                    wishes.RemoveAt(i);
                    continue;
                }
                // Carried off by raiders (still of the colony to the game): the wish is let go quietly, never run out
                // against the council and those who backed it.
                if (!StillColonist(w.pawn) || !StillColonist(w.Beneficiary) || People.Kidnapped(w.pawn) || People.Kidnapped(w.Beneficiary))
                {
                    Resolve(w, WishState.Cancelled);
                    continue;
                }
                w.coSigners.RemoveAll(p => !StillColonist(p) || People.Kidnapped(p));

                // Away in a caravan or on another expedition: nothing to check until they're home.
                var home = w.Beneficiary.MapHeld;
                if (home == null || !home.IsPlayerHome)
                {
                    // Posted at an outpost (Vanilla Outposts Expanded): the wish waits for them (Integrations/Outposts.cs).
                    if (OutpostLife.WaitWhilePosted(this, w, HourTicks)) continue;
                    try
                    {
                        w.Worker.WhileAway(w);
                    }
                    catch (Exception e)
                    {
                        CouncilLog.ErrorOnce("away wish " + w.def.defName, e);
                    }
                    if (now >= w.expiresTick) Expire(w);
                    continue;
                }

                bool valid, fulfilled;
                try
                {
                    // Their beliefs have come to rule it out (a new faith, a precept changed): let go quietly, no blame.
                    valid = w.Worker.StillValid(w) && !w.Worker.AgainstBeliefs(w);
                    fulfilled = valid && w.Worker.IsFulfilled(w);
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("checking wish " + w.def.defName, e);
                    valid = false;
                    fulfilled = false;
                }

                if (!valid) Resolve(w, WishState.Cancelled);
                else if (fulfilled) Grant(w);
                else if (now >= w.expiresTick) Expire(w);
                else CheckStages(w);
            }
        }

        public void Resolve(Wish w, WishState state)
        {
            w.state = state;
            wishes.Remove(w);
        }

        private void CoSign(Wish w, Pawn p)
        {
            // apart: a petition is put to the council; the line is said aloud about the one who asked, not to them.
            if (w.Involves(p)) return;
            w.coSigners.Add(p);
            social.Bump(p, w.pawn, TieKind.Friends, 4f, "CC_TieNote_Petition".Translate(w.Label));
            w.expiresTick += GenDate.TicksPerDay * 2;
            SetCooldown(p, w.def);
            Tone tone = ToneUtility.ToneFor(p);
            string speech;
            string fromPool = Flavor.FromPool("Council_Pool_CoSign", p, w, tone);
            if (!fromPool.NullOrEmpty())
                speech = fromPool.Formatted(p.Named("PAWN"), w.pawn.Named("OTHER"), w.Label.Named("WISH")).Resolve();
            else
            {
                string line = "CC_CoSignLine_" + tone;
                speech = line.CanTranslate() ? line.Translate(w.pawn.Named("PAWN"), w.Label.Named("WISH")).Resolve()
                    : "CC_CoSignLine_Plain".Translate(w.pawn.Named("PAWN"), w.Label.Named("WISH")).Resolve();
            }
            Tell.Message(NewsKind.Colony, Importance.Notable, null, "CC_PetitionJoined".Translate(p.Named("PAWN"), w.pawn.Named("OTHER"), w.Label.Named("WISH"), (w.coSigners.Count + 1).Named("COUNT")).Resolve(),
                new LookTargets(p), MessageTypeDefOf.NeutralEvent);
            Speak(p, speech, new Color(1f, 0.92f, 0.6f));
            AddChronicle(new ChronicleEntry(ChronicleKind.Petition,
                "CC_Chronicle_Petition".Translate(p.LabelShort, w.pawn.LabelShort, w.LabelInline).Resolve(), p));
        }

        // ================= Effects =================

        /// <summary>
        /// Gives one of Rimfolk's memories through the settings, standards and the game's nullifiers. <paramref name="stage"/>
        /// picks one of the def's stages (a milder or stronger form of the same mood); -1 for the first.
        /// </summary>
        public static void GiveThought(Pawn p, ThoughtDef def, Pawn otherPawn = null, float scale = -1f, string cause = null, int stage = -1)
        {
            // apart: the helper every memory goes through; its callers are what the audit looks at.
            if (def == null || p?.needs?.mood?.thoughts?.memories == null) return;
            if (!ColonyCouncilMod.Settings.MoodEffects) return;
            if (def.IsSocial && (otherPawn == null || otherPawn == p)) return;
            // A mood the game silences for them (its nullifiers: Rimfolk's tellings of its moods take theirs, Moods/LikeThought.cs),
            // and nothing heard for someone who can't hear.
            if (BodyFit.Nullified(p, def) || !Heard.CanHave(p, def)) return;
            var thought = ThoughtMaker.MakeThought(def) as Thought_Memory;
            if (thought == null) return;
            if (stage > 0 && def.stages != null && stage < def.stages.Count)
            {
                thought.SetForcedStage(stage);
                // A social memory takes its opinion from the first stage when it's made: the stage given counts instead.
                if (thought is Thought_MemorySocial social && def.stages[stage] != null) social.opinionOffset = def.stages[stage].baseOpinionOffset;
            }
            bool positive = def.stages != null && def.stages.Count > 0 && def.stages[0] != null && def.stages[0].baseMoodEffect >= 0f;
            float factor = scale >= 0f ? scale : positive ? ColonyCouncilMod.Settings.rewardFactor : ColonyCouncilMod.Settings.PenaltyScale;
            if (factor <= 0f) return;
            // A reward is given at the reward strength; how much it counts beside their other good moods is the one rule of good
            // things growing ordinary (Moods/GoodLife.cs). Letdowns sting more for the comfortable.
            thought.moodPowerFactor = factor * (positive ? 1f : Standards.PenaltyFactor(p));
            if (thought is ICouncilMood mood) mood.Scaled = true;
            if (thought is ICausedThought caused)
                caused.Cause = cause ?? Causes.Current ?? (otherPawn != null && otherPawn != p && !def.IsSocial ? "CC_Cause_About".Translate(otherPawn.LabelShort).ToString() : null);
            p.needs.mood.thoughts.memories.TryGainMemory(thought, otherPawn);
        }

        /// <summary>A short line over a colonist's head, the way all of Rimfolk's speech shows (Immersion/Speech.cs).</summary>
        public static void Speak(Pawn p, string line, Color color) => Speech.Say(p, line, null, color);
    }
}
