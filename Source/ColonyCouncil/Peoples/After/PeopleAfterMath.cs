using System;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>What an answer at the gate means for the colonist named in it: the main beats of the peoples' visits.</summary>
    public enum AfterBeat
    {
        None,
        /// <summary>Something given to the colony, or by it.</summary>
        Gift,
        /// <summary>A visitor shows a colonist how their people do a thing.</summary>
        Lesson,
        /// <summary>A colonist works beside the visitor at the visitor's own work.</summary>
        Beside,
        /// <summary>A visitor stands with a colonist at a grave of the colony's dead.</summary>
        Funeral,
        /// <summary>A colonist sees to the visitor's sick.</summary>
        Rescuer
    }

    /// <summary>One answer's after-effects, read from <see cref="PeopleAfterMath.Answers"/>.</summary>
    public sealed class AfterAnswer
    {
        /// <summary>The deed their people note (a FactionMemory kind), or null.</summary>
        public string deed;
        /// <summary>A refusal: the light turned-away note, only when chosen.</summary>
        public bool cold;
        /// <summary>The event's own code notes the deed (VaultSupply, VaultCraft): nothing more is noted here.</summary>
        public bool code;
        public AfterBeat beat;
        /// <summary>The colonist the beat is for: 'A', 'B' (A when there is no B), or ' ' for nobody named.</summary>
        public char who = ' ';
        /// <summary>The answer already gives that colonist a memory of its own (in its defs or its code): no second one.</summary>
        public bool ownThought;
        /// <summary>Something is carried out and handed to the visitor as a gift: sparkles at the hand-over.</summary>
        public bool gift;
    }

    /// <summary>
    /// The pure rules of what follows the peoples' visits (docs/content-B1-proposals.md, proposals 5 to 9): for every answer of
    /// the 49 touchpoints at the gate and the 11 callers and lore events, the deed the visitor's people note, the light
    /// note of a refusal, the beat for the colonist named and what their journal and the chronicle keep; the order's litters
    /// and the bell's graves after a fight; the words for when they were last turned away; who looks up at a moment on
    /// the map. Shared with the tests (Tools/Tests/PeopleAfterTests.cs); nothing here knows the game.
    /// </summary>
    public static class PeopleAfterMath
    {
        public const int DayTicks = 60000, HourTicks = 2500, YearDays = 60, SeasonDays = 15;

        // ================= The deeds =================

        /// <summary>The new kinds of deed (World/FactionMemory.cs, Kinds): a warm answer, a refusal, the order's litters, a bell's graves, their sick nursed.</summary>
        public const string MetAtGate = "metAtGate", TurnedAway = "turnedAway", LetCarry = "letCarry", LaidToRest = "laidToRest", Nursed = "nursed", CarriedOff = "carriedOff";

        /// <summary>
        /// One of the colony's own dead mourned with a people (proposal 11): the colony shared its grief with them, at the
        /// bell-keeper's funeral, the Roll read, the Mossborn's tree or the Wardens' lantern. Named for the dead, not the
        /// visitor, so a second people coming for the same dead knows the first came.
        /// </summary>
        public const string SharedGrief = "sharedGrief";

        /// <summary>The kinds an answer here may note: the memory's own and the new ones.</summary>
        public static readonly string[] Kinds = { MetAtGate, TurnedAway, Nursed, SharedGrief, "traded", "lentHands", "gaveGift", "sheltered", "mediated", "foundLost" };

        /// <summary>
        /// Every deed a gate answer notes stays under a debt of honour's size (FavourMath.MinSize, 10): a visit is a
        /// kindness, not a debt either way.
        /// </summary>
        public const int MaxGateWeight = 9;

        /// <summary>A refusal's note: weight 2, forgotten in about a year (MemoryMath.YearsRemembered(2) is 0.92 of a year).</summary>
        public const int TurnedAwayWeight = 2;

        /// <summary>The weight a gate answer notes its deed with, kept small: a trade 3 (the memory's own 1 is gone by the next day), a warm welcome 4, hands lent or a gift 5 to 6.</summary>
        public static int WeightOf(string kind)
        {
            switch (kind)
            {
                case TurnedAway: return TurnedAwayWeight;
                case "traded": return 3;
                case MetAtGate: return 4;
                case "gaveGift": return 5;
                case "lentHands":
                case "sheltered":
                case "mediated": return 6;
                case Nursed:
                case "foundLost": return 8;
                default: return 4;
            }
        }

        /// <summary>The visitor's name goes with the deed for these (their texts' _Name): the one met, given to, sheltered or nursed, or turned away.</summary>
        public static bool NamesVisitor(string kind) => kind == MetAtGate || kind == TurnedAway || kind == "gaveGift" || kind == "sheltered" || kind == Nursed;

        /// <summary>The colony's dead go with the deed for these: the one mourned.</summary>
        public static bool NamesDead(string kind) => kind == SharedGrief;

        /// <summary>
        /// Raiders the order carried off, as their own people note it (carriedOff, count n; one of the rescues their raid
        /// letters read as their:rescued): 4 and 2 more for each, under a debt's size.
        /// </summary>
        public static int CarriedWeight(int n) => n <= 0 ? 0 : Math.Min(MaxGateWeight, 4 + 2 * n);

        /// <summary>The order's note of the litters let through (letCarry), and the raiders' people's of a bell's graves (laidToRest): 5, under a debt's size.</summary>
        public const int LetCarryWeight = 5, LaidToRestWeight = 5;

        // ================= Every answer =================

        /// <summary>
        /// Every answer of the touchpoints and the callers, by event (its defName after "Rimfolk_Evt_"), in the defs' order.
        /// Each is the deed first ("cold" for a refusal, "none", "code" when the event's code notes it), then what else is
        /// true of it: a beat (Gift, Lesson, Beside, Funeral, Rescuer) and the colonist it is for (A or B), "own" when the
        /// answer already gives them a memory, "gift" when a gift is handed to the visitor. The test reads the defs and
        /// checks every answer is here, each refusal (SendAway without goodwill) cold, and the beats named in the labels.
        /// </summary>
        public static readonly Dictionary<string, string[]> Answers = new Dictionary<string, string[]>
        {
            // Release D: the Lantern Wardens, the Quiet Bell, the Circuit of Tamers, the Wheel.
            ["WardensHunt"] = new[] { "lentHands Beside A", MetAtGate, "cold" },
            ["PeltBuyer"] = new[] { "traded", "traded Lesson A", "cold" },
            ["WardensLantern"] = new[] { SharedGrief, SharedGrief, "cold" },
            ["BellForTheDead"] = new[] { MetAtGate, MetAtGate, "cold" },
            ["BellFuneral"] = new[] { SharedGrief, SharedGrief + " Funeral A", "cold" },
            ["BellVoidSigns"] = new[] { MetAtGate, MetAtGate, "cold" },
            ["TamerBout"] = new[] { MetAtGate, MetAtGate + " Lesson A", "cold" },
            ["EggTrade"] = new[] { "traded", "traded", "cold" },
            ["TamerStray"] = new[] { MetAtGate + " Gift A own", "gaveGift Gift A own gift", "gaveGift" },
            ["WheelMending"] = new[] { "traded", "cold", "traded Lesson A" },
            ["WheelScrap"] = new[] { "traded", "traded", "cold" },
            ["WheelWreck"] = new[] { "traded", "traded", "cold" },
            // Release E: the Conclave of the Glass, the Mossborn, the Banner, the Kiln Guild.
            ["GlassReading"] = new[] { "traded", MetAtGate + " Lesson A", "cold" },
            ["GlassRod"] = new[] { MetAtGate, MetAtGate + " Lesson A", "cold" },
            ["GlassLesson"] = new[] { MetAtGate + " Lesson A", MetAtGate + " Lesson A", "cold" },
            ["MossSaplings"] = new[] { MetAtGate, MetAtGate + " Beside A", "cold" },
            ["MossGraveTree"] = new[] { SharedGrief + " Funeral A own", SharedGrief + " Funeral A", "cold" },
            ["MossTreeTend"] = new[] { MetAtGate + " Beside A", MetAtGate, "cold" },
            ["BannerHire"] = new[] { "traded", MetAtGate + " Lesson B", "cold" },
            // A deserter: the Banner thanks the colony for none of it, and is owed nothing for a shut gate.
            ["BannerDeserter"] = new[] { "none", "none", "none" },
            ["BannerRoll"] = new[] { SharedGrief, SharedGrief + " Funeral A", "cold" },
            ["GuildCommission"] = new[] { "traded", MetAtGate + " Lesson B", "cold" },
            ["GuildCollects"] = new[] { "traded", "traded Lesson A", "cold" },
            ["GuildBid"] = new[] { "traded", MetAtGate, "cold" },
            // Release F: the Line, the Union, the Last Republic, the Fleet.
            ["LineMast"] = new[] { MetAtGate, MetAtGate + " Lesson A", "cold" },
            ["LineWire"] = new[] { "traded", "traded", "cold" },
            ["LineStorm"] = new[] { MetAtGate, "lentHands Beside A", "cold" },
            ["UnionDrill"] = new[] { "traded", "lentHands Beside A", "cold" },
            ["UnionGoods"] = new[] { "traded", MetAtGate + " Lesson A", "cold" },
            ["UnionStrike"] = new[] { "gaveGift gift", "mediated", "cold" },
            ["RepublicCensus"] = new[] { MetAtGate, MetAtGate + " Beside A", "cold" },
            ["RepublicPapers"] = new[] { MetAtGate, MetAtGate, "cold" },
            // The conscript sent is hands lent for a season; the exemption paid is neither.
            ["RepublicConscript"] = new[] { "lentHands", "none", "cold" },
            ["FleetShuttle"] = new[] { MetAtGate, "traded", "cold" },
            ["FleetSalvage"] = new[] { "traded", "traded Lesson A", "cold" },
            ["FleetSleeper"] = new[] { "sheltered", "sheltered", "cold" },
            // Release G: the Helix Works, the Lattice, the Choir, the Vault.
            ["HelixSample"] = new[] { "traded", "traded Lesson A", "cold" },
            ["HelixGeneWork"] = new[] { "traded", "traded", "cold" },
            ["HelixCase"] = new[] { "traded", "traded Lesson A", "cold" },
            ["HelixBatch"] = new[] { Nursed + " Rescuer A", "gaveGift gift", "cold" },
            ["LatticeRepair"] = new[] { "traded", "traded", "cold" },
            // A lost mech: sent word of, it is found; kept or let go home, nothing either way.
            ["LatticeLostMech"] = new[] { "foundLost", "none", "none" },
            ["LatticeParts"] = new[] { "traded", "traded Lesson A", "cold" },
            ["LatticeTurret"] = new[] { "traded", "traded Beside A", "cold" },
            ["ChoirListening"] = new[] { MetAtGate, MetAtGate, "cold" },
            ["ChoirArt"] = new[] { "traded", "traded Lesson A", "cold" },
            ["VaultBarter"] = new[] { "code", "code Gift", "cold" },
            ["VaultCraft"] = new[] { "code", "code Lesson B", "cold" },
            ["VaultChild"] = new[] { MetAtGate, MetAtGate, "cold" },
            // The callers and the lore (Rimfolk_Events_Peoples.xml, PeoplesC.xml, PeoplesLore.xml).
            ["OrderHealer"] = new[] { MetAtGate, "gaveGift Lesson B", "cold" },
            ["LeagueOutrider"] = new[] { MetAtGate, "cold" },
            ["PilgrimShelter"] = new[] { "sheltered", MetAtGate, "cold" },
            ["ScholarCopyist"] = new[] { MetAtGate + " Beside A own", MetAtGate + " Lesson A own", "cold" },
            ["RiverCatch"] = new[] { "traded", "traded", "cold" },
            ["EnclaveLander"] = new[] { MetAtGate, "cold" },
            ["OrderNurse"] = new[] { MetAtGate, MetAtGate + " Lesson B", "cold" },
            // Watching the walkers from the wall is neither a welcome nor a refusal.
            ["LongWalk"] = new[] { MetAtGate, MetAtGate, "gaveGift gift", "none" },
            ["Disputation"] = new[] { MetAtGate, MetAtGate + " Lesson A", "cold" },
            ["EnclaveSalvage"] = new[] { "traded", "cold" },
            ["RiverNets"] = new[] { MetAtGate + " Lesson A", MetAtGate, "cold" }
        };

        public const string Prefix = "Rimfolk_Evt_";

        private static readonly Dictionary<string, AfterAnswer[]> parsed = new Dictionary<string, AfterAnswer[]>();

        /// <summary>The answer's after-effects, or null for an event or an option that isn't one of these.</summary>
        public static AfterAnswer For(string defName, int option)
        {
            if (defName == null || !defName.StartsWith(Prefix) || option < 0) return null;
            string key = defName.Substring(Prefix.Length);
            if (!parsed.TryGetValue(key, out var all))
            {
                if (!Answers.TryGetValue(key, out var specs)) return null;
                all = specs.Select(Parse).ToArray();
                parsed[key] = all;
            }
            return option < all.Length ? all[option] : null;
        }

        /// <summary>One answer's words, read: the deed (or cold, none, code), then a beat, a colonist, "own", "gift".</summary>
        public static AfterAnswer Parse(string spec)
        {
            var a = new AfterAnswer();
            var words = (spec ?? "none").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return a;
            switch (words[0])
            {
                case "cold":
                    a.cold = true;
                    break;
                case "none":
                    break;
                case "code":
                    a.code = true;
                    break;
                default:
                    a.deed = words[0];
                    break;
            }
            for (int i = 1; i < words.Length; i++)
            {
                string w = words[i];
                if (w == "A" || w == "B") a.who = w[0];
                else if (w == "own") a.ownThought = true;
                else if (w == "gift") a.gift = true;
                else if (Enum.TryParse(w, out AfterBeat beat)) a.beat = beat;
                else throw new ArgumentException("an after-effect's word not known: " + w);
            }
            return a;
        }

        /// <summary>The warm answers: a deed noted (here or by the event's code). A welcome after a refusal is greeted.</summary>
        public static bool Warm(AfterAnswer a) => a != null && !a.cold && (a.deed != null || a.code);

        // ================= What the colony keeps =================

        /// <summary>The memory the colonist named gets for the beat (Defs/ThoughtDefs/Rimfolk_Thoughts_PeopleAfter.xml), or null.</summary>
        public static string ThoughtFor(AfterBeat beat)
        {
            switch (beat)
            {
                case AfterBeat.Lesson: return "Rimfolk_After_Lesson";
                case AfterBeat.Beside: return "Rimfolk_After_Beside";
                case AfterBeat.Funeral: return "Rimfolk_After_Funeral";
                case AfterBeat.Rescuer: return "Rimfolk_After_Rescuer";
                // A gift's memory is the answer's own (a stray home: Rimfolk_Evt_StrayHome).
                default: return null;
            }
        }

        /// <summary>The colonist named gets the beat's memory: there is one, and the answer gives them none of its own.</summary>
        public static bool GivesThought(AfterAnswer a) => a != null && ThoughtFor(a.beat) != null && a.who != ' ' && !a.ownThought;

        /// <summary>The journal line for the beat (Rimfolk_Journal_After, tagged by beat): a colonist named and the event without a journal of its own.</summary>
        public static bool WritesJournal(AfterAnswer a, bool eventHasJournal) => a != null && a.beat != AfterBeat.None && a.who != ' ' && !eventHasJournal;

        public static string JournalTag(AfterBeat beat) => beat.ToString().ToLowerInvariant();

        /// <summary>The chronicle keeps the gifts and the rescues of an event it would leave out (not notable).</summary>
        public static bool Chronicled(AfterAnswer a, bool notable) =>
            a != null && !notable && !a.cold && (a.beat == AfterBeat.Gift || a.beat == AfterBeat.Rescuer || a.deed == "gaveGift" || a.deed == Nursed || a.deed == "foundLost" || a.deed == "sheltered");

        // ================= A refusal remembered softly =================

        /// <summary>The next visitor speaks of a refusal this old at the soonest (the one refused is long gone by then), once.</summary>
        public const int SpeakAfterDays = 2;

        /// <summary>The refusals a visitor has spoken of, kept while the note lasts (PeopleAfterBook.said).</summary>
        public const int MaxSaid = 24;

        public static bool MaySpeak(int ageTicks, bool said, bool settled) => !said && !settled && ageTicks >= SpeakAfterDays * DayTicks;

        /// <summary>Which of <paramref name="count"/> refusals is spoken of this hour: the first that may be spoken of and whose people
        /// have a visitor here, or -1. A refusal by a people none of whom come (or who are hostile now) does not hold back another's.</summary>
        public static int SpokenOf(int count, Func<int, bool> due, Func<int, bool> visitorHere)
        {
            for (int i = 0; i < count; i++)
                if (due(i) && visitorHere(i)) return i;
            return -1;
        }

        /// <summary>How long ago, in words: "days" (under a week), "season" (within one), or "named" (last spring and the like).</summary>
        public static string WhenKey(int ageTicks) => ageTicks < 6 * DayTicks ? "days" : ageTicks < SeasonDays * DayTicks ? "season" : "named";

        /// <summary>A welcome after a refusal is greeted a while after the answer (the visitor's own word comes first).</summary>
        public const int WelcomeBackAfterTicks = HourTicks;

        // ================= The order's book =================

        /// <summary>A visit of the order after one that read out the same count reads it out again at this chance.</summary>
        public const float RepeatBookChance = 0.25f;

        /// <summary>
        /// The order's visitor reads out its book of the colony, once a visit: always when it holds more than the last time
        /// they read it out, else now and then.
        /// </summary>
        public static bool TellsBook(int carried, int kept, int told, float roll) => carried + kept > 0 && (carried + kept != told || roll < RepeatBookChance);

        /// <summary>The line's tag: what the book holds.</summary>
        public static string BookTag(int carried, int kept) => carried > 0 && kept > 0 ? "both" : carried > 0 ? "carried" : "kept";

        // ================= Their moments shown =================

        /// <summary>The moments that wait for their visitor at the place (a grave) or for the dark, shown once (PeopleSigns).</summary>
        public const string MomentBell = "bell", MomentRoll = "roll", MomentTree = "tree", MomentLantern = "lantern", MomentLamp = "lamp", MomentGlass = "glass";

        /// <summary>
        /// Each answer's key moment that had no sign of its own beyond the walk, by event (after "Rimfolk_Evt_"): the bell rung
        /// at the grave of the colony's dead, the Roll read or the tree planted there, the Warden's lantern and the
        /// bell-keeper's lamp after dark, the glass read. The others are shown in the events' own code (<see cref="InCode"/>).
        /// </summary>
        public static readonly Dictionary<string, string[]> Moments = new Dictionary<string, string[]>
        {
            ["WardensLantern"] = new[] { MomentLantern, MomentLantern, null },
            ["BellFuneral"] = new[] { MomentBell, MomentBell, null },
            ["BellVoidSigns"] = new[] { MomentLamp, MomentLamp, null },
            ["BannerRoll"] = new[] { MomentRoll, MomentRoll, null },
            ["MossGraveTree"] = new[] { MomentTree, MomentTree, null },
            ["GlassReading"] = new[] { MomentGlass, MomentGlass, null },
            ["GlassLesson"] = new[] { MomentGlass, MomentGlass, null }
        };

        /// <summary>
        /// The moments shown where the events' own code has them happen (Peoples/After/PeopleSigns.cs, by event and answer):
        /// the bell over each grave the Bell's undertakers dig, a stray home, the wreck's last piece, the rod set, the mast
        /// raised and climbed, and every gift handed over (the answers marked "gift").
        /// </summary>
        public static readonly string[] InCode = { "BellForTheDead 0", "TamerStray 0", "TamerStray 1", "WheelWreck 0", "WheelWreck 1", "GlassRod 0", "GlassRod 1", "LineMast 0", "LineMast 1", "LineStorm 0", "LineStorm 1" };

        public static string MomentOf(string defName, int option)
        {
            if (defName == null || !defName.StartsWith(Prefix) || option < 0) return null;
            return Moments.TryGetValue(defName.Substring(Prefix.Length), out var all) && option < all.Length ? all[option] : null;
        }

        /// <summary>A moment at a grave: shown when the visitor stands at it.</summary>
        public static bool AtPlace(string kind) => kind == MomentBell || kind == MomentRoll || kind == MomentTree;

        /// <summary>A light: shown once it is dark, wherever the visitor is.</summary>
        public static bool AfterDark(string kind) => kind == MomentLantern || kind == MomentLamp || kind == MomentGlass;

        // ================= Those who look up =================

        /// <summary>At most this many stop to watch a moment, within this many cells and in sight.</summary>
        public const int MaxWatchers = 3;

        public const float WatchRadius = 14f;

        /// <summary>After a fight, those who fought within this many hours and this far from the downed stop to watch the litters.</summary>
        public const int FoughtWithinHours = 6;

        public const float FoughtRadius = 30f;

        /// <summary>How long one stops to watch: 4 to 8 seconds.</summary>
        public static int WatchTicks(float roll) => 240 + (int)(Math.Max(0f, Math.Min(1f, roll)) * 240);

        /// <summary>A moment waits this long at most for its visitor to stand at the place (an hour's check).</summary>
        public const int MomentHours = 14;

        /// <summary>Near enough to the place for its moment: the bell rung at the grave, the glass read at the gate.</summary>
        public const float MomentRadius = 6f;

        /// <summary>Dark enough for a lamp's or the glass's light to show: the sky's glow below this.</summary>
        public const float DarkGlow = 0.4f;

        /// <summary>A lamp on the litter after dark, at most once in this many ticks of the walk.</summary>
        public const int LampEveryTicks = 180;

        /// <summary>A bearer says a word as they lift one onto the litter, at this chance.</summary>
        public const float LiftWordChance = 0.4f;
    }
}
