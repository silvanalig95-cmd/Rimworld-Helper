using System;

namespace ColonyCouncil
{
    /// <summary>Whether an everyday event is good or bad for the colony, or neither, by the game's own sign of it.</summary>
    public enum EventSign
    {
        Neutral,
        Good,
        Bad
    }

    /// <summary>
    /// Good and bad everyday events set apart (the player, 3 December 2026: "maybe it could even be kind of a option in the
    /// Rimfolk settings where I can have different event density modifiers that I can set. Be it good or bad ones"), and what
    /// the pace settings give in a usual year. Pure, so Tools/Tests and Tools/Balance use the same rules as the game
    /// (Story/EventSigns.cs reads the signs from the defs; Story/StoryPace.cs keeps the pace).
    /// <para>
    /// An everyday event (not a threat by its category) is good or bad by the letter it comes with: good news, bad news
    /// (or a threat's letter on an everyday event), or neither. The game's own events whose def names no letter (the code
    /// sends it) are good, bad or neither as the game's own files sort them; a mod's event that names none is neither, and
    /// so is one of Rimfolk's questions, unless it comes as a threat. The settings "Good everyday events" and "Bad everyday
    /// events" weigh them where a storyteller draws one event among many: the storyteller draws as many as before (the
    /// setting "Events from every storyteller" says how many), only which ones changes.
    /// </para>
    /// </summary>
    public static class EventPaceMath
    {
        /// <summary>The two settings' bounds and default: 0% never drawn, 100% as the game has it, 200% twice as likely.</summary>
        public const float Min = 0f, Max = 2f, Default = 1f;

        public static float Clamp(float f) => float.IsNaN(f) ? Default : f < Min ? Min : f > Max ? Max : f;

        /// <summary>Both at 100%: nothing is weighed.</summary>
        public static bool AsTheGame(float good, float bad) => Math.Abs(Clamp(good) - Default) < 0.001f && Math.Abs(Clamp(bad) - Default) < 0.001f;

        // ---------------- The sign ----------------

        /// <summary>The game's letters by their def names.</summary>
        public const string PositiveLetter = "PositiveEvent", NegativeLetter = "NegativeEvent", NeutralLetter = "NeutralEvent",
            ThreatSmallLetter = "ThreatSmall", ThreatBigLetter = "ThreatBig";

        /// <summary>A letter's sign: good news good, bad news or a threat's letter bad, the neutral one neither; null for none or a mod's own letter.</summary>
        public static EventSign? OfLetter(string letter)
        {
            switch (letter)
            {
                case PositiveLetter: return EventSign.Good;
                case NegativeLetter:
                case ThreatSmallLetter:
                case ThreatBigLetter: return EventSign.Bad;
                case NeutralLetter: return EventSign.Neutral;
                default: return null;
            }
        }

        /// <summary>
        /// The game's and its DLCs' everyday events at home whose defs name no letter, good as the game's own files sort them
        /// (Core's Incidents_Map_Misc.xml, "Good"), with the DLCs' kin of them: a baby in a pod, a wanderer with a disease.
        /// </summary>
        public static readonly string[] GameGood =
        {
            "ResourcePodCrash", "PsychicSoothe", "SelfTame", "AmbrosiaSprout", "FarmAnimalsWanderIn", "WandererJoin", "RefugeePodCrash", "RefugeePodCrash_Baby",
            "WandererJoinAbasia"
        };

        /// <summary>
        /// The same, bad (Core's "Bad"), with the DLCs' that harm the colony: Odyssey's floods, lava and drought, Anomaly's
        /// revenant, metalhorror and the cargo of unnatural things.
        /// </summary>
        public static readonly string[] GameBad =
        {
            "PsychicDrone", "ToxicFallout", "VolcanicWinter", "HeatWave", "ColdSnap", "Flashstorm", "ShortCircuit", "CropBlight", "Alphabeavers",
            "SeasonalFlooding", "LavaEmergence", "DroughtInitial", "RevenantEmergence", "MetalhorrorImplantation", "MysteriousCargoUnnaturalCorpse",
            "MysteriousCargoCube", "MysteriousCargoRevenantSpine"
        };

