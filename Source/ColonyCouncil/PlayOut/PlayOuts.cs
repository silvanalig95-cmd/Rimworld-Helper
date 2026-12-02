using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyCouncil
{
    /// <summary>What an answer sets going on the map.</summary>
    public enum PlayKind
    {
        /// <summary>A party: people gather, talk, eat and drink what's about.</summary>
        Gathering,
        /// <summary>A shared meal: everyone who comes eats a cooked meal from the stores, best first, then stays on.</summary>
        Feast,
        /// <summary>A gathering round a fire, lit or laid for it.</summary>
        Bonfire,
        /// <summary>A short gathering: a toast, a speech, a reading, a few words said.</summary>
        Toast,
        /// <summary>One colonist goes to someone (or to a grave, the camp, a walk) and spends a while there.</summary>
        Visit,
        /// <summary>A student works at a teacher's side and learns by watching.</summary>
        Lesson,
        /// <summary>A few colonists clean, haul, mend, build, sow or bring in the harvest together, with the game's own jobs on the colony's own work.</summary>
        WorkParty,
        /// <summary>A walk together: the group gathers, walks out to a place (a grave, the fields, the gate), stays a while and comes back.</summary>
        Procession,
        /// <summary>People keep watch quietly at a spot (a grave, a sickbed, the gate) through the night, each until need sends them off.</summary>
        Vigil,
        /// <summary>A few colonists go out and look over places round the colony; whatever the answer promised is found at the end.</summary>
        Search,
        /// <summary>Someone carries real things from the stores out to a visitor, the gate or the camp.</summary>
        Carry,
        /// <summary>The hunters go out after game the answer marked, with the game's own hunting.</summary>
        Hunt,
        /// <summary>Someone carries one particular thing to someone (a carving, a gift, an old knife) or out to the yard to burn it.</summary>
        Give,
        /// <summary>Someone goes round to each of a few colonists in turn and stops a moment with each (a doctor's look, a pot of soup).</summary>
        Rounds,
        /// <summary>A few carry the enemy dead out to one place: a pyre beyond the gate, or the tree line.</summary>
        Haul
    }

    /// <summary>Where a gathering is held, or where a visit goes.</summary>
    public enum PlaySpot
    {
        /// <summary>Around the dining table (the biggest dining room first).</summary>
        Dining,
        /// <summary>The rec room.</summary>
        Rec,
        /// <summary>A campfire or bonfire of the colony's (a bonfire may lay one).</summary>
        Fire,
        /// <summary>In the open near the middle of the colony, when the weather allows.</summary>
        Outdoors,
        /// <summary>A gather spot (a party spot, a campfire, a table).</summary>
        Gather,
        /// <summary>A grave: the event's own, else one of the colony's dead.</summary>
        Grave,
        /// <summary>The camp on the colony's land, at its fire.</summary>
        Camp,
        /// <summary>Around the stranger (X) of the event.</summary>
        Stranger,
        /// <summary>Visits: to a person (see <see cref="DilemmaEffect_Visit.whom"/>).</summary>
        Person,
        /// <summary>Visits: a long walk out under the sky.</summary>
        Walk,
        /// <summary>At the water: shallow water near the colony (a swim), when the weather allows.</summary>
        Water,
        /// <summary>In the fields: the colony's biggest growing zone.</summary>
        Fields,
        /// <summary>At the gate: the edge of the colony's home ground, on the side nearest the map's edge.</summary>
        Gate,
        /// <summary>The thing the event named (a grave, a cache, a fallen star), where it lies.</summary>
        Place,
        /// <summary>
        /// Out at the edge of the colony's land, where the road (or the way in visitors take) comes in: a ride out to someone
        /// who has gone on, or who never reached the gate (a world event's rider).
        /// </summary>
        Edge
    }

    /// <summary>One of the people of a dilemma or an event.</summary>
    public enum PlayWho
    {
        None,
        A,
        B,
        X,
        /// <summary>The dilemma's animal (a pet).</summary>
        Pet,
        /// <summary>The first of an event's group who is on the map (hunters a world event brought onto the colony's land).</summary>
        Group
    }

    /// <summary>What a work party does: the game's own work of each kind, on what the colony really has to do.</summary>
    public enum WorkTask
    {
        /// <summary>Filth in the home area.</summary>
        Clean,
        /// <summary>Things lying about that belong in storage.</summary>
        Haul,
        /// <summary>Damaged buildings.</summary>
        Repair,
        /// <summary>Blueprints and frames: materials carried to them, and the building finished.</summary>
        Build,
        /// <summary>The dead carried to graves, or wherever the colony takes its corpses.</summary>
        Corpses,
        /// <summary>Snow (or sand) cleared where the colony clears it.</summary>
        Snow,
        /// <summary>Sowing the growing zones.</summary>
        Sow,
        /// <summary>Ripe crops brought in, and plants marked for harvest.</summary>
        Harvest,
        /// <summary>Plants and trees marked for cutting.</summary>
        Cut,
        /// <summary>The herd walked home on a rope, into the barn or the pen (Animals/HerdHome.cs).</summary>
        Herd,
        /// <summary>The colony's animals that are ready for it sheared and milked (the game's own shearing and milking).</summary>
        Tend,
        /// <summary>The woodpile: logs carried to storage; with none lying about, a tree or two felled near the colony for it (PlayWork.cs).</summary>
        Wood,
        /// <summary>Stone: chunks and blocks carried to storage; with nowhere to store them, chunks carried off to a heap by the gate.</summary>
        Stone,
        /// <summary>Roofs patched: the gaps in the roofs of the colony's rooms built over (the game's own roof building).</summary>
        Roof,
        /// <summary>Fishing at the colony's fishing zones (Odyssey's own fishing job; another mod's fishing work found by name).</summary>
        Fish
    }

    /// <summary>One person on a work party, a walk, a vigil, a search, an errand or a hunt: how long, how far, what they've done.</summary>
    public class PlayHand : IExposable
    {
        public Pawn pawn;
        /// <summary>Time spent on it (at the far end, for a walk).</summary>
        public int ticks;
        /// <summary>Jobs done at a work party; places looked over on a search.</summary>
        public int done;
        /// <summary>Where they're headed now, and for which stage of a walk.</summary>
        public IntVec3 cell = IntVec3.Invalid;
        public int phase = -1;
        /// <summary>A searcher's places, in order.</summary>
        public List<IntVec3> route = new List<IntVec3>();
        /// <summary>Time spent at the current place on a search.</summary>
        public int waited;
        /// <summary>Gone off it (need, drafting, their own business): not sent back to it.</summary>
        public bool left;
        /// <summary>Counts as having taken part.</summary>
        public bool counted;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref ticks, "ticks");
            Scribe_Values.Look(ref done, "done");
            Scribe_Values.Look(ref cell, "cell", IntVec3.Invalid);
            Scribe_Values.Look(ref phase, "phase", -1);
            Scribe_Collections.Look(ref route, "route", LookMode.Value);
            Scribe_Values.Look(ref waited, "waited");
            Scribe_Values.Look(ref left, "left");
            Scribe_Values.Look(ref counted, "counted");
            if (Scribe.mode == LoadSaveMode.PostLoadInit && route == null) route = new List<IntVec3>();
        }
    }

    public enum PlayState
    {
        Pending,
        Running,
        Done
    }

    /// <summary>A good memory an answer gave someone, kept until what it describes has happened.</summary>
    public class HeldMood : IExposable
    {
        public Pawn pawn;
        public ThoughtDef thought;
        public Pawn about;
        public string cause;
        /// <summary>Or, instead of a memory, what they learn there: this much of a skill (a lesson's).</summary>
        public SkillDef skill;
        public float xp;
        /// <summary>
        /// Or a faith's pull: this much toward the faith of <see cref="by"/>, who spoke or prayed there (Faiths.Sway), given only
        /// while <see cref="by"/> is still at the colony; <see cref="note"/> the line their faith's notes keep of it.
        /// </summary>
        public Pawn by;
        public float sway;
        public string note;
        /// <summary>Given when it's over to them whether they were there or not (the guest's prayers draw the colony's wavering).</summary>
        public bool anyone;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Defs.Look(ref thought, "thought");
            Scribe_References.Look(ref about, "about");
            Scribe_Values.Look(ref cause, "cause");
            Scribe_Defs.Look(ref skill, "skill");
            Scribe_Values.Look(ref xp, "xp");
            Scribe_References.Look(ref by, "by");
            Scribe_Values.Look(ref sway, "sway");
            Scribe_Values.Look(ref note, "note");
            Scribe_Values.Look(ref anyone, "anyone");
        }

        /// <summary>The memory, the learning or the faith's pull, now (if they're still here to have it).</summary>
        public void Give()
        {
            if (pawn == null || pawn.Dead) return;
            if (sway > 0f)
            {
                if (by == null || by.Dead || !by.Spawned || by.Map != pawn.MapHeld) return;
                FaithPeople.Sway(pawn, by, sway, cause, note);
                return;
            }
            if (skill != null)
            {
                var rec = pawn.skills?.GetSkill(skill);
                if (rec != null && !rec.TotallyDisabled) rec.Learn(xp, true);
                return;
            }
            if (thought == null) return;
            using (Causes.Push(cause)) CouncilGameComponent.GiveThought(pawn, thought, about == pawn ? null : about, -1f, cause);
        }
    }

    /// <summary>
    /// An answer's risk that belongs to the scene it set going (a punch thrown, someone walking out): kept with the plan
    /// and set off partway into it, or when it's over or falls through if it hasn't come yet (<see cref="PlayOuts.HoldRisk"/>).
    /// </summary>
    public class HeldRisk : IExposable
    {
        public Pawn pawn;
        /// <summary>Who they come to blows with; none for a mental state.</summary>
        public Pawn other;
        public MentalStateDef state;
        /// <summary>The fight makes rivals of them (two of the colony).</summary>
        public bool rivals;
        /// <summary>Only a frayed temper made it a fight (Harm/FrayedTempers.cs): under the harm cap, and told with the strain behind it.</summary>
        public bool frayed;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_References.Look(ref other, "other");
            Scribe_Defs.Look(ref state, "state");
            Scribe_Values.Look(ref rivals, "rivals");
            Scribe_Values.Look(ref frayed, "frayed");
        }

        /// <summary>Now, if they're both still here and up to it.</summary>
        public void Fire()
        {
            var a = pawn;
            if (a == null || a.Dead || !a.Spawned || a.Downed || a.InMentalState) return;
            if (state != null)
            {
                a.mindState?.mentalStateHandler?.TryStartMentalState(state, "CC_Dilemma_BreakReason".Translate(), true);
                return;
            }
            var b = other;
            if (b == null || b.Dead || !b.Spawned || b.Downed || b.InMentalState || a.Map != b.Map) return;
            if (a.WorkTagIsDisabled(WorkTags.Violent) && b.WorkTagIsDisabled(WorkTags.Violent)) return;
            // Only the strain made it a fight: the harm cap for both still holds when it comes.
            if (frayed && (!Harm.May(a, HurtClass.Fight) || !Harm.May(b, HurtClass.Fight))) return;
            // together: the game's own social fight, which brings the two to blows where they are.
            if (a.WorkTagIsDisabled(WorkTags.Violent)) b.interactions?.StartSocialFight(a);
            else a.interactions?.StartSocialFight(b);
            if (frayed && (a.MentalStateDef == MentalStateDefOf.SocialFighting || b.MentalStateDef == MentalStateDefOf.SocialFighting)) FrayedTempers.Began(a, b);
            if (rivals) CouncilGameComponent.Instance?.social.Bump(a, b, TieKind.Rivals, 10f, "CC_TieNote_Fight".Translate());
        }
    }

    /// <summary>
    /// One answer playing out: who it's for, where it may happen, how long it may wait, and the moods it holds until
    /// it's over. Kept by <see cref="PlayOutTracker"/>; a gathering's lord and a visit's job find it by its id.
    /// </summary>
    public class PlayOut : IExposable
    {
        public int id;
        public PlayKind kind;
        public PlayState state;
        /// <summary>What it's called in messages ("the victory feast").</summary>
        public string label;
        public Map map;
        /// <summary>Gatherings: who leads it (may stand in for someone who can't).</summary>
        public Pawn organizer;
        /// <summary>Visits and lessons: who goes (the student, for a lesson).</summary>
        public Pawn visitor;
        /// <summary>Visits and lessons: who they go to (the teacher); gatherings around a stranger: the stranger.</summary>
        public Pawn other;
        /// <summary>A grave, or another thing the event named.</summary>
        public Thing place;
        public PlaySpot to = PlaySpot.Person;
        public List<Pawn> invited = new List<Pawn>();
        public List<PlaySpot> spots = new List<PlaySpot>();
        public int created;
        public int deadline;
        public int started = -1;
        public int hourFrom = PlayOutMath.DayFrom;
        public int hourTo = PlayOutMath.DayTo;
        public int durationTicks = PlayOutMath.TicksPerHour * 2;
        /// <summary>Notes over heads now and then (a song, a dance).</summary>
        public bool music;
        /// <summary>A short gathering to hear something said: an apology, a reading, a story told (<see cref="DilemmaEffect_Words"/>).</summary>
        public bool words;
        /// <summary>A flavor pool for what's said at it, and lines of its own.</summary>
        public string pool;
        public List<string> lines = new List<string>();
        public SkillDef skill;
        public float xpPerHour;
        /// <summary>A bonfire with no fire to gather at may lay one, from the colony's wood.</summary>
        public bool buildFire;
        /// <summary>The answer already paid the wood for its fire: one laid for it takes none from the stores.</summary>
        public bool firePaid;
        /// <summary>Who is laying its fire, where, and the fire once it's lit (PlayFire.cs).</summary>
        public Pawn fireBy;
        public IntVec3 fireCell = IntVec3.Invalid;
        public Thing fireLaid;
        /// <summary>Who builds a snowman while it lasts, and whether they've been sent to (PlaySnow.cs).</summary>
        public Pawn snowman;
        public bool snowmanDone;
        public List<HeldMood> moods = new List<HeldMood>();
        /// <summary>The answer's risks that come during it (a fight, a walk-out).</summary>
        public List<HeldRisk> risks = new List<HeldRisk>();
        /// <summary>Why it's still waiting, for the message if it never happens.</summary>
        public string waitReason;
        /// <summary>
        /// The answer's outcome as the letter tells it ("They danced until the fire was embers..."): said when this is
        /// over, not when the answer is given, so the story comes after what it tells of (<see cref="PlayOuts.TellWhenDone"/>).
        /// </summary>
        public string outcome;

        // ---- Work parties, walks, vigils, searches, errands and hunts ----

        /// <summary>Those the answer names (A, B): the ones whose good moods wait for it. The rest of the colony's come at once.</summary>
        public List<Pawn> named = new List<Pawn>();
        /// <summary>Who went, and how it went for each.</summary>
        public List<PlayHand> hands = new List<PlayHand>();
        /// <summary>A work party's work, in the order it's looked for.</summary>
        public List<WorkTask> tasks = new List<WorkTask>();
        /// <summary>How many people go (none given: the kind's own number); for a hunt, how many hunters.</summary>
        public int count;
        /// <summary>An errand: what is carried ("silver", "rawfood", "medicine", "meals", "wood", or a thing's defName); empty: <see cref="thing"/>.</summary>
        public string what;
        /// <summary>An errand's thing (the event's goods); a search's find.</summary>
        public ThingDef thing;
        /// <summary>An errand: how many in all; a search: how many of the find.</summary>
        public int amount;
        /// <summary>A search: a find worth about this much silver, of the colony's own era.</summary>
        public float findValue;
        /// <summary>Where a walk goes, or where a vigil is kept (a vigil at someone's side follows <see cref="other"/>).</summary>
        public IntVec3 cell = IntVec3.Invalid;
        /// <summary>Where a walk gathers, and comes back to.</summary>
        public IntVec3 home = IntVec3.Invalid;
        /// <summary>A walk's stage (see <see cref="PlayOutMath.NextWalkPhase"/>), and since when.</summary>
        public int phase;
        public int phaseStarted;
        /// <summary>A hunt's game.</summary>
        public List<Pawn> game = new List<Pawn>();
        /// <summary>Things handed over, game brought down, jobs done: in all.</summary>
        public int tally;
        /// <summary>A short word on how it went ("12 jobs done"), for the dilemmas page.</summary>
        public string note;
        /// <summary>A feast's cooking (PlayOut/PlayCook.cs): the raw food the answer spent on it, still in the stores.</summary>
        public int cookUnits;
        /// <summary>The meals its cook is to make, and has made; when they began; who cooks; the bill on the stove while they do.</summary>
        public int cookMeals;
        public int cooked;
        public int cookFrom;
        public Pawn cook;
        public Bill_Production cookBill;
        /// <summary>The cooking is over (done, or given up): the feast serves what there is.</summary>
        public bool cookOver;
        /// <summary>A thing still to be made for a hand-over: how long its maker works at it (PlayMake.cs; the time worked is the tally).</summary>
        public int makeTicks;
        /// <summary>Its quality, when the answer already knows it (star iron: a step above the smith's usual), else -1: from the maker's skill.</summary>
        public int makeQuality = -1;
        /// <summary>Made at the bench for this instead of its own (the blade's forge, for what's left of cracked star iron).</summary>
        public ThingDef makeAt;
        /// <summary>A walk to stake out a new room (DilemmaEffect_PlanRoom): its template, where and which way it lies, the middle of it, and whose it is.</summary>
        public string planRoom;
        public IntVec3 planAnchor = IntVec3.Invalid;
        public int planRot;
        public IntVec3 planMid = IntVec3.Invalid;
        public Pawn planFor;
        /// <summary>A visit's work at the place, with the game's own effect for it.</summary>
        public EffecterDef workEffect;
        /// <summary>A visit where the two sit down together, and round what (PlaySit.cs).</summary>
        public bool sit;
        public PlaySpot sitBy = PlaySpot.Dining;
        /// <summary>Someone leaving for good from the walk's far end, or a visitor sent away when the visit starts (PlayDepart.cs); and whether they've gone.</summary>
        public Pawn leaving;
        public bool leavingGone;
        /// <summary>A visitor walked back to the road: they set off when the visit starts, not when it's over.</summary>
        public bool leavingWalk;
        /// <summary>Animals led along and let go at the far end: a pet turned loose, the herd's weakest turned out.</summary>
        public List<Pawn> led = new List<Pawn>();
        public bool ledHerd;
        /// <summary>An errand's food is eaten by those it's handed to, who may stay the night (PlayStrangers.cs); fed once.</summary>
        public bool strangersEat, strangersNight, strangersFed;
        /// <summary>A gathering's guests from outside the colony: where from, and how many at most (PlayGuests.cs).</summary>
        public string guestsFrom;
        public int guestCount;
        /// <summary>The world event it's part of (its visits' people are "visitors" guests), or -1.</summary>
        public int situationId = -1;
        /// <summary>Turns a search's fan of places (so two searches don't go the same way).</summary>
        public int seed;
        /// <summary>A gift's or a haul's particular things: the thing handed over, the dead still to carry (OnMapPlays.cs).</summary>
        public List<Thing> things = new List<Thing>();
        /// <summary>Rounds: those to go round to, in order.</summary>
        public List<Pawn> round = new List<Pawn>();
        /// <summary>
        /// How a gift ends ("give", "burn", "fetch"), where the dead go ("pyre", "treeline", "graves", "trench",
        /// "crematorium"), whom rounds are for ("outdoors"), where a work party works ("butcher": the butcher's table,
        /// "storeroom": the biggest stockpile).
        /// </summary>
        public string mode;
        /// <summary>A burial's graves, dug outside the wall: where each lies (PlayBurial), and which way they're turned.</summary>
        public List<IntVec3> plots = new List<IntVec3>();
        public int plotRot;
        /// <summary>A vigil kept on the move: a watch walking the colony's edge from one look-out to the next, until dawn.</summary>
        public bool patrol;
        /// <summary>A watch on the move that carries smoking torches round the bounds (the light and smoke over each of them).</summary>
        public bool torches;
        /// <summary>A work party's trees marked for its woodpile, and whether it has marked the roofs' gaps for building over.</summary>
        public int marked;
        public bool roofMarked;
        /// <summary>What follows once it's over, whether or not it came about (PlayAfter: a secret said out loud).</summary>
        public string afterward;
        /// <summary>
        /// The colony's own doing, not the player's choice (a group's evening, a family supper, a camp's show, a birthday):
        /// it starts only when the colony's pace has room (PlayOut/Stage.cs), waits up to three days for it, and is let go
        /// without a word. An older save's plans are the player's and happen as before.
        /// </summary>
        public bool routine;
        /// <summary>
        /// A council seat's own work (Interplay/Interplay_Seats.cs): one person at it, never a gathering, with its own words
        /// as it sets off and while it goes on, and no journal of a walk together afterwards.
        /// </summary>
        public bool seat;
        /// <summary>Another gathering had the evening when it would have started; once, it takes the next evening instead.</summary>
        public bool collided, movedOn;
        /// <summary>A feast's cup, raised by its host a while in (PlayFeast.cs), and the words said with it (null: a toast's own).</summary>
        public bool toast;
        public string toastLine;

        /// <summary>
        /// A lesson given where its student from outside stands (<see cref="mode"/>): the teacher is the one who goes
        /// (<see cref="visitor"/>) and the student the one visited (RAEMath.TeachWhereTheyAre).
        /// </summary>
        public const string Teach = "teach";

        /// <summary>Who learns at a lesson: the one who goes to work at the teacher's side, or the student taught where they are.</summary>
        public Pawn Learner => kind == PlayKind.Lesson && mode == Teach ? other : visitor;

        /// <summary>Who teaches at a lesson.</summary>
        public Pawn Teacher => kind == PlayKind.Lesson && mode == Teach ? visitor : other;

        public bool IsGathering => kind == PlayKind.Gathering || kind == PlayKind.Feast || kind == PlayKind.Bonfire || kind == PlayKind.Toast;

        /// <summary>A work party, a walk together, a vigil, a search, an errand or a hunt: people on jobs of their own, never in a lord.</summary>
        public bool IsGroup => kind == PlayKind.WorkParty || kind == PlayKind.Procession || kind == PlayKind.Vigil || kind == PlayKind.Search
                               || kind == PlayKind.Carry || kind == PlayKind.Hunt || kind == PlayKind.Give || kind == PlayKind.Rounds
                               || kind == PlayKind.Haul;

        public PlayHand Hand(Pawn p)
        {
            if (p == null) return null;
            foreach (var h in hands)
                if (h.pawn == p) return h;
            return null;
        }

        /// <summary>
        /// Takes part in it: invited to the gathering; the one who goes and the one they go to; for the groups, those the
        /// answer names (an errand or a hunt holds nobody's moods: who goes doesn't change what the answer meant).
        /// </summary>
        public bool TakesPart(Pawn p)
        {
            if (p == null) return false;
            if (IsGathering) return p == organizer || invited.Contains(p);
            if (IsGroup) return kind != PlayKind.Carry && kind != PlayKind.Hunt && named.Contains(p);
            return p == visitor || p == other;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref state, "state");
            Scribe_Values.Look(ref label, "label");
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref organizer, "organizer");
            Scribe_References.Look(ref visitor, "visitor");
            Scribe_References.Look(ref other, "other");
            Scribe_References.Look(ref place, "place");
            Scribe_Values.Look(ref to, "to", PlaySpot.Person);
            Scribe_Collections.Look(ref invited, "invited", LookMode.Reference);
            Scribe_Collections.Look(ref spots, "spots", LookMode.Value);
            Scribe_Values.Look(ref created, "created");
            Scribe_Values.Look(ref deadline, "deadline");
            Scribe_Values.Look(ref started, "started", -1);
            Scribe_Values.Look(ref hourFrom, "hourFrom", PlayOutMath.DayFrom);
            Scribe_Values.Look(ref hourTo, "hourTo", PlayOutMath.DayTo);
            Scribe_Values.Look(ref durationTicks, "durationTicks", PlayOutMath.TicksPerHour * 2);
            Scribe_Values.Look(ref music, "music");
            Scribe_Values.Look(ref words, "words");
            Scribe_Values.Look(ref pool, "pool");
            Scribe_Collections.Look(ref lines, "lines", LookMode.Value);
            Scribe_Defs.Look(ref skill, "skill");
            Scribe_Values.Look(ref xpPerHour, "xpPerHour");
            Scribe_Values.Look(ref buildFire, "buildFire");
            Scribe_Values.Look(ref firePaid, "firePaid");
            Scribe_References.Look(ref fireBy, "fireBy");
            Scribe_Values.Look(ref fireCell, "fireCell", IntVec3.Invalid);
            Scribe_References.Look(ref fireLaid, "fireLaid");
            Scribe_References.Look(ref snowman, "snowman");
            Scribe_Values.Look(ref snowmanDone, "snowmanDone");
            Scribe_Collections.Look(ref moods, "moods", LookMode.Deep);
            Scribe_Collections.Look(ref risks, "risks", LookMode.Deep);
            Scribe_Values.Look(ref waitReason, "waitReason");
            Scribe_Values.Look(ref outcome, "outcome");
            Scribe_Collections.Look(ref named, "named", LookMode.Reference);
            Scribe_Collections.Look(ref hands, "hands", LookMode.Deep);
            Scribe_Collections.Look(ref tasks, "tasks", LookMode.Value);
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref what, "what");
            Scribe_Defs.Look(ref thing, "thing");
            Scribe_Values.Look(ref amount, "amount");
            Scribe_Values.Look(ref findValue, "findValue");
            Scribe_Values.Look(ref cell, "cell", IntVec3.Invalid);
            Scribe_Values.Look(ref home, "home", IntVec3.Invalid);
            Scribe_Values.Look(ref phase, "phase");
            Scribe_Values.Look(ref phaseStarted, "phaseStarted");
            Scribe_Collections.Look(ref game, "game", LookMode.Reference);
            Scribe_Values.Look(ref tally, "tally");
            Scribe_Values.Look(ref note, "note");
            Scribe_Values.Look(ref seed, "seed");
            Scribe_Collections.Look(ref things, "things", LookMode.Reference);
            Scribe_Collections.Look(ref round, "round", LookMode.Reference);
            Scribe_Values.Look(ref mode, "mode");
            Scribe_Collections.Look(ref plots, "plots", LookMode.Value);
            Scribe_Values.Look(ref plotRot, "plotRot");
            Scribe_Values.Look(ref patrol, "patrol");
            Scribe_Values.Look(ref torches, "torches");
            Scribe_Values.Look(ref marked, "marked");
            Scribe_Values.Look(ref roofMarked, "roofMarked");
            Scribe_Values.Look(ref afterward, "afterward");
            Scribe_Values.Look(ref cookUnits, "cookUnits");
            Scribe_Values.Look(ref cookMeals, "cookMeals");
            Scribe_Values.Look(ref cooked, "cooked");
            Scribe_Values.Look(ref cookFrom, "cookFrom");
            Scribe_References.Look(ref cook, "cook");
            Scribe_References.Look(ref cookBill, "cookBill");
            Scribe_Values.Look(ref cookOver, "cookOver");
            Scribe_Values.Look(ref makeTicks, "makeTicks");
            Scribe_Values.Look(ref makeQuality, "makeQuality", -1);
            Scribe_Defs.Look(ref makeAt, "makeAt");
            Scribe_Values.Look(ref planRoom, "planRoom");
            Scribe_Values.Look(ref planAnchor, "planAnchor", IntVec3.Invalid);
            Scribe_Values.Look(ref planRot, "planRot");
            Scribe_Values.Look(ref planMid, "planMid", IntVec3.Invalid);
            Scribe_References.Look(ref planFor, "planFor");
            Scribe_Defs.Look(ref workEffect, "workEffect");
            Scribe_Values.Look(ref sit, "sit");
            Scribe_Values.Look(ref sitBy, "sitBy", PlaySpot.Dining);
            Scribe_References.Look(ref leaving, "leaving");
            Scribe_Values.Look(ref leavingGone, "leavingGone");
            Scribe_Values.Look(ref leavingWalk, "leavingWalk");
            Scribe_Collections.Look(ref led, "led", LookMode.Reference);
            Scribe_Values.Look(ref ledHerd, "ledHerd");
            Scribe_Values.Look(ref strangersEat, "strangersEat");
            Scribe_Values.Look(ref strangersNight, "strangersNight");
            Scribe_Values.Look(ref strangersFed, "strangersFed");
            Scribe_Values.Look(ref guestsFrom, "guestsFrom");
            Scribe_Values.Look(ref guestCount, "guestCount");
            Scribe_Values.Look(ref situationId, "situationId", -1);
            Scribe_Values.Look(ref routine, "routine");
            Scribe_Values.Look(ref seat, "seat");
            Scribe_Values.Look(ref collided, "collided");
            Scribe_Values.Look(ref toast, "toast");
            Scribe_Values.Look(ref toastLine, "toastLine");
            Scribe_Values.Look(ref movedOn, "movedOn");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (things == null) things = new List<Thing>();
                things.RemoveAll(t => t == null);
                if (plots == null) plots = new List<IntVec3>();
                if (round == null) round = new List<Pawn>();
                round.RemoveAll(x => x == null);
                if (named == null) named = new List<Pawn>();
                named.RemoveAll(p => p == null);
                if (hands == null) hands = new List<PlayHand>();
                hands.RemoveAll(h => h == null || h.pawn == null);
                if (tasks == null) tasks = new List<WorkTask>();
                if (game == null) game = new List<Pawn>();
                game.RemoveAll(p => p == null);
                if (invited == null) invited = new List<Pawn>();
                invited.RemoveAll(p => p == null);
                if (spots == null) spots = new List<PlaySpot>();
                if (lines == null) lines = new List<string>();
                if (moods == null) moods = new List<HeldMood>();
                if (risks == null) risks = new List<HeldRisk>();
                if (led == null) led = new List<Pawn>();
                led.RemoveAll(x => x == null);
                moods.RemoveAll(m => m == null || m.pawn == null || m.thought == null && m.skill == null && (m.sway <= 0f || m.by == null));
            }
        }
    }

    /// <summary>
    /// Answers that play out on the map ("Answers play out on the map" in the settings, on by default): when a dilemma's
    /// or an event's answer describes something people do (a feast, a bonfire, a toast, a visit, a lesson, a day off),
    /// its effects can set it going for real, and the good moods the answer gives those taking part are kept until it
    /// has happened. Nothing here pulls anyone away from danger, sleep or a sickbed; a plan that can't happen within a
    /// few hours leaves just its moods, as before. With the setting off, answers work exactly as they always did.
    /// </summary>
    public static class PlayOuts
    {
        public static bool On => ColonyCouncilMod.Settings?.answersPlayOut ?? false;

        // ---------------- Holding an answer's moods ----------------

        private sealed class Scope
        {
            public readonly List<PlayOut> plays = new List<PlayOut>();
            /// <summary>Work it set going that isn't a plan of its own (trees felled, saplings planted: OnMapTimed).</summary>
            public readonly List<TimedThing> timed = new List<TimedThing>();
        }

        private static readonly List<Scope> scopes = new List<Scope>();

        /// <summary>The work the last answer given set going on the map outside its plans, for its outcome to wait on.</summary>
        private static List<TimedThing> lastTimed;

        public readonly struct Collecting : IDisposable
        {
            private readonly int depth;

            public Collecting(int depth)
            {
                this.depth = depth;
            }

            public void Dispose()
            {
                if (scopes.Count >= depth && depth > 0) lastTimed = scopes[depth - 1].timed;
                while (scopes.Count >= depth && scopes.Count > 0) scopes.RemoveAt(scopes.Count - 1);
            }
        }

        /// <summary>Wraps the effects of one answer: what they set going holds the good moods given meanwhile.</summary>
        public static Collecting Collect()
        {
            scopes.Add(new Scope());
            return new Collecting(scopes.Count);
        }

        /// <summary>
        /// The answer's effects with those that play out first, so the moods after them can be held; before them only
        /// the choice of who is asked for (a helper picked for their skill, DilemmaEffect_Needs), so a plan can name them.
        /// </summary>
        public static List<DilemmaEffect> Ordered(List<DilemmaEffect> effects)
        {
            if (effects == null) return new List<DilemmaEffect>();
            bool any = false;
            foreach (var e in effects)
                if (e is DilemmaEffect_PlayOut)
                {
                    any = true;
                    break;
                }
            if (!any) return effects;
            return effects.Where(e => e is DilemmaEffect_Needs)
                .Concat(effects.Where(e => e is DilemmaEffect_PlayOut))
                .Concat(effects.Where(e => !(e is DilemmaEffect_PlayOut) && !(e is DilemmaEffect_Needs))).ToList();
        }

        /// <summary>The plans the answer being given has set going so far (the innermost <see cref="Collect"/>).</summary>
        public static List<PlayOut> Collected() => scopes.Count == 0 ? new List<PlayOut>() : scopes[scopes.Count - 1].plays.ToList();

        /// <summary>
        /// An answer's outcome, kept until what the answer set going on the map is over: the gathering, then the work
        /// party or walk, then whatever else is still to come. A short word says now when it will be; the outcome itself
        /// is told at the end (<see cref="PlayOutTracker"/>); if it falls through, a word on why instead. False when nothing is still
        /// to come (it all fell through at once, or the setting is off): tell it now.
        /// </summary>
        public static bool TellWhenDone(List<PlayOut> plays, string told, string prefix = null)
        {
            if (told.NullOrEmpty()) return false;
            if (plays == null || plays.Count == 0) return TellWhenWorkDone(told);
            var main = plays.FirstOrDefault(p => p != null && p.state != PlayState.Done && p.IsGathering)
                       ?? plays.FirstOrDefault(p => p != null && p.state != PlayState.Done && p.IsGroup)
                       ?? plays.FirstOrDefault(p => p != null && p.state != PlayState.Done);
            if (main == null) return TellWhenWorkDone(told);
            main.outcome = told;
            string planned = PlayWords.Planned(main);
            if (!planned.NullOrEmpty())
                Tell.Message(NewsKind.Colony, Importance.Notable, main.map, (prefix.NullOrEmpty() ? "" : prefix + " ") + planned, LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
            return true;
        }

        /// <summary>Work an answer being given sets going outside its plans (OnMapTimed), which can carry its outcome.</summary>
        internal static void RegisterTimed(TimedThing k)
        {
            if (k != null && scopes.Count > 0) scopes[scopes.Count - 1].timed.Add(k);
        }

        /// <summary>
        /// No plan to tell it: the trees being felled or the saplings being planted for the answer tell it when they're
        /// done (OnMapTimed). False when there's none of that either: tell it now.
        /// </summary>
        private static bool TellWhenWorkDone(string told)
        {
            var timed = scopes.Count > 0 ? scopes[scopes.Count - 1].timed : lastTimed;
            lastTimed = null;
            var k = timed?.FirstOrDefault(x => x != null && x.text.NullOrEmpty() && (x.kind == TimedKind.Felling || x.kind == TimedKind.Planting));
            if (k == null) return false;
            k.text = told;
            return true;
        }

        internal static void Register(PlayOut p)
        {
            if (p != null && scopes.Count > 0) scopes[scopes.Count - 1].plays.Add(p);
        }

        /// <summary>
        /// A good memory the answer gives someone who takes part in what it set going: kept with the plan and given
        /// when it's over, to those who were there; if it falls through, to nobody (it never happened). False: give it now.
        /// </summary>
        public static bool Hold(Pawn p, ThoughtDef thought, Pawn about)
        {
            if (scopes.Count == 0 || p == null || thought == null) return false;
            var scope = scopes[scopes.Count - 1];
            if (scope.plays.Count == 0 || !thought.IsMemory || !Positive(thought)) return false;
            var play = scope.plays.FirstOrDefault(x => x.state != PlayState.Done && x.TakesPart(p));
            if (play == null) return false;
            play.moods.Add(new HeldMood { pawn = p, thought = thought, about = about, cause = Causes.Current });
            return true;
        }

        /// <summary>
        /// An answer's risk for someone who takes part in what it set going (a fight with <paramref name="other"/>, or a
        /// mental state): kept with the plan and set off partway into it, so the punch comes at the supper the words put
        /// it at, not where they stood when the answer was given. False: now.
        /// </summary>
        public static bool HoldRisk(Pawn p, Pawn other, MentalStateDef state, bool rivals, bool frayed = false)
        {
            if (scopes.Count == 0 || p == null) return false;
            var scope = scopes[scopes.Count - 1];
            var play = scope.plays.FirstOrDefault(x => x.state != PlayState.Done && (x.TakesPart(p) || x.named.Contains(p)));
            if (play == null) return false;
            play.risks.Add(new HeldRisk { pawn = p, other = other, state = state, rivals = rivals, frayed = frayed });
            return true;
        }

        /// <summary>
        /// What someone learns from an answer that sets something going they take part in (a lesson): kept with the plan
        /// and given when it's over to those who were there, like a held mood. False: give it now.
        /// </summary>
        public static bool HoldLearning(Pawn p, SkillDef skill, float xp)
        {
            if (scopes.Count == 0 || p == null || skill == null || xp <= 0f) return false;
            var scope = scopes[scopes.Count - 1];
            var play = scope.plays.FirstOrDefault(x => x.state != PlayState.Done && x.TakesPart(p));
            if (play == null) return false;
            play.moods.Add(new HeldMood { pawn = p, skill = skill, xp = xp, cause = Causes.Current });
            return true;
        }

        /// <summary>
        /// A faith's pull an answer gives toward <paramref name="by"/>'s faith (a talk at the table, a guest's prayers): kept with
        /// what the answer set going and given when it's over, while <paramref name="by"/> is still at the colony; to those who
        /// took part, or with <paramref name="anyone"/> to them whether they were there or not; if it falls through, to nobody.
        /// Never at the answer, so nobody comes round to a faith before sitting down (the review of the open ends). False: give
        /// it now.
        /// </summary>
        public static bool HoldSway(Pawn p, Pawn by, float amount, string cause, string note, bool anyone = false)
        {
            if (scopes.Count == 0 || p == null || by == null || amount <= 0f) return false;
            var scope = scopes[scopes.Count - 1];
            var play = scope.plays.FirstOrDefault(x => x.state != PlayState.Done && (anyone || x.TakesPart(p)));
            if (play == null) return false;
            play.moods.Add(new HeldMood { pawn = p, by = by, sway = amount, cause = cause, note = note, anyone = anyone });
            return true;
        }

        /// <summary>A good memory: a good mood, or a small moment that gives something else instead (RewardInstead).</summary>
        public static bool Positive(ThoughtDef t) =>
            t?.stages != null && t.stages.Count > 0 && t.stages[0] != null && (t.stages[0].baseMoodEffect > 0f || RewardInstead.On(t));

        /// <summary>
        /// Effects outside a dilemma or an event (a decree, an ambition, a calendar day), applied as an answer's are:
        /// the ones that play out first, each on its own so one failing can't stop the rest.
        /// </summary>
        public static void Run(List<DilemmaEffect> effects, DilemmaContext ctx, string context)
        {
            if (effects.NullOrEmpty() || ctx == null) return;
            using (Collect())
            {
                foreach (var e in Ordered(effects))
                {
                    try
                    {
                        e.Apply(ctx);
                    }
                    catch (Exception ex)
                    {
                        CouncilLog.ErrorOnce(context + " effect " + e.GetType().Name, ex);
                    }
                }
            }
        }

        // ---------------- Who can take part ----------------

        /// <summary>One of the colony's own people (not a guest, a prisoner or a lodger), old enough to take part.</summary>
        public static bool OurPerson(Pawn p) =>
            p != null && !p.Dead && p.RaceProps != null && p.RaceProps.Humanlike && p.Faction == Faction.OfPlayer && !p.IsPrisoner && !p.IsQuestLodger()
            && !p.DevelopmentalStage.Baby();

        /// <summary>
        /// Free to be called to something right now: here, up and about, not under arms, not in a mental state, not in a
        /// sickbed or in need of one, not bleeding, starving or exhausted, not caring for or carrying anyone, not doing
        /// something the player ordered, and not part of another gathering, ritual or caravan.
        /// </summary>
        public static bool CanTakePart(Pawn p, Map map)
        {
            if (!OurPerson(p) || !p.Spawned || p.Map != map) return false;
            if (!CanJoin(p)) return false;
            if (!p.Awake()) return false;
            var lord = p.GetLord();
            return lord == null || lord.LordJob is LordJob_PlayOut;
        }

        /// <summary>
        /// The part of <see cref="CanTakePart"/> that also holds while they're at it (asked every so often), with where
        /// they're going for it: never somewhere that would hurt them (PlaySafety.cs).
        /// </summary>
        public static bool CanJoin(Pawn p)
        {
            if (p == null || p.Dead || !p.Spawned || p.Downed || p.Drafted || p.InMentalState) return false;
            if (p.IsPrisoner || p.IsQuestLodger()) return false;
            // A traveller in the last hours before setting off is getting ready (Journeys/); one packing or walking out to
            // set off on their own (a season away, an envoy, the post's rider) is on their way (the review of casting, second
            // part: a gathering they were asked to before pulled them off the road).
            if (JourneyBook.Excused(p) || People.SettingOut(p)) return false;
            if (MedicalRest(p)) return false;
            var health = p.health?.hediffSet;
            if (health != null && health.BleedRateTotal > 0f) return false;
            var food = p.needs?.food;
            if (food != null && food.Starving) return false;
            var rest = p.needs?.rest;
            if (rest != null && rest.CurCategory >= RestCategory.Exhausted) return false;
            if (p.CurJob != null && p.CurJob.playerForced) return false;
            if (p.CurJob == null && p.carryTracker?.CarriedThing is Pawn) return false;
            if (MeetingAttendance.UrgentWork(p) != null) return false;
            // Where an answer has them going turned against them (the sun up over a vigil, rain on a thalassophobe): PlaySafety.cs.
            if (!PlaySafety.SafeWhereHeaded(p)) return false;
            return true;
        }

        /// <summary>
        /// Doing nothing that matters more than an answer's errand: idle, wandering, at ordinary work or at leisure. Never
        /// eating, sleeping, tending or rescuing someone, firefighting, or doing what the player ordered.
        /// </summary>
        public static bool Interruptible(Pawn p)
        {
            var job = p?.CurJob;
            if (job == null) return true;
            if (job.playerForced) return false;
            var d = job.def;
            if (d == null) return true;
            if (d == JobDefOf.Ingest || d == JobDefOf.LayDown || d == JobDefOf.LayDownResting || d == JobDefOf.Lovin || d == JobDefOf.TendPatient
                || d == JobDefOf.FeedPatient || d == JobDefOf.Rescue || d == JobDefOf.Capture || d == JobDefOf.Arrest) return false;
            if (job.workGiverDef != null) return !job.workGiverDef.emergency;
            if (d.joyKind != null) return true;
            return d == JobDefOf.Wait_Wander || d == JobDefOf.GotoWander || d == JobDefOf.Wait;
        }

        /// <summary>Hungry or tired enough that a long errand (a vigil, a work party) should let them go and see to it.</summary>
        public static bool NeedsPress(Pawn p)
        {
            var food = p?.needs?.food;
            if (food != null && food.CurCategory >= HungerCategory.UrgentlyHungry) return true;
            var rest = p?.needs?.rest;
            return rest != null && rest.CurCategory >= RestCategory.VeryTired;
        }

        /// <summary>In a sickbed, or ought to be.</summary>
        public static bool MedicalRest(Pawn p)
        {
            if (p.InBed() && (RestUtility.CurrentBed(p)?.Medical ?? false)) return true;
            if (p.CurJobDef == JobDefOf.LayDownResting) return true;
            return HealthAIUtility.ShouldSeekMedicalRest(p);
        }

        /// <summary>Why nobody should be called anywhere right now, or null: a threat, a gathering already going on, half the colony under arms.</summary>
        public static string WhyNotNow(Map map, bool gathering)
        {
            if (map == null || MapFacts.DangerOf(map) != StoryDanger.None || MapFacts.ThreatOn(map))
                return "CC_Play_Why_Danger".Translate();
            if (!gathering) return null;
            // The council meeting's own rules for when people can sit down together: no other gathering on, not half
            // the colony under arms, nobody bleeding. Each said as it was: "something else had everyone's attention" was
            // said for all of them (PlayOutMath.GatherWhyKey).
            int bar = (int)MeetingAttendance.Bar(map);
            return bar == 0 ? null : PlayOutMath.GatherWhyKey(bar).Translate().Resolve();
        }

        /// <summary>The pawn for one of a dilemma's or an event's people.</summary>
        public static Pawn Who(PlayWho who, DilemmaContext ctx)
        {
            if (ctx == null) return null;
            switch (who)
            {
                case PlayWho.A: return ctx.a;
                case PlayWho.B: return ctx.b;
                case PlayWho.X: return ctx.stranger;
                case PlayWho.Pet: return ctx.pet;
                case PlayWho.Group:
                {
                    var group = (ctx as HappeningContext)?.group;
                    if (group == null) return null;
                    foreach (var g in group)
                        if (g != null && !g.Dead && g.Spawned && (ctx.map == null || g.Map == ctx.map))
                            return g;
                    return null;
                }
                default: return null;
            }
        }

        /// <summary>
        /// A colonist ate something (from the meal hook): counted at a feast they're at, or one they were asked to and
        /// stepped away from to eat, so nobody is served a second plate.
        /// </summary>
        public static void Notify_Ate(Pawn p, Thing food)
        {
            if (p == null || food?.def?.ingestible == null) return;
            try
            {
                if (p.GetLord()?.LordJob is LordJob_PlayOut job)
                {
                    job.Notify_Ate(p, food);
                    return;
                }
                var lords = p.MapHeld?.lordManager?.lords;
                if (lords == null) return;
                foreach (var l in lords)
                    if (l?.LordJob is LordJob_PlayOut feast && feast.Invites(p))
                        feast.Notify_Ate(p, food);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("feast meal", e);
            }
        }
    }
}
