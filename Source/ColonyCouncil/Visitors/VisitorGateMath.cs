using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// While they wait at the gate (content round B1, proposal 3): the rules behind the colony's people coming over to a
    /// visitor held only by the colony's open letter about them, with no game types so the tests can run them.
    /// </summary>
    public static class VisitorGateMath
    {
        /// <summary>The chance in an hour that someone of the colony comes over to a visitor waiting for its answer.</summary>
        public const float ComeChance = 0.3f;

        /// <summary>At most one of the colony's people comes over to the same waiting visitor in this many hours.</summary>
        public const int GapHours = 4;

        /// <summary>How far off one of the colony's people may be and still come over (cells).</summary>
        public const float ComeRange = 35f;

        /// <summary>When a child of the colony is free, the share of the visits that are a child come to watch.</summary>
        public const float ChildShare = 0.35f;

        /// <summary>How long a child stands and watches (ticks): about a third of an hour.</summary>
        public const int ChildWatchTicks = 900;

        /// <summary>A colonist who keeps away from strangers, idle this close to a waiting visitor, walks off (cells).</summary>
        public const float AwayRange = 6f;

        /// <summary>The time since the last one came over is long enough (a reload that turned time back counts as long enough).</summary>
        public static bool Waited(int last, int now, int ticksPerHour) => last < 0 || now < last || now - last >= GapHours * ticksPerHour;

        /// <summary>
        /// Keeps away from strangers rather than going over: shy (a shy, reclusive or loner nature), or someone who already
        /// dislikes this visitor.
        /// </summary>
        public static bool KeepsAway(bool shy, int opinionOfThem) => shy || opinionOfThem < 0;

        /// <summary>
        /// What the colonist who comes over asks about: the waiting visitor's event, by its subjects in order (the outsiders'
        /// talk topics: faith, war, trade, weather, food, hardship, land, people, ruin, lately); "lately" for anything else.
        /// </summary>
        public static string TopicOf(IEnumerable<string> subjects)
        {
            if (subjects != null)
                foreach (var s in subjects)
                    switch (s)
                    {
                        case "gods":
                        case "faith": return "faith";
                        case "war": return "war";
                        case "trade": return "trade";
                        case "sky":
                        case "weather": return "weather";
                        case "hunger": return "food";
                        case "sickness":
                        case "beasts": return "hardship";
                        case "land": return "land";
                        case "peoples": return "people";
                        case "past": return "ruin";
                    }
            return "lately";
        }

        /// <summary>Every topic <see cref="TopicOf"/> can give, for the tests (each must have pieces of the outsiders' talk).</summary>
        public static readonly string[] Topics = { "faith", "war", "trade", "weather", "food", "hardship", "land", "people", "ruin", "lately" };
    }
}