        /// <summary>An event's sign: by its def's letter, else the game's own sorting by its name, else neither.</summary>
        public static EventSign Of(string defName, string letter)
        {
            var s = OfLetter(letter);
            if (s.HasValue) return s.Value;
            if (defName != null)
            {
                if (Array.IndexOf(GameGood, defName) >= 0) return EventSign.Good;
                if (Array.IndexOf(GameBad, defName) >= 0) return EventSign.Bad;
            }
            return EventSign.Neutral;
        }

        /// <summary>
        /// One of Rimfolk's events: one that brings a fight is a threat, left to the threats' setting (neither here); any other by
        /// the letter it comes with, else bad when it comes as a threat (its red letter), else neither (a question).
        /// </summary>
        public static EventSign OfRimfolk(string letter, bool threat, bool battle) =>
            battle ? EventSign.Neutral : OfLetter(letter) ?? (threat ? EventSign.Bad : EventSign.Neutral);

        // ---------------- The weight ----------------

        /// <summary>The factor on an everyday event's chance where a storyteller draws one: the good ones by one setting, the bad by the other, the rest 1.</summary>
        public static float Weight(EventSign s, float good, float bad) => s == EventSign.Good ? Clamp(good) : s == EventSign.Bad ? Clamp(bad) : 1f;

        /// <summary>
        /// A pool drawn on a clock of its own (a way's named happenings): the factor on its everyday ones, after their weights
        /// by sign, that keeps their whole weight as it was, so they come as often as before and only their mix changes; 1 when
        /// nothing is left to weigh (all of them set to never).
        /// </summary>
        public static float Keep(float neutral, float goodWeight, float badWeight, float good, float bad)
        {
            float before = Math.Max(0f, neutral) + Math.Max(0f, goodWeight) + Math.Max(0f, badWeight);
            float after = Math.Max(0f, neutral) + Math.Max(0f, goodWeight) * Clamp(good) + Math.Max(0f, badWeight) * Clamp(bad);
            return before <= 0f || after <= 0f ? 1f : before / after;
        }

        /// <summary>
        /// Of the everyday events drawn, the shares good and bad once weighed, from their shares as the game has them
        /// (<paramref name="goodShare"/>, <paramref name="badShare"/>, the rest neither): one draw is still one event.
        /// </summary>
        public static void Shares(float goodShare, float badShare, float good, float bad, out float goodNow, out float badNow)
        {
            float g = Math.Max(0f, Nan0(goodShare)), b = Math.Max(0f, Nan0(badShare));
            if (g + b > 1f)
            {
                float s = g + b;
                g /= s;
                b /= s;
            }
            float n = 1f - g - b, gw = g * Clamp(good), bw = b * Clamp(bad), all = n + gw + bw;
            goodNow = all <= 0f ? 0f : gw / all;
            badNow = all <= 0f ? 0f : bw / all;
        }

        private static float Nan0(float f) => float.IsNaN(f) ? 0f : f;

        // ---------------- A usual year ----------------

        /// <summary>
        /// The shares of good and bad events in the classic storyteller's everyday pool at home as the game has it, by weight,
        /// when nothing better is known (no game to read): the base game with its DLCs, from their files, and Rimfolk's events at
        /// their half of the pool. In the game they are read from the defs loaded (Story/EventSigns.cs).
        /// </summary>
        public const float GameGoodShare = 0.2f, GameBadShare = 0.19f;

