using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// What a god means by the colony now (the player, 6 December 2026: "it really feels like a god, a higher power that has
    /// intentions and also character ... not ... constant god events popping up all the time. They should be selective, and it
    /// should make sense when they interact into the world, and it should feel special"). One at a time for each god: to be
    /// known, to test someone, to reward, to punish a slight, to claim a place or a person, to oppose a rival god, to warn of
    /// something coming, or to be left alone. Hidden state like favour and the will: never shown, told or put in a number.
    /// </summary>
    [Flags]
    public enum GodIntent
    {
        None = 0,
        /// <summary>To be known: to make itself felt to a colony that barely minds it.</summary>
        Known = 1,
        /// <summary>To test someone: a devotee, a newcomer, one who made a vow, the colony in a hard season.</summary>
        Test = 2,
        /// <summary>To reward: a deed in its domain, gifts, a festival kept, a test passed.</summary>
        Reward = 4,
        /// <summary>To punish a slight: its sacred things harmed, its dead left lying, its place torn down, a test failed.</summary>
        Punish = 8,
        /// <summary>To claim a place or a person: the dead, the dying, a newborn, one in despair, its own place.</summary>
        Claim = 16,
        /// <summary>To oppose a rival god: the rival's place on the land, the rival at work here, a quarrel between them.</summary>
        Oppose = 32,
        /// <summary>To warn of a danger coming: a hard season, hunger, its own stir turning dangerous.</summary>
        Warn = 64,
        /// <summary>To be left alone: asked too much of, it withdraws; its doings fall quiet for a while.</summary>
        Alone = 128,
        /// <summary>Every intention a happening can serve (to be left alone is served by none).</summary>
        Any = Known | Test | Reward | Punish | Claim | Oppose | Warn
    }

    /// <summary>
    /// What a happening of the gods is in a god's arc: a small sign; a real act (one that announces itself with its own omens is
    /// a herald: a coming, an anger forewarned); a moment between the colony's own people with a god's colour; or a step that
    /// follows another doing (not paced here: what it follows already was).
    /// </summary>
    public enum GodBeat
    {
        Follow,
        Sign,
        Act,
        Herald,
        Between
    }

    /// <summary>Where a god's arc stands: signs first, then the act, then what follows it.</summary>
    public enum GodArcStage
    {
        None,
        Signs,
        Act,
        After
    }

    /// <summary>How an arc ended, as the colony's standing with the god moved while it ran.</summary>
    public enum GodArcEnd
    {
        None,
        /// <summary>The colony did what the god wanted (its standing rose).</summary>
        Answered,
        /// <summary>The colony went against it (its standing fell).</summary>
        Spurned,
        /// <summary>Neither.</summary>
        Passed,
        /// <summary>The act never found its moment.</summary>
        Faded
    }

    /// <summary>What on the map gave a god its intention.</summary>
    public enum IntentCause
    {
        /// <summary>Nothing in particular: the random general chance (the player, 2 December 2026).</summary>
        Whim,
        Stir,
        Believers,
        Devotee,
        Vow,
        Prayers,
        Newcomer,
        Deed,
        Gifts,
        Festival,
        Offence,
        Neglect,
        Desecration,
        Death,
        Birth,
        Dying,
        Despair,
        RivalPlace,
        RivalActing,
        Quarrel,
        HardSeason,
        Hunger,
        Danger,
        Pestered,
        /// <summary>What one of its own acts answers is on the land (its reason, as the happening reads it).</summary>
        Ready,
        /// <summary>Its last arc was answered: the next leans to a reward.</summary>
        Answered,
        /// <summary>Its last arc was spurned: the next leans to a punishment.</summary>
        Spurned
    }

    /// <summary>
    /// The rules of the gods' intentions (Gods/GodIntentions.cs reads the game; docs/gods-intentions.md has the design and the
    /// numbers). Pure, so Tools/Tests reads and simulates the same:
    /// <list type="bullet">
    /// <item>Each god has at most one intention toward the colony, chosen by its character (<see cref="Lean"/>) from what
    /// happened on the map (<see cref="Calls"/>, <see cref="Choose"/>), formed as often as it wants to act
    /// (<see cref="FormChance"/>: GodWill, the way to play, the times).</item>
    /// <item>It pursues it through a short arc of the happenings that already exist (<see cref="Step"/>): a sign or two,
    /// then the act, then a few days of what follows; then it rests (<see cref="RestDays"/>).</item>
    /// <item>Every happening's chance goes through <see cref="Scale"/>: a real act only in its god's act, a sign mostly in
    /// an arc, a moment between the colony's people more often where its god is at work; a quiet stretch for the other gods
    /// after a great act; two arcs at a home at once at most.</item>
    /// <item>What colonists make of it is their own guess (<see cref="Guess"/>), right more often than not, never told as
    /// fact; the next arc remembers how the last one ended (<see cref="Outcome"/>).</item>
    /// </list>
    /// </summary>
    public static class GodIntentionsMath
    {
        public static readonly GodIntent[] Intents =
            { GodIntent.Known, GodIntent.Test, GodIntent.Reward, GodIntent.Punish, GodIntent.Claim, GodIntent.Oppose, GodIntent.Warn, GodIntent.Alone };

        // ================= The pace =================

        /// <summary>At most this many gods pursue an intention at one home at once.</summary>
        public const int MaxActive = 2;

        /// <summary>A new intention at a home no sooner than this many days after the last one began there.</summary>
        public const float FormGapDays = 4f;

        /// <summary>The act no sooner than this long after the first sign; without a sign, the act may come after this long anyway.</summary>
        public const float SignDaysMin = 1f, SignDaysMax = 4f;

        /// <summary>The act's window: no act in it and the intention fades.</summary>
        public const float ActDays = 12f;

        /// <summary>An intention served by signs (to be known, to warn) waits this long in its act for a last sign or a fitting act.</summary>
        public const float SignsOnlyDays = 6f;

        /// <summary>What follows the act: this many days of echoes before the arc ends.</summary>
        public const float AfterDays = 3f;

        /// <summary>An intention that is served by signs alone (to be known, to warn) is done after this many signs.</summary>
        public const int SignsEnough = 2;

        /// <summary>A god left alone keeps to itself this long.</summary>
        public const float AloneDays = 10f;

        /// <summary>After any god's act, the other gods' acts wait this long at the colony (a quiet stretch).</summary>
        public const float QuietDays = 6f;

        /// <summary>A god whose intention faded or passed without an act rests this long.</summary>
        public const float FadeRestDays = 8f;

        /// <summary>How long a god rests after its act, by its nature: the patient and the cold longest, the playful and the capricious least.</summary>
        public static float RestDays(GodNature n)
        {
            switch (n)
            {
                case GodNature.Patient:
                case GodNature.Cold:
                    return 30f;
                case GodNature.Grieving:
                    return 28f;
                case GodNature.Proud:
                    return 24f;
                case GodNature.Generous:
                case GodNature.Jealous:
                    return 22f;
                case GodNature.Wrathful:
                    return 20f;
                default:
                    return 16f;
            }
        }

        /// <summary>How long a god rests after an arc ends: after its act by its nature, else a short while.</summary>
        public static float RestAfter(GodNature n, bool acted) => acted ? RestDays(n) : FadeRestDays;

        // ================= How a happening's chance is scaled =================

        /// <summary>An act in its god's act stage, and a herald (an act with its own omens) from the signs on, this much likelier.</summary>
        public const float ActBoost = 6f, HeraldBoost = 4f;

        /// <summary>A god pursuing an intention acts with at least this will, whatever drew it (it has decided).</summary>
        public const float ArcWill = 0.7f;

        /// <summary>
        /// A sign's share: one that fits the intention in its signs, in its act and after it; one that doesn't; with no
        /// intention (the land's small things, now and then); while the god rests after an act.
        /// </summary>
        public const float SignBoost = 3f, SignInAct = 0.6f, SignAfter = 1f, SignOff = 0.4f, SignAlone = 0.2f, SignResting = 0.1f;

        /// <summary>A moment between the colony's people: one that fits its god's intention, one that doesn't, and with no intention (their own belief carries it).</summary>
        public const float BetweenFits = 1.5f, BetweenOff = 0.6f, BetweenAlone = 0.35f;

        /// <summary>During another god's quiet stretch: a sign's share and a moment's.</summary>
        public const float QuietSign = 0.5f, QuietBetween = 0.6f;

        /// <summary>A god left alone: everything of it this share.</summary>
        public const float AloneDamp = 0.15f;

        /// <summary>
        /// The factor on a happening's chance (in place of the bare will): <paramref name="will"/> is GodWill's,
        /// <paramref name="stage"/> the god's arc at this home (None: no intention here), <paramref name="intent"/> what it
        /// pursues, <paramref name="fits"/> whether the happening can serve it, <paramref name="resting"/> the god rests after an
        /// act, <paramref name="quiet"/> another god acted at the colony lately. A follow-on step keeps the bare will.
        /// </summary>
        public static float Scale(GodBeat beat, GodArcStage stage, GodIntent intent, bool fits, bool resting, bool quiet, float will)
        {
            will = float.IsNaN(will) ? 1f : Math.Max(0f, will);
            if (beat == GodBeat.Follow) return will;
            bool arc = stage != GodArcStage.None;
            if (arc && intent == GodIntent.Alone) return beat == GodBeat.Act || beat == GodBeat.Herald ? 0f : will * AloneDamp;
            float decided = arc ? Math.Max(will, ArcWill) : will;
            switch (beat)
            {
                case GodBeat.Act:
                case GodBeat.Herald:
                {
                    if (!arc || !fits || quiet) return 0f;
                    if (stage == GodArcStage.Act) return decided * (beat == GodBeat.Herald ? HeraldBoost : ActBoost);
                    if (stage == GodArcStage.Signs && beat == GodBeat.Herald) return decided * HeraldBoost;
                    return 0f;
                }
                case GodBeat.Sign:
                {
                    float f = !arc ? resting ? SignResting : SignAlone
                        : !fits ? SignOff
                        : stage == GodArcStage.Signs ? SignBoost
                        : stage == GodArcStage.Act ? SignInAct
                        : SignAfter;
                    if (quiet) f *= QuietSign;
                    return decided * f;
                }
                default:
                {
                    float f = !arc ? BetweenAlone : fits ? BetweenFits : BetweenOff;
                    if (quiet) f *= QuietBetween;
                    return will * f;
                }
            }
        }

        /// <summary>
        /// A god's own act that the gate's chances don't pace (the walking god's anger) is held back as Scale holds an act:
        /// in another god's quiet stretch, or while its intention is to be left alone.
        /// </summary>
        public static bool HeldBack(bool quiet, GodIntent intent) => quiet || intent == GodIntent.Alone;

        /// <summary>The walking god's anger is an act: it can serve only to punish.</summary>
        public const GodIntent WalkAngerFits = GodIntent.Punish;

        // ================= An arc, day by day =================

        /// <summary>Whether an intention needs an act to be done: to be known and to warn are served by signs too; to be left alone by none.</summary>
        public static bool NeedsAct(GodIntent i) => i == GodIntent.Test || i == GodIntent.Reward || i == GodIntent.Punish || i == GodIntent.Claim || i == GodIntent.Oppose;

        /// <summary>
        /// An arc's next stage after a day (the act itself moves it to After when it comes): from its signs to its act once a
        /// sign was seen a day ago or the signs' days are over; an intention served by signs done after enough of them; the
        /// act's window over (faded, or passed when signs served it); what follows over (ended: the caller reads how, by
        /// <see cref="Outcome"/>). <paramref name="end"/> is None while it runs.
        /// </summary>
        public static GodArcStage Step(GodIntent intent, GodArcStage stage, float daysInStage, int signs, bool acted, out GodArcEnd end)
        {
            end = GodArcEnd.None;
            if (float.IsNaN(daysInStage)) daysInStage = 0f;
            if (intent == GodIntent.Alone)
            {
                if (daysInStage >= AloneDays)
                {
                    end = GodArcEnd.Passed;
                    return GodArcStage.None;
                }
                return GodArcStage.Signs;
            }
            switch (stage)
            {
                case GodArcStage.Signs:
                    if (!NeedsAct(intent) && signs >= SignsEnough) return GodArcStage.After;
                    if (signs >= 1 && daysInStage >= SignDaysMin || daysInStage >= SignDaysMax) return GodArcStage.Act;
                    return GodArcStage.Signs;
                case GodArcStage.Act:
                    if (acted) return GodArcStage.After;
                    if (!NeedsAct(intent) && signs >= SignsEnough) return GodArcStage.After;
                    if (daysInStage >= (NeedsAct(intent) ? ActDays : SignsOnlyDays))
                    {
                        end = !NeedsAct(intent) && signs > 0 ? GodArcEnd.Passed : GodArcEnd.Faded;
                        return GodArcStage.None;
                    }
                    return GodArcStage.Act;
                case GodArcStage.After:
                    if (daysInStage >= AfterDays)
                    {
                        end = GodArcEnd.Passed;
                        return GodArcStage.None;
                    }
                    return GodArcStage.After;
                default:
                    return GodArcStage.None;
            }
        }

        /// <summary>The colony's standing with the god moved this much (either way) while the arc ran, to count as answered or spurned.</summary>
        public const float AnswerFrom = 3f;

        /// <summary>How an arc that ran its course ended: answered, spurned or neither, by how far the standing moved while it ran; faded stays faded.</summary>
        public static GodArcEnd Outcome(GodArcEnd end, float favourMoved)
        {
            if (end == GodArcEnd.Faded || end == GodArcEnd.None) return end;
            if (float.IsNaN(favourMoved)) return GodArcEnd.Passed;
            if (favourMoved >= AnswerFrom) return GodArcEnd.Answered;
            if (favourMoved <= -AnswerFrom) return GodArcEnd.Spurned;
            return GodArcEnd.Passed;
        }

        /// <summary>A god's last arc counts toward its next for this many days after it ended.</summary>
        public const float ChainDays = 45f;

        /// <summary>What a god's last arc calls for in its next: an answered one a reward, a spurned one a punishment; none for the rest.</summary>
        public static IntentCause? Chain(GodIntent last, GodArcEnd end)
        {
            if (last == GodIntent.None || last == GodIntent.Alone) return null;
            if (end == GodArcEnd.Answered && last != GodIntent.Reward) return IntentCause.Answered;
            if (end == GodArcEnd.Spurned && last != GodIntent.Punish) return IntentCause.Spurned;
            return null;
        }

        // ================= Choosing an intention =================

        /// <summary>
        /// How strongly a cause calls for each intention (its share of the cause's strength): a death for the dead to be
        /// claimed, a deed for a reward, an offence for a punishment and a little for a warning, and so on.
        /// </summary>
        public static IList<(GodIntent intent, float share)> Calls(IntentCause c)
        {
            switch (c)
            {
                case IntentCause.Whim: return new[] { (GodIntent.Known, 0.5f), (GodIntent.Test, 0.6f), (GodIntent.Reward, 0.5f) };
                case IntentCause.Stir: return new[] { (GodIntent.Known, 0.5f), (GodIntent.Warn, 0.5f) };
                case IntentCause.Believers: return new[] { (GodIntent.Known, 0.5f), (GodIntent.Test, 0.4f), (GodIntent.Reward, 0.3f) };
                case IntentCause.Devotee: return new[] { (GodIntent.Test, 0.8f), (GodIntent.Reward, 0.4f) };
                case IntentCause.Vow: return new[] { (GodIntent.Test, 1f) };
                case IntentCause.Prayers: return new[] { (GodIntent.Reward, 0.6f), (GodIntent.Test, 0.5f), (GodIntent.Alone, 0.15f) };
                case IntentCause.Newcomer: return new[] { (GodIntent.Test, 0.7f), (GodIntent.Known, 0.5f) };
                case IntentCause.Deed: return new[] { (GodIntent.Reward, 1f) };
                case IntentCause.Gifts: return new[] { (GodIntent.Reward, 0.8f), (GodIntent.Known, 0.2f) };
                case IntentCause.Festival: return new[] { (GodIntent.Reward, 1f), (GodIntent.Known, 0.3f) };
                case IntentCause.Offence: return new[] { (GodIntent.Punish, 1f), (GodIntent.Warn, 0.3f) };
                case IntentCause.Neglect: return new[] { (GodIntent.Punish, 0.6f), (GodIntent.Known, 0.5f), (GodIntent.Alone, 0.3f) };
                case IntentCause.Desecration: return new[] { (GodIntent.Punish, 1f) };
                case IntentCause.Death: return new[] { (GodIntent.Claim, 1f), (GodIntent.Warn, 0.2f) };
                case IntentCause.Birth: return new[] { (GodIntent.Claim, 0.7f), (GodIntent.Reward, 0.5f) };
                case IntentCause.Dying: return new[] { (GodIntent.Claim, 0.9f), (GodIntent.Test, 0.4f) };
                case IntentCause.Despair: return new[] { (GodIntent.Claim, 0.8f), (GodIntent.Test, 0.4f), (GodIntent.Warn, 0.4f) };
                case IntentCause.RivalPlace: return new[] { (GodIntent.Oppose, 0.8f) };
                case IntentCause.RivalActing:
                case IntentCause.Quarrel:
                    return new[] { (GodIntent.Oppose, 1f) };
                case IntentCause.HardSeason: return new[] { (GodIntent.Warn, 0.9f), (GodIntent.Test, 0.4f) };
                case IntentCause.Hunger: return new[] { (GodIntent.Warn, 0.9f), (GodIntent.Test, 0.3f) };
                case IntentCause.Danger: return new[] { (GodIntent.Warn, 1f) };
                case IntentCause.Pestered: return new[] { (GodIntent.Alone, 1f) };
                case IntentCause.Answered: return new[] { (GodIntent.Reward, 1f) };
                case IntentCause.Spurned: return new[] { (GodIntent.Punish, 1f) };
                default: return new (GodIntent, float)[0];
            }
        }

        /// <summary>The strength of the causes the game reads (0 to 1): each a fixed weight, or per thing counted up to a cap.</summary>
        public const float WhimStrength = 0.15f, DevoteeStrength = 0.45f, VowStrength = 0.6f, PrayerStrength = 0.15f, NewcomerStrength = 0.5f,
            DeedStrength = 0.35f, GiftStrength = 0.2f, FestivalStrength = 0.8f, OffenceStrength = 0.35f, NeglectStrength = 0.4f, DesecrationStrength = 0.9f,
            DeathStrength = 0.8f, BirthStrength = 0.6f, DyingStrength = 0.6f, DespairStrength = 0.6f, RivalPlaceStrength = 0.35f, RivalActingStrength = 0.4f,
            QuarrelStrength = 0.5f, HungerStrength = 0.6f, DangerStrength = 0.7f, PesteredStrength = 0.5f, ChainStrength = 0.6f;

        /// <summary>The prayers or gifts lately (in ten days) at which a cold god feels pestered.</summary>
        public const int PesteredFrom = 6;

        /// <summary>A strength from a count: <paramref name="each"/> a thing, lifting what the others leave, never past all.</summary>
        public static float Counted(int n, float each) => n <= 0 ? 0f : Clamp01((float)(1.0 - Math.Pow(1.0 - Clamp01(each), Math.Min(n, 8))));

        /// <summary>
        /// Whether a god of these domains minds a cause at all: the dead for the gods of the dead and the void, a birth for those
        /// of the growing, the herd, the hearth and healing, and so on; the rest are every god's. Its second domain counts at
        /// <see cref="SecondShare"/>.
        /// </summary>
        public static float Cares(IntentCause c, GodDomain first, GodDomain second)
        {
            GodDomain[] d;
            switch (c)
            {
                case IntentCause.Death: d = new[] { GodDomain.Dead, GodDomain.Void }; break;
                case IntentCause.Dying: d = new[] { GodDomain.Dead, GodDomain.Void, GodDomain.Healing }; break;
                case IntentCause.Birth: d = new[] { GodDomain.Wild, GodDomain.Hunt, GodDomain.Harvest, GodDomain.Hearth, GodDomain.Healing }; break;
                case IntentCause.Despair: d = new[] { GodDomain.Void, GodDomain.Night, GodDomain.Healing }; break;
                case IntentCause.Hunger: d = new[] { GodDomain.Harvest, GodDomain.Dead, GodDomain.Void, GodDomain.Hearth }; break;
                case IntentCause.Newcomer: d = new[] { GodDomain.Way, GodDomain.Hearth }; break;
                case IntentCause.Danger: d = new[] { GodDomain.Storm, GodDomain.Night, GodDomain.Wild, GodDomain.Waters }; break;
                default: return 1f;
            }
            if (Array.IndexOf(d, first) >= 0) return 1f;
            return Array.IndexOf(d, second) >= 0 ? SecondShare : 0f;
        }

        /// <summary>A cause in a god's second domain counts this much.</summary>
        public const float SecondShare = 0.6f;

        /// <summary>
        /// Each god's character as intentions it leans to (1 is ordinary): from its lore (docs/gods-pantheon-brainstorm.md) and
        /// its nature. Hollin warns and rewards more than she punishes; Smoulder tests and punishes, being proud; Ennu tests and
        /// rewards hospitality; the Hunger claims and tests and hardly ever rewards; Helios gives without looking and never
        /// punishes; Tamiu claims the dead; Murmur rewards and punishes hard; Revel tests. A god not in the table leans by its
        /// nature alone.
        /// </summary>
        public static float Lean(string key, GodNature nature, GodIntent i)
        {
            float[] row = Row(key) ?? NatureRow(nature);
            int at = Array.IndexOf(Intents, i);
            return at < 0 ? 0f : row[at];
        }

        // The rows, in the order of Intents: Known, Test, Reward, Punish, Claim, Oppose, Warn, Alone.
        private static float[] Row(string key)
        {
            switch (key)
            {
                case "Hollin": return new[] { 0.6f, 0.5f, 1.0f, 0.8f, 0.6f, 0.4f, 1.2f, 0.2f };
                case "Smoulder": return new[] { 0.8f, 1.3f, 0.8f, 1.2f, 0.5f, 0.6f, 0.7f, 0.3f };
                case "Bellwether": return new[] { 0.8f, 1.1f, 1.0f, 0.6f, 0.7f, 0.3f, 1.0f, 0.5f };
                case "Morel": return new[] { 0.5f, 0.4f, 0.9f, 1.1f, 1.3f, 0.6f, 0.9f, 0.2f };
                case "Ennu": return new[] { 1.0f, 1.3f, 1.1f, 0.5f, 0.3f, 0.3f, 0.5f, 0.1f };
                case "Pip": return new[] { 1.3f, 0.7f, 1.0f, 0.8f, 0.3f, 0.4f, 0.6f, 0.2f };
                case "Cirrus": return new[] { 1.1f, 0.5f, 0.8f, 0.8f, 0.3f, 1.1f, 1.1f, 0.3f };
                case "Hush": return new[] { 0.4f, 1.0f, 0.5f, 0.8f, 1.1f, 0.3f, 1.3f, 1.0f };
                case "Undertow": return new[] { 0.6f, 1.2f, 0.2f, 0.7f, 1.4f, 1.0f, 0.2f, 0.1f };
                case "Helios": return new[] { 1.1f, 0.1f, 1.4f, 0.1f, 0.3f, 0.3f, 0.5f, 0.1f };
                case "Selene": return new[] { 0.7f, 0.6f, 1.1f, 1.1f, 0.4f, 0.8f, 0.9f, 0.5f };
                case "Mog": return new[] { 0.6f, 1.1f, 0.6f, 0.8f, 1.4f, 0.6f, 0.7f, 0.6f };
                case "Murmur": return new[] { 0.8f, 0.7f, 1.2f, 1.2f, 0.3f, 0.5f, 0.9f, 0.3f };
                case "Ducat": return new[] { 0.9f, 1.0f, 1.2f, 0.9f, 0.3f, 0.4f, 0.3f, 0.1f };
                case "Revel": return new[] { 1.0f, 1.3f, 1.0f, 0.7f, 0.8f, 0.4f, 0.2f, 0.1f };
                default: return null;
            }
        }

        private static float[] NatureRow(GodNature n)
        {
            switch (n)
            {
                case GodNature.Proud: return new[] { 0.9f, 1.1f, 0.8f, 1.2f, 0.6f, 0.7f, 0.7f, 0.4f };
                case GodNature.Jealous: return new[] { 0.7f, 0.9f, 0.6f, 1.1f, 0.8f, 1.3f, 0.5f, 0.3f };
                case GodNature.Generous: return new[] { 0.9f, 0.8f, 1.3f, 0.6f, 0.5f, 0.4f, 0.8f, 0.2f };
                case GodNature.Capricious: return new[] { 1.2f, 1.1f, 0.9f, 0.9f, 0.5f, 0.8f, 0.7f, 0.3f };
                case GodNature.Wrathful: return new[] { 0.7f, 0.8f, 0.8f, 1.4f, 0.5f, 0.8f, 0.8f, 0.2f };
                case GodNature.Playful: return new[] { 1.3f, 1.0f, 1.0f, 0.6f, 0.3f, 0.5f, 0.5f, 0.2f };
                case GodNature.Cold: return new[] { 0.6f, 0.9f, 0.6f, 0.8f, 0.9f, 0.5f, 1.1f, 1.0f };
                case GodNature.Grieving: return new[] { 0.6f, 0.7f, 0.8f, 0.7f, 1.1f, 0.4f, 1.0f, 0.6f };
                default: return new[] { 0.8f, 0.7f, 1.0f, 0.7f, 0.6f, 0.5f, 1.2f, 0.4f };
            }
        }

        /// <summary>
        /// What one of a god's own acts answers is on the land now (its reason, as the happening reads it: trees felled for the
        /// roots, a death for the mourner): the god's eye falls on it, and the intentions that act serves are called this
        /// strongly, for an ordinary reason and a strong one. A reason seen counts for <see cref="ReadyDays"/>.
        /// </summary>
        public const float ReadyOrdinary = 0.5f, ReadyStrong = 0.8f, ReadyDays = 3f;

        public static float ReadyStrength(GodPaceMath.Trigger t) => t == GodPaceMath.Trigger.Strong ? ReadyStrong : t == GodPaceMath.Trigger.Ordinary ? ReadyOrdinary : 0f;

        /// <summary>
        /// The intentions a god's causes call for, each by its character (<see cref="Lean"/>): each cause adds its strength
        /// times its share to an intention, lifting what the others leave (two causes count more than one, never past all);
        /// each of its acts whose reason is on the land (<paramref name="ready"/>: what it serves, how strongly) calls what it
        /// serves. Intentions the god has no way to pursue (<paramref name="can"/> false) are left out.
        /// </summary>
        public static Dictionary<GodIntent, float> Scores(IEnumerable<(IntentCause cause, float strength)> causes, string key, GodNature nature, Func<GodIntent, bool> can = null,
            IEnumerable<(GodIntent fits, float strength)> ready = null)
        {
            var left = new Dictionary<GodIntent, double>();
            void Add(GodIntent intent, float s)
            {
                if (can != null && !can(intent)) return;
                double l = left.TryGetValue(intent, out var x) ? x : 1.0;
                left[intent] = l * (1.0 - Clamp01(s));
            }
            if (causes != null)
                foreach (var (cause, strength) in causes)
                {
                    float s = Clamp01(strength);
                    if (s <= 0f) continue;
                    foreach (var (intent, share) in Calls(cause)) Add(intent, s * share);
                }
            if (ready != null)
                foreach (var (fits, strength) in ready)
                {
                    float s = Clamp01(strength);
                    if (s <= 0f) continue;
                    foreach (var i in Intents)
                        if (i != GodIntent.Alone && (fits & i) != 0)
                            Add(i, s);
                }
            var scores = new Dictionary<GodIntent, float>();
            foreach (var kv in left)
            {
                float v = Clamp01((float)(1.0 - kv.Value) * Lean(key, nature, kv.Key));
                if (v > 0f) scores[kv.Key] = v;
            }
            return scores;
        }

        /// <summary>
        /// The intention a god takes up from its scores (<see cref="Scores"/>): the stronger likelier, by its score squared, with
        /// <paramref name="roll"/> in [0, 1). None when nothing calls for any.
        /// </summary>
        public static (GodIntent intent, float score) Choose(Dictionary<GodIntent, float> scores, float roll)
        {
            if (scores == null || scores.Count == 0) return (GodIntent.None, 0f);
            double total = 0;
            foreach (var i in Intents)
                if (scores.TryGetValue(i, out var s) && s > 0f)
                    total += s * s;
            if (total <= 0) return (GodIntent.None, 0f);
            double x = Clamp01(float.IsNaN(roll) ? 0f : roll) * total;
            GodIntent last = GodIntent.None;
            foreach (var i in Intents)
            {
                if (!scores.TryGetValue(i, out var s) || s <= 0f) continue;
                last = i;
                if (x < s * s) return (i, s);
                x -= s * s;
            }
            return (last, scores[last]);
        }

        /// <summary>The day's chance a god takes up an intention: this times its strongest call, its will, the way to play and the times.</summary>
        public const float FormBase = 0.25f;

        /// <summary>
        /// The day's chance a god takes up an intention: <see cref="FormBase"/> times the score of the one it would take, its
        /// will (GodWill: its call, the people's belief, its temper; a devout colony draws it more), the way to play's lever
        /// on the gods and the times (<paramref name="timeLean"/>, 1 for now).
        /// </summary>
        /// <summary>
        /// The times' lean on how often a god takes something up (Story/Times/): a time of signs draws the gods most at its
        /// height, a hard time a little (hard years, sickness, war, the old powers: people pray more), a quiet time lets them
        /// be; stronger with the times' setting (0 off, 1 light, 2 usual, 3 strong). Never below half.
        /// </summary>
        public static float TimeLean(string key, string stage, int strength)
        {
            if (strength <= 0 || string.IsNullOrEmpty(key)) return 1f;
            float s = strength == 1 ? 1f : strength == 2 ? 1.5f : 2f;
            float lean;
            switch (key)
            {
                case "signs": lean = stage == "heart" ? 0.6f : stage == "early" ? 0.35f : 0.2f; break;
                case "hardyears": case "sickness": case "war": case "oldpowers": lean = 0.15f; break;
                case "quiet": lean = -0.25f; break;
                default: return 1f;
            }
            return Math.Max(0.5f, 1f + lean * s);
        }

        public static float FormChance(float score, float will, float lever = 1f, float timeLean = 1f)
        {
            if (float.IsNaN(score) || score <= 0f) return 0f;
            float w = float.IsNaN(will) ? 0f : Math.Max(0f, Math.Min(GodWillMath.Most, will));
            float l = float.IsNaN(lever) ? 1f : Math.Max(0f, lever);
            float t = float.IsNaN(timeLean) ? 1f : Math.Max(0f, timeLean);
            return Clamp01(FormBase * Clamp01(score) * w * l * t);
        }

        /// <summary>
        /// Whether a god can pursue an intention at all: one served by signs needs nothing more; one that needs an act needs an
        /// act of its own that serves it (<see cref="Of"/>), one every god has in the world (a kindness, an anger, a rival's
        /// undoing: GodHealth, GodDrama), or a coming where it can come (<paramref name="comes"/>: as the stranger, a sacred
        /// animal or rising from the land; <see cref="ComingFits"/>).
        /// </summary>
        public static bool Can(string key, GodIntent i, bool comes)
        {
            if (i == GodIntent.None) return false;
            if (!NeedsAct(i)) return true;
            if (i == GodIntent.Reward || i == GodIntent.Punish || i == GodIntent.Oppose) return true;
            foreach (var h in OwnHappeningsMath.All)
            {
                if (OwnHappeningsMath.GodOf(h) != key) continue;
                var (beat, fits) = Of(h);
                if ((beat == GodBeat.Act || beat == GodBeat.Herald) && (fits & i) != 0) return true;
            }
            return comes && (ComingFits & i) != 0;
        }

        /// <summary>
        /// Whether a god takes up an intention now: one served by signs always; one that needs an act only when it has a way to
        /// act on it now (<paramref name="ways"/>, what its acts could serve today: an act whose reason is on the land or whose
        /// occasion is free of its gap, its coming free of the comings' gaps, a kindness where it is pleased, an anger where it
        /// is displeased, a quarrel free of its gap). A god does not set out to do what the land gives it no way to.
        /// </summary>
        public static bool Open(GodIntent i, GodIntent ways) => i != GodIntent.None && (!NeedsAct(i) || (ways & i) != 0);

        // ================= What each of the gods' own happenings is in an arc =================

        /// <summary>What a coming is (the stranger at the gate, the sacred animal, a god rising): a herald, with its omens.</summary>
        public const GodIntent ComingFits = GodIntent.Known | GodIntent.Test | GodIntent.Reward | GodIntent.Claim | GodIntent.Warn;

        // The gods' other doings (not own happenings), each a sign or an act serving these (their callers pass them):
        /// <summary>Signs: the weather answering (a change in its standing), the rock rumbling over deep mining, a god's share of the priest's dreams and a storyline's dream, the dead's keeper at a new grave, a god seen going by (the old powers).</summary>
        public const GodIntent WeatherFits = GodIntent.Reward | GodIntent.Punish | GodIntent.Known, DeepFits = GodIntent.Warn | GodIntent.Known,
            DreamFits = GodIntent.Any, GraveFits = GodIntent.Claim | GodIntent.Warn, PassingFits = GodIntent.Known | GodIntent.Warn;

        /// <summary>Acts: the moon returning a deed, the void's hunger answering despair (a claim, a test).</summary>
        public const GodIntent ReturnFits = GodIntent.Reward | GodIntent.Punish, VoidFits = GodIntent.Claim | GodIntent.Test;

        /// <summary>The beat and the intentions each happening can serve (every one is listed; GodIntentionsTests checks it).</summary>
        public static (GodBeat beat, GodIntent fits) Of(OwnHappening h) => Table.TryGetValue(h, out var x) ? x : (GodBeat.Sign, GodIntent.Any);

        /// <summary>Every happening is in the table.</summary>
        public static bool Listed(OwnHappening h) => Table.ContainsKey(h);

        private static readonly Dictionary<OwnHappening, (GodBeat, GodIntent)> Table = Build();

        private static Dictionary<OwnHappening, (GodBeat, GodIntent)> Build()
        {
            var t = new Dictionary<OwnHappening, (GodBeat, GodIntent)>();
            void S(OwnHappening h, GodIntent f) => t[h] = (GodBeat.Sign, f);
            void A(OwnHappening h, GodIntent f) => t[h] = (GodBeat.Act, f);
            void F(OwnHappening h, GodIntent f) => t[h] = (GodBeat.Follow, f);
            void B(OwnHappening h, GodIntent f) => t[h] = (GodBeat.Between, f);
            const GodIntent K = GodIntent.Known, T = GodIntent.Test, R = GodIntent.Reward, P = GodIntent.Punish, C = GodIntent.Claim, O = GodIntent.Oppose,
                W = GodIntent.Warn, N = GodIntent.Alone, Y = GodIntent.Any;

            // Hollin
            A(OwnHappening.HollinRoots, P);
            S(OwnHappening.HollinDryads, W | K);
            F(OwnHappening.HollinWalk, K | C);
            A(OwnHappening.HollinOldTree, R);
            A(OwnHappening.HollinCleanGround, R | C);
            B(OwnHappening.HollinBound, R | T);
            B(OwnHappening.HollinStumps, P | W);
            // Smoulder
            A(OwnHappening.SmoulderBargain, T);
            A(OwnHappening.SmoulderName, R);
            F(OwnHappening.SmoulderHeat, W);
            F(OwnHappening.SmoulderStretch, K);
            A(OwnHappening.SmoulderBurn, P);
            B(OwnHappening.SmoulderPraise, R);
            B(OwnHappening.SmoulderNearMiss, W | T);
            B(OwnHappening.SmoulderForgeNight, K);
            // Bellwether
            F(OwnHappening.BellwetherRoad, K | R);
            F(OwnHappening.BellwetherHorn, W);
            A(OwnHappening.BellwetherHurt, T);
            S(OwnHappening.BellwetherLast, K | W);
            A(OwnHappening.BellwetherNewborn, R | C);
            B(OwnHappening.BellwetherTold, K);
            B(OwnHappening.BellwetherSpared, T | R);
            B(OwnHappening.BellwetherNaming, K | C);
            // Morel
            A(OwnHappening.MorelMourner, C);
            S(OwnHappening.MorelRing, W | P | C);
            F(OwnHappening.MorelThreads, P | W);
            F(OwnHappening.MorelBreath, C | K);
            A(OwnHappening.MorelFoxfire, R | K);
            B(OwnHappening.MorelWasted, P | W);
            B(OwnHappening.MorelSealed, C | O);
            // Ennu
            F(OwnHappening.EnnuTest, T);
            A(OwnHappening.EnnuBowl, R);
            F(OwnHappening.EnnuTales, K);
            F(OwnHappening.EnnuKindest, R);
            B(OwnHappening.EnnuWelcomed, R | T);
            B(OwnHappening.EnnuWaitedUp, R);
            B(OwnHappening.EnnuBurying, C | R);
            // Pip
            S(OwnHappening.PipWontStop, K | P);
            S(OwnHappening.PipStars, K | W);
            S(OwnHappening.PipTurret, R | K);
            F(OwnHappening.PipSulk, P | W);
            A(OwnHappening.PipFinished, R);
            B(OwnHappening.PipTwoHands, R);
            B(OwnHappening.PipTalked, K);
            B(OwnHappening.PipWake, C);
            // Cirrus
            F(OwnHappening.CirrusStar, K);
            F(OwnHappening.CirrusFall, R | T);
            S(OwnHappening.CirrusAurora, K | R);
            S(OwnHappening.CirrusThunder, W | K | O);
            S(OwnHappening.CirrusGlory, K);
            B(OwnHappening.CirrusTwoWatchers, K);
            B(OwnHappening.CirrusCloudShape, K | O);
            B(OwnHappening.CirrusFireRain, R | W);
            // Hush
            S(OwnHappening.HushWord, W);
            A(OwnHappening.HushVigil, T);
            A(OwnHappening.HushEdge, C | K);
            A(OwnHappening.HushGrave, P | C);
            A(OwnHappening.HushWindbreak, R | T);
            B(OwnHappening.HushCoat, T | R);
            B(OwnHappening.HushNoise, N | W);
            // Undertow
            F(OwnHappening.UndertowShun, P);
            A(OwnHappening.UndertowDrift, C | T);
            A(OwnHappening.UndertowEar, C | T);
            B(OwnHappening.UndertowWhisper, C | T);
            B(OwnHappening.UndertowLampOut, C | W);
            B(OwnHappening.UndertowHunger, T | C);
            // Helios
            F(OwnHappening.HeliosLookBack, K);
            F(OwnHappening.HeliosFruit, R);
            S(OwnHappening.HeliosDawn, K | R);
            A(OwnHappening.HeliosRipen, R);
            A(OwnHappening.HeliosSaplings, R);
            B(OwnHappening.HeliosSun, R);
            B(OwnHappening.HeliosAlike, R | T);
            B(OwnHappening.HeliosShade, W | R);
            // Selene
            F(OwnHappening.SeleneMorning, R | P);
            S(OwnHappening.SeleneWater, K);
            S(OwnHappening.SeleneWatch, R | W);
            S(OwnHappening.SeleneDarkFace, W | O);
            S(OwnHappening.SeleneTide, K | W);
            B(OwnHappening.SeleneSorry, P | T);
            B(OwnHappening.SeleneSameDream, K | W);
            // Murmur
            A(OwnHappening.MurmurSong, R | T);
            A(OwnHappening.MurmurGiveBack, R);
            S(OwnHappening.MurmurFrogs, K | R);
            S(OwnHappening.MurmurFishRain, R | K);
            A(OwnHappening.MurmurSpring, R | W);
            B(OwnHappening.MurmurSplash, K);
            B(OwnHappening.MurmurFrogIn, K);
            // Ducat
            F(OwnHappening.DucatTrail, P | K);
            S(OwnHappening.DucatPurse, R | K);
            A(OwnHappening.DucatBeetle, R | T);
            A(OwnHappening.DucatLostCaravan, R | T);
            B(OwnHappening.DucatPassed, R | T);
            B(OwnHappening.DucatMiser, P);
            B(OwnHappening.DucatRepaid, R);
            // Tamiu (key Mog)
            A(OwnHappening.MogThreshold, C);
            S(OwnHappening.MogLostDead, C | W);
            S(OwnHappening.MogGraveWatch, C | W);
            S(OwnHappening.MogStrayCat, K | C);
            B(OwnHappening.MogGraveCat, C);
            B(OwnHappening.MogRiddle, T);
            B(OwnHappening.MogMouser, K);
            // Revel
            A(OwnHappening.RevelLongNight, R);
            A(OwnHappening.RevelVision, T);
            S(OwnHappening.RevelCraving, C | P);
            A(OwnHappening.RevelStash, T | R);
            F(OwnHappening.RevelBinge, T);
            A(OwnHappening.RevelLetGo, R | T);
            A(OwnHappening.RevelSatyr, K | T);
            A(OwnHappening.RevelCup, T);
            B(OwnHappening.RevelRivalsCup, T | R);
            B(OwnHappening.RevelWager, T);
            // Between the colony's people, of whichever god their people hold
            B(OwnHappening.FaithDare, K | T);
            B(OwnHappening.FaithCameThrough, R | C);
            B(OwnHappening.FaithSides, O);
            B(OwnHappening.FaithLittleShrine, K);
            B(OwnHappening.FaithTurned, O | K);
            B(OwnHappening.FaithTakenOffering, P | T);
            B(OwnHappening.FaithBookRead, Y);
            B(OwnHappening.FaithWeddingSign, R | W);
            B(OwnHappening.FaithRaiderWord, C);
            B(OwnHappening.FaithGift, O | R);
            B(OwnHappening.FaithBargain, T | P);
            B(OwnHappening.FaithLightning, P | O);
            return t;
        }

        // ================= What the colonists make of it =================

        /// <summary>The share of guesses that read a god's intention rightly, and how much more for one who believes readily (0 to 1).</summary>
        public const float GuessRight = 0.55f, GuessCredence = 0.25f, GuessMost = 0.85f;

        /// <summary>
        /// What one of the colony takes a god's intention to be after its first sign (<paramref name="credence"/> 0 to 1: how
        /// readily they believe): right more often than not, else what it is easily taken for (a warning for a threat, a test
        /// for a punishment, a reward for a god wanting to be known). Never told as fact.
        /// </summary>
        public static GodIntent Guess(GodIntent truth, float credence, float roll, float pick)
        {
            if (truth == GodIntent.None) return GodIntent.None;
            float right = Math.Min(GuessMost, GuessRight + GuessCredence * Clamp01(credence));
            if (Clamp01(float.IsNaN(roll) ? 0f : roll) < right) return truth;
            var others = Mistaken(truth);
            int i = Math.Min(others.Length - 1, (int)(Clamp01(float.IsNaN(pick) ? 0f : pick) * others.Length));
            return others[i];
        }

        /// <summary>What an intention is easily mistaken for.</summary>
        public static GodIntent[] Mistaken(GodIntent truth)
        {
            switch (truth)
            {
                case GodIntent.Known: return new[] { GodIntent.Warn, GodIntent.Reward };
                case GodIntent.Test: return new[] { GodIntent.Punish, GodIntent.Claim };
                case GodIntent.Reward: return new[] { GodIntent.Known, GodIntent.Test };
                case GodIntent.Punish: return new[] { GodIntent.Warn, GodIntent.Test };
                case GodIntent.Claim: return new[] { GodIntent.Warn, GodIntent.Punish };
                case GodIntent.Oppose: return new[] { GodIntent.Punish, GodIntent.Warn };
                case GodIntent.Warn: return new[] { GodIntent.Punish, GodIntent.Known };
                default: return new[] { GodIntent.Punish, GodIntent.Known };
            }
        }

        /// <summary>A guess came true: the act that came serves what was guessed.</summary>
        public static bool CameTrue(GodIntent guessed, GodIntent actFits) => guessed != GodIntent.None && (actFits & guessed) != 0;

        private static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));
    }
}
