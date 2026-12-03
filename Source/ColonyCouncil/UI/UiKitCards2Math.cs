using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>The picture before a line of what an event card's answer costs or risks.</summary>
    public enum RowPicture : byte
    {
        /// <summary>No picture of the game's: the line keeps its dot alone.</summary>
        None,
        /// <summary>Silver, by the game's own silver icon.</summary>
        Silver,
        /// <summary>Goods, by the thing's own icon (found by its label).</summary>
        Thing,
        /// <summary>Goodwill with a people, by its icon in its colour (found by its name).</summary>
        People,
        /// <summary>One person the letter is about, by their portrait.</summary>
        Person
    }

    /// <summary>
    /// The pure rules of the cards' looks from their review (3 December 2026, "Looks matter"; UI/UiKitCards2.cs draws them):
    /// which picture an answer's line takes on the event card (silver, a thing, a people or the one person it names), where
    /// the line's words start beside it, which of the game's expansions an Almanac part is, and how long a part of a
    /// portrait's distance is drawn against the largest. Plain .NET, so the tests run them as they are.
    /// </summary>
    public static class UiKitCards2Math
    {
        /// <summary>An answer's line: its dot, the picture after it, and the room between them and before the words.</summary>
        public const float RowDot = 6f, RowPictureSide = 16f, RowGap = 4f;

        /// <summary>A face beside a heading (the colonist an item card speaks for) and on a letter's sheet.</summary>
        public const float HeadingFace = 24f, SheetFace = 20f;

        /// <summary>The correspondent's face at the head of the reading window.</summary>
        public const float LetterHeadFace = 44f;

        /// <summary>
        /// Where an answer's lines start their words: after the dot, and after the picture's room too when any line of the card
        /// has a picture, so the words of every line of a card start at the same place.
        /// </summary>
        public static float RowIndent(bool anyPicture) => anyPicture ? RowDot + RowGap + RowPictureSide + RowGap + 2f : RowDot + RowGap + 2f;

        /// <summary>
        /// The picture a line of what an answer does takes: silver by silver's own icon; goods by the thing's (the line keeps
        /// its label in <paramref name="about"/>); goodwill by the people's (their name); any other line about one person by
        /// their portrait, when its <paramref name="who"/> is the whole name of exactly one of <paramref name="names"/> (the
        /// people the letter is about); else none. <paramref name="person"/> is that person's index, else -1.
        /// </summary>
        public static RowPicture PictureFor(HintTopic topic, string about, string who, IList<string> names, out int person)
        {
            person = -1;
            if (topic == HintTopic.Silver) return RowPicture.Silver;
            if (topic == HintTopic.Goods) return string.IsNullOrWhiteSpace(about) ? RowPicture.None : RowPicture.Thing;
            if (topic == HintTopic.Goodwill) return string.IsNullOrWhiteSpace(about) ? RowPicture.None : RowPicture.People;
            if (string.IsNullOrWhiteSpace(who) || names == null) return RowPicture.None;
            string w = who.Trim();
            for (int i = 0; i < names.Count; i++)
            {
                if (!string.Equals(names[i], w, StringComparison.Ordinal)) continue;
                if (person >= 0)
                {
                    // Two of the same name: neither face, the words say who.
                    person = -1;
                    return RowPicture.None;
                }
                person = i;
            }
            return person >= 0 ? RowPicture.Person : RowPicture.None;
        }

        /// <summary>
        /// The game's expansion an Almanac part is about, by the expansion's own def name ("Royalty"), or null for Rimfolk's
        /// own parts (Basics, Food, Mods...), which keep Rimfolk's glyphs.
        /// </summary>
        public static string ExpansionOf(string category)
        {
            switch (category)
            {
                case "Royalty":
                case "Ideology":
                case "Biotech":
                case "Anomaly":
                case "Odyssey":
                    return category;
                default:
                    return null;
            }
        }

        /// <summary>A part of a portrait's distance as a share of the largest part (0 to 1; nothing for no distance at all).</summary>
        public static float CostShare(float cost, float most) => most <= 0f || cost <= 0f ? 0f : Math.Min(1f, cost / most);
    }
}
