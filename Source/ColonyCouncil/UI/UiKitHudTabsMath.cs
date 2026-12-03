using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of the on-screen panels', the inspect tabs' and the settings' looks from their review (3 December 2026,
    /// docs/ui-review/hud-tabs.md; UI/UiKitHudTabs.cs draws them): which of the game's pictures a work row's mark takes (the
    /// colonist bar's own idle and mental break icons, the game's draft command), what a followed thing is shown by (a face,
    /// a people's icon in its colour, a place's world icon), which stock a vitals line is pictured by (what the colony holds
    /// most of), and which picture each of the settings' sections has (the game's own where the section is about a game thing:
    /// weapons, apparel, the stores, hauling, the trade screen, journeys, the wild, illness and hurts, the colonist bar; else
    /// Rimfolk's glyph for its own idea). Plain .NET, so the tests run them as they are.
    /// </summary>
    public static class UiKitHudTabsMath
    {
        // ================= A work row's mark =================

        /// <summary>The game's picture beside a work row's mark, as the colonist bar and the game's own buttons show it.</summary>
        public enum MarkPicture : byte
        {
            /// <summary>No picture: the word alone (down outside a medical bed, a day off, a bad afternoon).</summary>
            None,
            /// <summary>The colonist bar's idle mark.</summary>
            Idle,
            /// <summary>The colonist bar's mark for a break that hurts nobody (sad wandering, hiding in the room).</summary>
            Break,
            /// <summary>The colonist bar's mark for a break that hurts (a berserk, a tantrum).</summary>
            BreakAggro,
            /// <summary>The game's draft command.</summary>
            Drafted,
            /// <summary>The colonist bar's mark for one in a medical bed.</summary>
            MedicalRest
        }

        /// <summary>
        /// The picture for a work row's mark, in the order the mark itself is chosen (a break, down, drafted, idle). Time off
        /// under way (a day off, a bad afternoon) takes the mark's place in Rimfolk's look and keeps its word alone: it is
        /// Rimfolk's own, and the game has no picture for it.
        /// </summary>
        public static MarkPicture MarkOf(bool inBreak, bool aggro, bool downed, bool medicalBed, bool drafted, bool idle, bool timeOff)
        {
            if (timeOff) return MarkPicture.None;
            if (inBreak) return aggro ? MarkPicture.BreakAggro : MarkPicture.Break;
            if (downed) return medicalBed ? MarkPicture.MedicalRest : MarkPicture.None;
            if (drafted) return MarkPicture.Drafted;
            return idle ? MarkPicture.Idle : MarkPicture.None;
        }

        // ================= A followed thing =================

        /// <summary>What a followed thing is shown by on the Following panel.</summary>
        public enum FollowPicture : byte
        {
            /// <summary>Rimfolk's glyph for its kind (a tie, a letter, a world event, a thing gone).</summary>
            Glyph,
            /// <summary>The person by their face.</summary>
            Face,
            /// <summary>Their people by its icon in its colour.</summary>
            People,
            /// <summary>The place by its world icon in its colour on the world map.</summary>
            Place
        }

        /// <summary>
        /// A followed thing's picture: a colonist or a person the game still has by their face, else the person's people by
        /// its icon; a people or a house by the people's icon; a place by its world icon; the rest (and anything gone) by
        /// Rimfolk's glyph as before.
        /// </summary>
        public static FollowPicture FollowOf(CardKind kind, bool gone, bool hasPawn, bool hasPeople, bool hasPlace)
        {
            if (gone) return FollowPicture.Glyph;
            switch (kind)
            {
                case CardKind.Colonist:
                case CardKind.Person:
                    return hasPawn ? FollowPicture.Face : hasPeople ? FollowPicture.People : FollowPicture.Glyph;
                case CardKind.People:
                case CardKind.House:
                    return hasPeople ? FollowPicture.People : FollowPicture.Glyph;
                case CardKind.Place:
                    return hasPlace ? FollowPicture.Place : FollowPicture.Glyph;
                default:
                    return FollowPicture.Glyph;
            }
        }

        // ================= A vitals line's stock =================

        /// <summary>How long the vitals keep the stock they picture a line by before looking again, in seconds.</summary>
        public const float StockPictureFor = 10f;

        /// <summary>The kind held most of (the first on a tie, so the picture doesn't flicker between equals), or -1 when none is held.</summary>
        public static int MostHeld(IList<int> counts)
        {
            if (counts == null) return -1;
            int best = -1, most = 0;
            for (int i = 0; i < counts.Count; i++)
                if (counts[i] > most)
                {
                    most = counts[i];
                    best = i;
                }
            return best;
        }

        // ================= The settings' sections =================

        /// <summary>The picture beside a settings section's heading.</summary>
        public enum SectionPicture : byte
        {
            /// <summary>No section, or one this list doesn't know yet: the heading without a picture, as before.</summary>
            None,
            // The game's own pictures, for sections about a game thing.
            Weapon,
            Apparel,
            Item,
            Silver,
            Wall,
            Shelf,
            Haul,
            Caravan,
            Animal,
            Medicine,
            Bleeding,
            ColonistBar,
            Factions,
            Letter,
            // Rimfolk's glyphs, for its own ideas.
            Pace,
            Council,
            Lives,
            Visitors,
            Stakes,
            Moods,
            Heart,
            Death,
            Presets,
            Story,
            Bonds,
            Strangers,
            WorldEvents,
            World,
            Region,
            Gods,
            Colonies,
            Land,
            Weather,
            Touches,
            Defense,
            Rooms,
            Making,
            Plan,
            Hooks,
            Era,
            Checks,
            Messages,
            Map,
            Alerts,
            Buttons,
            Cards,
            Portraits,
            Panels,
            Mods
        }

        /// <summary>Whether the picture is one of the game's own (drawn in its own colours), not one of Rimfolk's glyphs (tinted).</summary>
        public static bool GamePicture(SectionPicture p) => p >= SectionPicture.Weapon && p <= SectionPicture.Letter;

        /// <summary>
        /// Each settings section's picture, by its heading's key: the game's own picture where the section is about a game
        /// thing, Rimfolk's glyph (the one its pages use) for its own ideas, every other mod's section the mods' glyph.
        /// </summary>
        public static SectionPicture SectionOf(string key)
        {
            if (key == null) return SectionPicture.None;
            if (key.StartsWith("CC_SetSec_Mod_")) return SectionPicture.Mods;
            switch (key)
            {
                // About the game's own things.
                case "CC_SetSec_Weapons": return SectionPicture.Weapon;
                case "CC_SetSec_Apparel": return SectionPicture.Apparel;
                case "CC_SetSec_Items": return SectionPicture.Item;
                case "CC_SetSec_TradeScreen": return SectionPicture.Silver;
                case "CC_SetSec_BuildMenu": return SectionPicture.Wall;
                case "CC_SetSec_Stores": return SectionPicture.Shelf;
                case "CC_SetSec_Hauling": return SectionPicture.Haul;
                case "CC_SetSec_Journeys": return SectionPicture.Caravan;
                case "CC_SetSec_Wild": return SectionPicture.Animal;
                case "CC_Settings_AilmentsHeader": return SectionPicture.Medicine;
                case "CC_SetSec_Hurts": return SectionPicture.Bleeding;
                case "CC_SetSec_ColonistBar": return SectionPicture.ColonistBar;
                case "CC_SetSec_Peoples": return SectionPicture.Factions;
                case "CC_SetSec_Neighbours": return SectionPicture.Letter;
                // Rimfolk's own.
                case "CC_SetSec_Pace": return SectionPicture.Pace;
                case "CC_SetSec_CouncilAsks":
                case "CC_Settings_Layers":
                    return SectionPicture.Council;
                case "CC_SetSec_Lives": return SectionPicture.Lives;
                case "CC_SetSec_WorldPace": return SectionPicture.Visitors;
                case "CC_Settings_Stakes": return SectionPicture.Stakes;
                case "CC_SetSec_Moods": return SectionPicture.Moods;
                case "CC_Settings_HeartHeader": return SectionPicture.Heart;
                case "CC_SetSec_LifeRisks": return SectionPicture.Death;
                case "CC_Settings_Presets": return SectionPicture.Presets;
                case "CC_SetSec_Direction":
                case "CC_SetSec_Story":
                    return SectionPicture.Story;
                case "CC_Settings_Bonds": return SectionPicture.Bonds;
                case "CC_Settings_Strangers": return SectionPicture.Strangers;
                case "CC_Settings_WorldEventsHeader": return SectionPicture.WorldEvents;
                case "CC_Settings_WorldSituationsHeader": return SectionPicture.World;
                case "CC_SetSec_Region": return SectionPicture.Region;
                case "CC_SetSec_Gods": return SectionPicture.Gods;
                case "CC_SetSec_Colonies": return SectionPicture.Colonies;
                case "CC_SetSec_Land": return SectionPicture.Land;
                case "CC_SetSec_Weather": return SectionPicture.Weather;
                case "CC_Settings_Touches": return SectionPicture.Touches;
                case "CC_SetSec_Defense": return SectionPicture.Defense;
                case "CC_SetSec_Planner": return SectionPicture.Rooms;
                case "CC_SetSec_Automations": return SectionPicture.Making;
                case "CC_SetSec_Ahead": return SectionPicture.Plan;
                case "CC_SetSec_Hooks": return SectionPicture.Hooks;
                case "CC_Settings_Era": return SectionPicture.Era;
                case "CC_SetSec_Checks": return SectionPicture.Checks;
                case "CC_Settings_Messages": return SectionPicture.Messages;
                case "CC_SetSec_OnTheMap": return SectionPicture.Map;
                case "CC_Settings_Alerts": return SectionPicture.Alerts;
                case "CC_SetSec_Buttons": return SectionPicture.Buttons;
                case "CC_SetSec_Links": return SectionPicture.Cards;
                case "CC_SetSec_Portraits": return SectionPicture.Portraits;
                case "CC_SetSec_Panels":
                case "CC_SetSec_HoverCard":
                    return SectionPicture.Panels;
                default: return SectionPicture.None;
            }
        }

        // ================= Sizes =================

        /// <summary>A followed thing's face on the Following panel, as a share of the line's icon (a face reads smaller than a glyph).</summary>
        public const float FaceScale = 1.25f;

        /// <summary>A work row's mark picture: its side as a share of the chip's height, and the room after it.</summary>
        public const float MarkIconShare = 0.8f, MarkIconGap = 3f;

        /// <summary>
        /// The room a settings section's picture has before its heading's words: a row icon's size (UiKit.IconRow), the game's
        /// own picture filling it so it can be read, Rimfolk's glyph at the headings' size (UiKit.IconDense) in its middle.
        /// </summary>
        public const float SectionPictureBox = 18f;
    }
}
