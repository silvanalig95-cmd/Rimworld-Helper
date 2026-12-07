using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>What a people's work on the colony's map is, for those who come to watch it (<see cref="PeopleOnlookMath"/>).</summary>
    public sealed class OnlookWork
    {
        /// <summary>The topic: the Doing line, the lines said, the skill learned and the risk go by it.</summary>
        public string topic;
        /// <summary>The skill a watcher who knows the trade learns a little of (a SkillDef's name).</summary>
        public string skill;
        /// <summary>The small risk of standing close: "burn" (sparks at a wreck) or "bruise" (a carcass rolled at a skinning); null for none.</summary>
        public string hurt;
    }

    /// <summary>
    /// The pure rules of the onlookers at the peoples' work (docs/content-B1-proposals.md, proposal 10): which of the peoples'
    /// jobs on the colony's map are worth watching and what each is about, how often the colony's people at leisure come to
    /// watch, how long they stay (a child longest), who learns a little, and the small risk of standing close (the player's
    /// answer, 7 December 2026: "Yes, rarely", a burn or a bruise about one time in thirty). Shared with the tests
    /// (Tools/Tests/PeopleLateTests.cs); nothing here knows the game.
    /// </summary>
    public static class PeopleOnlookMath
    {
        public const int HourTicks = 2500, DayTicks = 60000;

        public const string Wreck = "wreck", Skin = "skin", Mast = "mast", Drill = "drill", Mech = "mech", Road = "road", Sick = "sick", Build = "build",
            Mend = "mend", Plants = "plants";

        /// <summary>Every topic, for the words and the tests.</summary>
        public static readonly string[] Topics = { Wreck, Skin, Mast, Drill, Mech, Road, Sick, Build, Mend, Plants };

        private static OnlookWork W(string topic, string skill, string hurt = null) => new OnlookWork { topic = topic, skill = skill, hurt = hurt };

        /// <summary>
        /// The peoples' work on the map, by job (the JobDefs in Defs/Misc/Rimfolk_Peoples*_Misc.xml and
        /// Rimfolk_PeopleEvents*_Misc.xml): the Wheel stripping a wreck and the Fleet cutting a chunk, the Wardens skinning a
        /// beast, the Line's mast and wire, the Union's drill and the ground worked, the Lattice's mech-tenders, a road, a
        /// crossing or a pad laid, the hospitallers' rounds in their sickhouse, a turret, a hull, a frame, a post or stones
        /// raised, things mended and the guild's work, saplings planted and trees tended. Jobs done on one of the colony
        /// (a limb fitted, a gene written), at a grave, or that are no work to look at (singing, listening, standing by) are
        /// not here.
        /// </summary>
        public static readonly Dictionary<string, OnlookWork> Work = new Dictionary<string, OnlookWork>
        {
            ["Rimfolk_PeoplesD_Strip"] = W(Wreck, "Crafting", "burn"),
            ["Rimfolk_PeoplesF_CutChunk"] = W(Wreck, "Crafting", "burn"),
            ["Rimfolk_PeoplesD_Skin"] = W(Skin, "Cooking", "bruise"),
            ["Rimfolk_PEv4_Dress"] = W(Skin, "Cooking", "bruise"),
            ["Rimfolk_PeoplesF_RaiseMast"] = W(Mast, "Construction"),
            ["Rimfolk_PeoplesF_ClimbMast"] = W(Mast, "Construction"),
            ["Rimfolk_PEv7_String"] = W(Mast, "Construction"),
            ["Rimfolk_PEv7_Climb"] = W(Mast, "Construction"),
            ["Rimfolk_PeoplesF_Drill"] = W(Drill, "Mining"),
            ["Rimfolk_PEv6_Drill"] = W(Drill, "Mining"),
            ["Rimfolk_PEv7_Sink"] = W(Drill, "Mining"),
            ["Rimfolk_PEv9_CutRock"] = W(Drill, "Mining"),
            ["Rimfolk_PeoplesG_Repair"] = W(Mech, "Crafting"),
            ["Rimfolk_PeoplesG_Relink"] = W(Mech, "Crafting"),
            ["Rimfolk_PEv9_TendMech"] = W(Mech, "Crafting"),
            ["Rimfolk_PEv9_Relink"] = W(Mech, "Crafting"),
            ["Rimfolk_PEv3_LayRoad"] = W(Road, "Construction"),
            ["Rimfolk_PEv2_LayCrossing"] = W(Road, "Construction"),
            ["Rimfolk_PEv2_LayPad"] = W(Road, "Construction"),
            ["Rimfolk_PEv3_WardRound"] = W(Sick, "Medicine"),
            ["Rimfolk_PeoplesG_RaiseTurret"] = W(Build, "Construction"),
            ["Rimfolk_PEv4_Hull"] = W(Build, "Construction"),
            ["Rimfolk_PEv5_Frame"] = W(Build, "Construction"),
            ["Rimfolk_PEv5_Post"] = W(Build, "Construction"),
            ["Rimfolk_PEv5_Stone"] = W(Build, "Construction"),
            ["Rimfolk_PEv3_SetStones"] = W(Build, "Construction"),
            ["Rimfolk_PeoplesE_SetRod"] = W(Build, "Construction"),
            ["Rimfolk_PEv6_Rod"] = W(Build, "Construction"),
            ["Rimfolk_PEv5_Mend"] = W(Mend, "Crafting"),
            ["Rimfolk_PEv9_Mend"] = W(Mend, "Crafting"),
            ["Rimfolk_PEv7_Carve"] = W(Mend, "Crafting"),
            ["Rimfolk_PeoplesE_Plant"] = W(Plants, "Plants"),
            ["Rimfolk_PeoplesE_TendTree"] = W(Plants, "Plants"),
            ["Rimfolk_PEv6_Sapling"] = W(Plants, "Plants")
        };

        /// <summary>The work this job is, or null when it is nothing to watch.</summary>
        public static OnlookWork Of(string jobDef) => jobDef != null && Work.TryGetValue(jobDef, out var w) ? w : null;

        // ================= Who comes, and how often =================

        /// <summary>
        /// Some of the colony's people at leisure come over when one of them starts on a piece of work, at this chance (the
        /// rest of the time they stay at what they were doing).
        /// </summary>
        public const float ComeChance = 0.5f;

        /// <summary>Once a people's work has drawn a crowd, the next piece of theirs on that map is looked at again after this many hours (a road gang's next cell, a second skinner).</summary>
        public const int GapHours = 8;

        /// <summary>At most this many grown-ups come, and one child besides.</summary>
        public const int MaxGrown = 2, MaxChildren = 1;

        /// <summary>Only those within this many cells of the work come over.</summary>
        public const float Range = 45f;

        /// <summary>They stand this close to the work, and no closer than <see cref="StandMin"/>.</summary>
        public const int StandRadius = 4;

        public const float StandMin = 1.9f;

        /// <summary>
        /// How long a grown-up watches: a third of an hour to about two thirds, by the roll; a child half as long again
        /// (<see cref="ChildFactor"/>). They go sooner when the work is done, but not before <see cref="MinTicks"/>.
        /// </summary>
        public static int WatchTicks(bool child, float roll)
        {
            float r = Math.Max(0f, Math.Min(1f, float.IsNaN(roll) ? 0.5f : roll));
            int t = 800 + (int)(r * 900);
            return child ? (int)(t * ChildFactor) : t;
        }

        public const float ChildFactor = 1.6f;

        public const int MinTicks = 400;

        // ================= What they take from it =================

        /// <summary>A watcher who knows the trade a little (this level or a passion for it) learns a little more by watching it done.</summary>
        public const int KnowsLevel = 3;

        /// <summary>
        /// The worker's word comes this long after the watcher got there at the soonest, and after the watcher's own line
        /// has been read when they said one (OutsiderTalkMath.LineGap), never over it.
        /// </summary>
        public const int WordAfterTicks = 120;

        public static bool Learns(bool disabled, int level, bool passion) => !disabled && (level >= KnowsLevel || passion);

        /// <summary>The skill learned a watch: about a twentieth of what the same time at the work itself would give.</summary>
        public const float XpPerTick = 0.05f;

        /// <summary>
        /// The small risk of standing close (the player's answer: "Yes, rarely"): one watch in thirty at a wreck being
        /// stripped (a spark) or a beast being skinned (the carcass rolled onto a foot or a shin), before the harm budget's
        /// pass and setting (HarmKinds.Onlook). None at any other work.
        /// </summary>
        public const float HurtBase = 1f / 30f;

        public static float HurtChance(string hurt) => hurt == "burn" || hurt == "bruise" ? HurtBase : 0f;

        /// <summary>The risk comes, if it comes, once the watcher has stood there this long.</summary>
        public const int HurtAfterTicks = 300;

        /// <summary>A burn or a bruise's size: small, a few points of the game's own wound.</summary>
        public const float HurtLow = 1.5f, HurtHigh = 4f;

        /// <summary>The worker says a word to one of those watching, at this chance once the first of them stands there.</summary>
        public const float WorkerWordChance = 0.7f;

        /// <summary>A talk at the work leaves the two a little warmer (the outsiders' book), as a chat does.</summary>
        public const float TalkWarmth = 0.5f, TalkRegard = 1f;
    }
}
