using System;

namespace ColonyCouncil
{
    /// <summary>
    /// How much a god wants to involve itself on a map now (the player, 2 December 2026: "they should not always be too
    /// common by default. while there can always be a random general chance, but it should also be dynamic depending on what
    /// happens in the game, whether the god "wants to involve themselves", meaning when something appropriate to the god
    /// happens, when there is interest or belief in the god on the map character's, whether a god is satisfied or angry with
    /// pawns based on their beliefs &amp; actions etc. it should not just be completely random"). Every one of the gods' own
    /// doings on the map and in the world takes its chance times this will (Gods/GodWill.cs reads the game; docs/review-gods-pace.md
    /// has the sources and the table), and where a doing first picks a god, the god is picked by it. Three reasons, each
    /// 0 to 1, and a small random base:
    /// <list type="bullet">
    /// <item>the world's call (<see cref="Call"/>): something fitting the god on the map now or lately (its stirs, a deed in its
    /// domain, what the colony did that it cares about, a quarrel it is in);</item>
    /// <item>interest and belief on the map (<see cref="Interest"/>): how many of the map's people hold it or dread it, a place
    /// of its own, offerings and prayers lately, whether the colony knows of it or its faith holds it;</item>
    /// <item>its temper (<see cref="Temper"/>): its standing with the colony, glad or angry alike (to reward, to punish); an
    /// indifferent one least.</item>
    /// </list>
    /// With none of them a god keeps <see cref="Base"/> of its chance (never nothing: nobody can say it will not come); with
    /// one reason it comes about as often as before this rule, or a little less; with every reason at once up to <see cref="Most"/>. No blanket
    /// cap: each doing keeps its own gap, ramp and memory (GodPaceMath). Hidden state like the gods' favour: never shown, told
    /// or put in words. No game types, so Tools/Tests and Tools/Balance read the same numbers.
    /// </summary>
    public static class GodWillMath
    {
        /// <summary>The share of its chance a god with no reason at all keeps: the small random base (rare, never nothing).</summary>
        public const float Base = 0.12f;

        /// <summary>The most a god's will multiplies its chance by, with every reason at once.</summary>
        public const float Most = 1.3f;

        /// <summary>How far each reason alone lifts the will from <see cref="Base"/> toward <see cref="Most"/> at its strongest.</summary>
        public const float CallPull = 0.8f, InterestPull = 0.6f, TemperPull = 0.6f;

        /// <summary>
        /// A god's will (from <see cref="Base"/> to <see cref="Most"/>): its call, its interest and its temper (each 0 to 1)
        /// taken together, each lifting what the others leave (<see cref="Reason"/>).
        /// </summary>
        public static float Will(float call, float interest, float temper) => Base + (Most - Base) * Reason(call, interest, temper);

        /// <summary>How much reason a god has, 0 to just under 1: each reason lifts what the others leave, so two together count more than one, never past all.</summary>
        public static float Reason(float call, float interest, float temper) =>
            1f - (1f - CallPull * Clamp01(call)) * (1f - InterestPull * Clamp01(interest)) * (1f - TemperPull * Clamp01(temper));

        /// <summary>The will of a god with one reason at its strongest and none other: about what the chance was before the will was read (1).</summary>
        public static float OneReason(float pull) => Base + (Most - Base) * Clamp01(pull);

        // ================= The world's call =================

        /// <summary>The days counted as lately: deeds in a domain (a big harvest, a funeral, a great beast, a threat beaten off) and what the colony did that moved the god.</summary>
        public const int DeedDays = 10, ActDays = 10;

        /// <summary>What a deed in its own domain calls, one in its second domain, and each thing the colony did that moved it (an offering, a festival, harm to what it holds sacred).</summary>
        public const float DeedCall = 0.35f, SecondDeedCall = 0.15f, ActCall = 0.25f;

        /// <summary>A quarrel it is in now (the drama between the gods).</summary>
        public const float QuarrelCall = 0.3f;

        /// <summary>The colony's doing moved the god at least this much (either way) to count as something it cares about.</summary>
        public const float ActFrom = 3f;

        /// <summary>
        /// The world's call on a god (0 to 1): how strongly its stirs hold on the map now (<paramref name="stir"/>, 0 to 1:
        /// GodNear.Situation), deeds in its domain lately (in its second domain, at less), the colony's doings lately that moved
        /// it either way, and a quarrel it is in. Each lifts what the others leave.
        /// </summary>
        public static float Call(float stir, int deeds, int secondDeeds, int acts, bool quarrel)
        {
            double left = 1.0 - Clamp01(stir);
            left *= Math.Pow(1.0 - DeedCall, Math.Max(0, Math.Min(6, deeds)));
            left *= Math.Pow(1.0 - SecondDeedCall, Math.Max(0, Math.Min(6, secondDeeds)));
            left *= Math.Pow(1.0 - ActCall, Math.Max(0, Math.Min(6, acts)));
            if (quarrel) left *= 1.0 - QuarrelCall;
            return Clamp01((float)(1.0 - left));
        }

