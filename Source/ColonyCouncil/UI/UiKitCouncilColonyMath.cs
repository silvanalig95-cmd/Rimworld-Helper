using System;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of the council window's Council and Colony views from their review for looks (3 December 2026,
    /// docs/ui-review/council-colony.md; UI/UiKitCouncilColony.cs draws them): which of the game's pictures a day on the
    /// calendar takes from what it is about (the person by their face, a couple by both, a battle by the enemy people's icon,
    /// a new crop by the crop, a foal by its kind, the first trade by the silver...), which picture says how a day is kept (a
    /// feast by a fine meal, a bonfire by the campfire, a hunt by the game's hunt mark...), how much room a line's face takes,
    /// an office holder's competence as a share of a bar, and who of a meeting's invited show in its row of faces. Kinds and
    /// ways come by their names, so the rules stay plain .NET and the tests run them as they are.
    /// </summary>
    public static class UiKitCouncilColonyMath
    {
        /// <summary>Where a day's picture comes from.</summary>
        public enum DaySource
        {
            /// <summary>Rimfolk's own glyph for the kind (the founding, the first snow, a custom, a god's festival...).</summary>
            Own,
            /// <summary>The person (or the companion animal) the day is about, by their face (grey for the dead).</summary>
            Person,
            /// <summary>A couple, by both faces.</summary>
            Couple,
            /// <summary>The people fought, by their icon in their colour.</summary>
            People,
            /// <summary>The thing the day names (a new crop, a camp's gift), by its own icon.</summary>
            Thing,
            /// <summary>The kind of animal the day names (a foal, a great hunt's game), by its own icon.</summary>
            Race,
            /// <summary>The faith the day keeps, by its icon in its colour.</summary>
            Faith,
            /// <summary>The game's harvest mark.</summary>
            Harvest,
            /// <summary>The game's hunt mark.</summary>
            Hunt,
            /// <summary>The game's caravan command.</summary>
            Caravan,
            /// <summary>The silver.</summary>
            Silver,
            /// <summary>A wall.</summary>
            Wall
        }

        /// <summary>Which picture says how a day is kept.</summary>
        public enum WaySource
        {
            /// <summary>No picture: the pill keeps its dot (a rest day, gifts, a walk, a person's own day, a custom).</summary>
            None,
            /// <summary>A fine meal.</summary>
            Meal,
            /// <summary>A grave.</summary>
            Grave,
            /// <summary>Horseshoes, the game's own game for a gathering.</summary>
            Games,
            /// <summary>The campfire.</summary>
            Fire,
            /// <summary>The game's hunt mark.</summary>
            Hunt,
            /// <summary>The game's growing zone mark.</summary>
            Sow,
            /// <summary>The faith the day keeps.</summary>
            Faith
        }

        /// <summary>
        /// A day's picture by its kind's name (CalendarKind), how it is kept (DayWay) and its id: a nemesis brought down or
        /// come back keeps Rimfolk's own mark, any other battle takes the enemy's; a day the player named is the faith's when
        /// it is kept as an evening of faith.
        /// </summary>
        public static DaySource DayPicture(string kind, string way, string id)
        {
            switch (kind)
            {
                case "Birthday":
                case "Arrival":
                case "FirstChild":
                case "Rescue":
                case "Death":
                case "Companion":
                    return DaySource.Person;
                case "Wedding":
                    return DaySource.Couple;
                case "Battle":
                    return IsNemesis(id) ? DaySource.Own : DaySource.People;
                case "NewCrop":
                case "CampGift":
                    return DaySource.Thing;
                case "Foal":
                case "GreatHunt":
                    return DaySource.Race;
                case "FaithDay":
                    return DaySource.Faith;
                case "Holiday":
                    return way == "Faith" ? DaySource.Faith : DaySource.Own;
                case "Harvest":
                    return DaySource.Harvest;
                case "Homecoming":
                    return DaySource.Caravan;
                case "FirstTrade":
                    return DaySource.Silver;
                case "Walls":
                    return DaySource.Wall;
                default:
                    return DaySource.Own;
            }
        }

        /// <summary>
        /// A day's second choice when its first finds nothing: a companion gone from the world by its kind of animal, a great
        /// hunt by the game's hunt mark when its game is no kind the game knows; Rimfolk's own glyph for the rest.
        /// </summary>
        public static DaySource DayFallback(string kind)
        {
            switch (kind)
            {
                case "Companion": return DaySource.Race;
                case "GreatHunt": return DaySource.Hunt;
                default: return DaySource.Own;
            }
        }

        /// <summary>A battle day that is a nemesis's (brought down, or come back): Rimfolk's own mark, not a people's.</summary>
        public static bool IsNemesis(string id) =>
            id != null && (id.StartsWith("nemesis|", StringComparison.Ordinal) || id.StartsWith("return|", StringComparison.Ordinal));

        /// <summary>How a day is kept, as a picture, by the way's name (DayWay).</summary>
        public static WaySource WayPicture(string way)
        {
            switch (way)
            {
                case "Feast": return WaySource.Meal;
                case "Remembrance": return WaySource.Grave;
                case "Games": return WaySource.Games;
                case "Bonfire": return WaySource.Fire;
                case "Hunt": return WaySource.Hunt;
                case "Planting": return WaySource.Sow;
                case "Faith": return WaySource.Faith;
                default: return WaySource.None;
            }
        }

        /// <summary>A day's picture on the calendar, and a face before a line of the chronicle, the overview or a table.</summary>
        public const float DayMark = 22f, LineMark = 18f, LineMarkGap = 5f, ColumnMark = 14f;

        /// <summary>How far a line's words move for its face (none without one).</summary>
        public static float LineShift(bool mark) => mark ? LineMark + LineMarkGap : 0f;

        /// <summary>The faces of a meeting's row, and the room between two.</summary>
        public const float MeetingFace = 24f, MeetingGap = 4f;

        /// <summary>
        /// A meeting's row of faces, in order: those who came (0), then those still coming (1); anyone else (not coming, sent
        /// away) is not in the row (-1), the meeting's words tell why.
        /// </summary>
        public static int MeetingRank(bool arrived, bool expected) => arrived ? 0 : expected ? 1 : -1;

        /// <summary>An office holder's competence on its bar: the skills' scale (20 is a master's), full from there on.</summary>
        public const float CompetenceTop = 20f;

        public static float CompetenceFill(float competence) =>
            float.IsNaN(competence) ? 0f : Math.Max(0f, Math.Min(1f, competence / CompetenceTop));
    }
}