        /// <summary>
        /// The classic storyteller's parts (Cassandra's, as Tools/Balance/StorytellerSim.cs keeps them from the game's def):
        /// an everyday event about every 4.8 days; traders 5, visitors 4 and travellers 6 a year and an orbital trader about
        /// every 15 days; a threat cycle of 10.6 days with one or two big threats and a small one at 0.2 to 1 (four in five
        /// of them let through at a settled colony's points); two quests every 12 days.
        /// </summary>
        public const float MiscMtbDays = 4.8f, VisitsAYear = 19f, CycleDays = 10.6f, BigPerCycle = 1.5f, SmallPerCycle = 0.6f, SmallAccepted = 0.8f,
            QuestsAYear = 10f;

        /// <summary>What a usual year brings: every number a count a year.</summary>
        public struct Year
        {
            /// <summary>Everyday events: those the storyteller draws, and the traders' and travellers' visits.</summary>
            public float everyday;
            /// <summary>Of the everyday events, the good and the bad (only those drawn are either).</summary>
            public float good, bad;
            public float threats;
            /// <summary>Quests offered, and of them those out on the world map.</summary>
            public float quests, away;
        }

        /// <summary>
        /// A usual (settled) year with the classic storyteller at the settings: the everyday events by
        /// <paramref name="events"/>, the threats by <paramref name="threats"/>, the good and bad among those drawn by their
        /// settings from their shares as the game has them, the quests by the event density and those out on the world map by
        /// the quests' share (<paramref name="awayBefore"/> of the quests out on the world map as the game has it).
        /// </summary>
        public static Year ClassicYear(float events, float threats, float good, float bad, float goodShare, float badShare, float awayBefore, float awayShare)
        {
            float ev = StoryPaceMath.Clamp(events), th = StoryPaceMath.Clamp(threats);
            float drawn = StoryPaceMath.YearDays / StoryPaceMath.Mtb(MiscMtbDays, ev);
            Shares(goodShare, badShare, good, bad, out float g, out float b);
            var y = new Year
            {
                everyday = drawn + StoryPaceMath.Count(VisitsAYear, ev),
                good = drawn * g,
                bad = drawn * b,
                threats = StoryPaceMath.YearDays / CycleDays * (BigPerCycle + SmallPerCycle * SmallAccepted) * th,
                quests = StoryPaceMath.Count(QuestsAYear, ev)
            };
            y.away = y.quests * QuestPlaceMath.AwayAfter(awayBefore, awayShare);
            return y;
        }

        /// <summary>The same year as the game has it: everything at 100%, every quest at its own weight.</summary>
        public static Year GameYear(float goodShare, float badShare, float awayBefore) =>
            ClassicYear(1f, 1f, Default, Default, goodShare, badShare, awayBefore, QuestPlaceMath.MaxAwayShare);

        /// <summary>The everyday events that are neither good nor bad (the visits among them).</summary>
        public static float Neither(Year y) => Math.Max(0f, y.everyday - y.good - y.bad);

        /// <summary>Everything a year brings that the bars show: the everyday events and the threats.</summary>
        public static float Total(Year y) => Math.Max(0f, y.everyday) + Math.Max(0f, y.threats);

        /// <summary>
        /// A year's bar under the pace settings (UI/PaceSettingsLook.cs): its good, neither, bad and threats, in that order, each
        /// as a share of <paramref name="longest"/> (the larger of the two years' totals), so the settings' year and the game's
        /// compare by length; nothing for a year of none.
        /// </summary>
        public static float[] Bar(Year y, float longest)
        {
            var parts = new[] { Math.Max(0f, y.good), Neither(y), Math.Max(0f, y.bad), Math.Max(0f, y.threats) };
            if (longest <= 0f || float.IsNaN(longest)) return new float[4];
            for (int i = 0; i < parts.Length; i++) parts[i] /= longest;
            return parts;
        }

        /// <summary>A count for the line: whole, never below nothing.</summary>
        public static int Shown(float count) => float.IsNaN(count) || count <= 0f ? 0 : (int)Math.Round(count, MidpointRounding.AwayFromZero);
    }
}