        // ================= Interest and belief on the map =================

        /// <summary>
        /// A belief counts from leaning toward the god (PawnGodsMath.LeansFrom) and in full from devotion (PawnGodsMath.DevotedFrom);
        /// dread counts as much as holding: a god feared is a god minded.
        /// </summary>
        public const float BelieverFrom = 10f, BelieverFull = 55f;

        /// <summary>How much one of the map's people minds the god (0 to 1), from how strongly they hold it and dread it (0 to 100 each).</summary>
        public static float Believer(float hold, float dread)
        {
            float most = Math.Max(Nan0(hold), Nan0(dread));
            return Clamp01((most - BelieverFrom) / (BelieverFull - BelieverFrom));
        }

        /// <summary>The believers' sum at which the people's share is about two thirds (one devoted and a leaner or two).</summary>
        public const float BelieversScale = 1.5f;

        /// <summary>The share the map's people give (0 to 1) from the sum of each one's <see cref="Believer"/>: one devoted about half, three nearly all.</summary>
        public static float People(float believers) => Clamp01((float)(1.0 - Math.Exp(-Math.Max(0f, Nan0(believers)) / BelieversScale)));

        /// <summary>What a place of its own on the map adds, each offering and each prayer to it lately (three at most counted), the colony knowing of it, the colony's faith holding it.</summary>
        public const float PlaceShare = 0.3f, OfferingShare = 0.15f, PrayerShare = 0.1f, KnownShare = 0.1f, FaithShare = 0.2f;

        /// <summary>The days counted as lately for offerings and prayers.</summary>
        public const int WorshipDays = 10;

        /// <summary>
        /// Interest and belief on the map (0 to 1): its believers (<see cref="People"/>), a place of its own there, offerings and
        /// prayers to it lately, the colony's book knowing of it, the colony's faith holding it. A god nobody on the map knows or
        /// minds has none.
        /// </summary>
        public static float Interest(float believers, int places, int offerings, int prayers, bool known, bool colonyFaith)
        {
            double left = 1.0 - People(believers);
            if (places > 0) left *= 1.0 - PlaceShare;
            left *= Math.Pow(1.0 - OfferingShare, Math.Max(0, Math.Min(3, offerings)));
            left *= Math.Pow(1.0 - PrayerShare, Math.Max(0, Math.Min(3, prayers)));
            if (known) left *= 1.0 - KnownShare;
            if (colonyFaith) left *= 1.0 - FaithShare;
            return Clamp01((float)(1.0 - left));
        }

        // ================= Its temper =================

        /// <summary>A standing (-100 to 100, GodsMath) within this of nothing is indifference; from <see cref="StrongFrom"/> either way it is all temper.</summary>
        public const float IndifferentWithin = 15f, StrongFrom = 70f;

        /// <summary>How strong a god's temper with the colony is (0 to 1), glad or angry alike: none while it is indifferent.</summary>
        public static float Temper(float standing)
        {
            float a = Math.Abs(Nan0(standing));
            return Clamp01((a - IndifferentWithin) / (StrongFrom - IndifferentWithin));
        }

        // ================= Using it =================

        /// <summary>A doing's chance with the god's will on it (kept within 0 and 1).</summary>
        public static float Chance(float chance, float will)
        {
            if (float.IsNaN(chance) || chance <= 0f) return 0f;
            return Clamp01(chance * (float.IsNaN(will) ? 1f : Math.Max(0f, will)));
        }

        /// <summary>A god's weight when a doing picks one god among several: its own weight times its will.</summary>
        public static float Weight(float weight, float will) => float.IsNaN(weight) || weight <= 0f ? 0f : weight * (float.IsNaN(will) ? 1f : Math.Max(0f, will));

        /// <summary>How much more a god's doing leans to someone who holds it or dreads it, at the most (one who minds it fully).</summary>
        public const float LeanMost = 2f;

        /// <summary>
        /// The weight of one of the colony when a god's doing picks whom it is about: a little more for each step they hold it or
        /// dread it (a god leans to those it is pleased or angry with, as they feel it), never nothing for anyone.
        /// </summary>
        public static float Lean(float hold, float dread) => 1f + LeanMost * Believer(hold, dread);

        private static float Nan0(float v) => float.IsNaN(v) ? 0f : v;

        private static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));
    }
}
