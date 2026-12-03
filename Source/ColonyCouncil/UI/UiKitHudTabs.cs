using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The on-screen panels', the inspect tabs' and the settings' drawing helpers from their review for looks (the player's
    /// rule since 3 December 2026, "Looks matter": the game's own pictures beside what they name; docs/ui-review/hud-tabs.md).
    /// The colonist bar's own marks for idle and a mental break and the game's draft command beside a work row's mark; the
    /// colony's own meal and medicine (what it holds most of, any mod's alike) by their icons on the vitals; a followed person
    /// by their face, a people by its icon in its colour and a place by its world icon on the Following panel; and a picture
    /// beside each settings section's heading, the game's own where the section is about a game thing. Every texture is
    /// loaded once and softly (a version without it falls back to Rimfolk's glyph); what a panel shows is picked when it
    /// gathers, never while drawing. The rules are UiKitHudTabsMath's.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class UiKitHudTabs
    {
        private static Texture2D Tex(string path)
        {
            try
            {
                var t = ContentFinder<Texture2D>.Get(path, false);
                return t == BaseContent.BadTex ? null : t;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ================= A work row's mark =================

        // The colonist bar's own marks (the game draws them under a colonist's portrait) and the game's draft command.
        private static readonly Texture2D IdleTex = Tex("UI/Icons/ColonistBar/Idle");
        private static readonly Texture2D BreakTex = Tex("UI/Icons/ColonistBar/MentalStateNonAggro");
        private static readonly Texture2D BreakAggroTex = Tex("UI/Icons/ColonistBar/MentalStateAggro");
        private static readonly Texture2D MedicalRestTex = Tex("UI/Icons/ColonistBar/MedicalRest");
        private static readonly Texture2D DraftTex = Tex("UI/Commands/Draft");

        /// <summary>The game's picture for a mark (drawn in its own colours), or null where the game has none: the word alone.</summary>
        public static Texture2D Mark(UiKitHudTabsMath.MarkPicture p)
        {
            switch (p)
            {
                case UiKitHudTabsMath.MarkPicture.Idle: return IdleTex;
                case UiKitHudTabsMath.MarkPicture.Break: return BreakTex ?? BreakAggroTex;
                case UiKitHudTabsMath.MarkPicture.BreakAggro: return BreakAggroTex ?? BreakTex;
                case UiKitHudTabsMath.MarkPicture.Drafted: return DraftTex;
                case UiKitHudTabsMath.MarkPicture.MedicalRest: return MedicalRestTex;
                default: return null;
            }
        }

        /// <summary>The colonist bar's mark for a mental break (the one that hurts for a berserk or a tantrum), or null.</summary>
        public static Texture2D BreakMark(bool aggro) => Mark(aggro ? UiKitHudTabsMath.MarkPicture.BreakAggro : UiKitHudTabsMath.MarkPicture.Break);

        /// <summary>The game's own drop of blood (the Health tab's bleeding mark), or null.</summary>
        public static Texture2D Bleeding => HudIcons.Bleeding;

        // ================= A vitals line's stock =================

        private static ThingCategoryDef meals;
        private static bool mealsLooked;

        /// <summary>The game's meals (its resource list's category), or null.</summary>
        public static ThingCategoryDef Meals
        {
            get
            {
                if (!mealsLooked)
                {
                    mealsLooked = true;
                    meals = DefDatabase<ThingCategoryDef>.GetNamedSilentFail("FoodMeals");
                }
                return meals;
            }
        }

        /// <summary>The kinds of a category (meals, medicine), every mod's alike, found once.</summary>
        private static readonly Dictionary<ThingCategoryDef, List<ThingDef>> kinds = new Dictionary<ThingCategoryDef, List<ThingDef>>();

        private static List<ThingDef> KindsOf(ThingCategoryDef cat)
        {
            if (cat == null) return null;
            if (kinds.TryGetValue(cat, out var list)) return list;
            list = new List<ThingDef>();
            try
            {
                foreach (var d in cat.DescendantThingDefs)
                    if (d != null && HiredUi.IconOf(d) != null && !list.Contains(d))
                        list.Add(d);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("on-screen panels: the kinds of " + cat.defName, e);
            }
            kinds[cat] = list;
            return list;
        }

        /// <summary>The stock a line is pictured by: kept <see cref="UiKitHudTabsMath.StockPictureFor"/> seconds, looked for again on another map.</summary>
        public sealed class Stock
        {
            private Map map;
            private float at = -100f;
            private ThingDef def;
            private readonly List<int> counts = new List<int>();

            /// <summary>
            /// What the colony holds most of in <paramref name="cat"/> (its stores, as the game's resource list counts them),
            /// else <paramref name="fallback"/>: the line's picture in its own colours, or none.
            /// </summary>
            public UiKitRegion.Picture Of(Map map, ThingCategoryDef cat, ThingDef fallback)
            {
                float now = Time.realtimeSinceStartup;
                if (map != this.map || now - at >= UiKitHudTabsMath.StockPictureFor || now < at)
                {
                    this.map = map;
                    at = now;
                    def = fallback;
                    var list = KindsOf(cat);
                    var counter = map?.resourceCounter;
                    if (list != null && counter != null)
                        try
                        {
                            counts.Clear();
                            foreach (var d in list) counts.Add(counter.GetCount(d));
                            int i = UiKitHudTabsMath.MostHeld(counts);
                            if (i >= 0) def = list[i];
                        }
                        catch (Exception e)
                        {
                            CouncilLog.ErrorOnce("on-screen panels: the colony's stock of " + cat?.defName, e);
                        }
                }
                return Picture(def);
            }
        }

        /// <summary>A thing's own icon in its own colour, drawn directly (no stuff, no graphic): cheap enough for a panel on screen all the time.</summary>
        public static UiKitRegion.Picture Picture(ThingDef def)
        {
            var tex = HiredUi.IconOf(def);
            return tex == null ? UiKitRegion.None : new UiKitRegion.Picture(tex, def.uiIconColor);
        }

        // ================= A line's lead on the panels =================

        /// <summary>
        /// A panel line's lead in its icon's square: a person's face (a little larger than the icon, as large as the row allows),
        /// else the game's picture in its own colours. False when the line has neither, so its glyph is drawn as before.
        /// </summary>
        public static bool Lead(Rect icon, float rowH, Pawn face, UiKitRegion.Picture picture, Color ring)
        {
            if (face != null)
            {
                float side = Mathf.Round(Mathf.Min(rowH - 2f, icon.width * UiKitHudTabsMath.FaceScale));
                var c = icon.center;
                UiKit.Portrait(new Rect(Mathf.Round(c.x - side / 2f), Mathf.Round(c.y - side / 2f), side, side), face, ring);
                return true;
            }
            if (!picture.Has) return false;
            UiKitRegion.Draw(HudLook.Snap(icon), picture);
            return true;
        }

        // ================= The settings' sections =================

        private static readonly Texture2D HaulTex = Tex("UI/Designators/Haul");
        private static readonly Texture2D CaravanTex = Tex("UI/Commands/FormCaravan");
        private static readonly Texture2D HuntTex = Tex("UI/Designators/Hunt");

        private static readonly Dictionary<string, (Texture2D tex, Color tint, bool game)> sections = new Dictionary<string, (Texture2D, Color, bool)>();

        /// <summary>
        /// A settings section's heading with its picture (UiKit.SectionTitle's line and words): the game's own picture at a
        /// row's icon size so it can be read, Rimfolk's glyph at the headings' size centred in the same room, so every
        /// heading's words start in one place. Returns the heading's height.
        /// </summary>
        public static float SectionTitle(float x, float y, float width, string text, string key, string right = null)
        {
            var icon = SectionIcon(key, out var tint, out bool game);
            if (icon == null) return UiKit.SectionTitle(x, y, width, text, null, null, right);
            float box = UiKitHudTabsMath.SectionPictureBox, side = game ? box : UiKit.IconDense, o = (box - side) / 2f;
            UiKit.Icon(new Rect(x + o, y + 2f + o, side, side), icon, tint);
            float lead = box + 6f;
            // The heading's line runs under the picture too, as it does under a glyph in UiKit.SectionTitle.
            UiKit.Divider(x, y + 22f, lead);
            return UiKit.SectionTitle(x + lead, y, Mathf.Max(0f, width - lead), text, null, null, right);
        }

        /// <summary>
        /// The picture beside a settings section's heading, its tint and whether it is one of the game's own: the game's own in
        /// its own colours where the section is about a game thing (UiKitHudTabsMath.SectionOf), else Rimfolk's glyph in the
        /// heading's ink; null for none. Found once for each section.
        /// </summary>
        public static Texture2D SectionIcon(string key, out Color tint, out bool game)
        {
            tint = UiKit.Heading;
            game = false;
            if (key == null) return null;
            if (sections.TryGetValue(key, out var kept))
            {
                tint = kept.tint;
                game = kept.game;
                return kept.tex;
            }
            var pic = UiKitHudTabsMath.SectionOf(key);
            Texture2D tex = null;
            Color c = UiKit.Heading;
            bool isGame = false;
            try
            {
                tex = GameSection(pic, ref c);
                isGame = tex != null;
                if (tex == null) tex = OwnSection(pic);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("settings: a section's picture", e);
                tex = null;
                isGame = false;
            }
            // A game picture the game lacks falls back to Rimfolk's glyph for the same.
            if (tex == null && UiKitHudTabsMath.GamePicture(pic))
                tex = Fallback(pic);
            if (!isGame) c = UiKit.Heading;
            sections[key] = (tex, c, isGame);
            tint = c;
            game = isGame;
            return tex;
        }

        /// <summary>The game's own picture for a section about a game thing (its colour in <paramref name="tint"/>), or null.</summary>
        private static Texture2D GameSection(UiKitHudTabsMath.SectionPicture p, ref Color tint)
        {
            ThingDef def = null;
            Texture2D tex = null;
            switch (p)
            {
                case UiKitHudTabsMath.SectionPicture.Weapon:
                    // The game's crossed swords (its draft command): a weapon's own icon is long and thin, a line at a heading's size.
                    tex = DraftTex;
                    if (tex == null) def = PlanningUi.FirstNamed("MeleeWeapon_LongSword", "MeleeWeapon_Knife", "Gun_Revolver");
                    break;
                case UiKitHudTabsMath.SectionPicture.Apparel:
                    def = PlanningUi.FirstNamed("Apparel_Duster", "Apparel_BasicShirt", "Apparel_TribalA");
                    break;
                case UiKitHudTabsMath.SectionPicture.Item:
                    def = ThingDefOf.ComponentIndustrial;
                    break;
                case UiKitHudTabsMath.SectionPicture.Silver:
                    def = ThingDefOf.Silver;
                    break;
                case UiKitHudTabsMath.SectionPicture.Wall:
                    def = ThingDefOf.Wall;
                    break;
                case UiKitHudTabsMath.SectionPicture.Shelf:
                    def = ThingDefOf.Shelf;
                    break;
                case UiKitHudTabsMath.SectionPicture.Animal:
                    def = ThingDefOf.Muffalo;
                    tex = def == null ? HuntTex : null;
                    break;
                case UiKitHudTabsMath.SectionPicture.Medicine:
                    def = ThingDefOf.MedicineHerbal;
                    break;
                case UiKitHudTabsMath.SectionPicture.Haul:
                    tex = HaulTex;
                    break;
                case UiKitHudTabsMath.SectionPicture.Caravan:
                    tex = CaravanTex;
                    break;
                case UiKitHudTabsMath.SectionPicture.Bleeding:
                    tex = HudIcons.Bleeding;
                    break;
                case UiKitHudTabsMath.SectionPicture.ColonistBar:
                    tex = TexButton.ShowColonistBar;
                    break;
                case UiKitHudTabsMath.SectionPicture.Factions:
                    tex = MainButtonDefOf.Factions?.Icon;
                    break;
                case UiKitHudTabsMath.SectionPicture.Letter:
                    tex = LetterDefOf.NeutralEvent?.Icon;
                    tint = UiKit.Ink;
                    return tex == BaseContent.BadTex ? null : tex;
                default:
                    return null;
            }
            if (def != null)
            {
                tex = HiredUi.IconOf(def);
                if (tex != null) tint = def.uiIconColor;
                return tex;
            }
            tint = Color.white;
            return tex == BaseContent.BadTex ? null : tex;
        }

        /// <summary>Rimfolk's glyph where a game picture is missing in this version.</summary>
        private static Texture2D Fallback(UiKitHudTabsMath.SectionPicture p)
        {
            switch (p)
            {
                case UiKitHudTabsMath.SectionPicture.Weapon: return Icons.Defenses;
                case UiKitHudTabsMath.SectionPicture.Silver: return Icons.Trader;
                case UiKitHudTabsMath.SectionPicture.Wall: return Icons.Making;
                case UiKitHudTabsMath.SectionPicture.Shelf:
                case UiKitHudTabsMath.SectionPicture.Item:
                case UiKitHudTabsMath.SectionPicture.Apparel:
                    return Icons.Base;
                case UiKitHudTabsMath.SectionPicture.Haul:
                case UiKitHudTabsMath.SectionPicture.Caravan:
                    return Icons.Away;
                case UiKitHudTabsMath.SectionPicture.Animal: return Icons.LensLand;
                case UiKitHudTabsMath.SectionPicture.Medicine:
                case UiKitHudTabsMath.SectionPicture.Bleeding:
                    return Icons.CatHealth;
                case UiKitHudTabsMath.SectionPicture.ColonistBar: return Icons.Roster;
                case UiKitHudTabsMath.SectionPicture.Factions: return Icons.People;
                case UiKitHudTabsMath.SectionPicture.Letter: return Icons.Journal;
                default: return null;
            }
        }

        /// <summary>Rimfolk's glyph for a section of its own ideas, the one its pages use for the same.</summary>
        private static Texture2D OwnSection(UiKitHudTabsMath.SectionPicture p)
        {
            switch (p)
            {
                case UiKitHudTabsMath.SectionPicture.Pace: return Icons.Week;
                case UiKitHudTabsMath.SectionPicture.Council: return Icons.Council;
                case UiKitHudTabsMath.SectionPicture.Lives: return Icons.LifeGoal;
                case UiKitHudTabsMath.SectionPicture.Visitors: return Icons.Visitor;
                case UiKitHudTabsMath.SectionPicture.Stakes: return Icons.Promise;
                case UiKitHudTabsMath.SectionPicture.Moods: return Icons.Moods;
                case UiKitHudTabsMath.SectionPicture.Heart: return Icons.Heart;
                case UiKitHudTabsMath.SectionPicture.Death: return Icons.Death;
                case UiKitHudTabsMath.SectionPicture.Presets: return Icons.CatBasics;
                case UiKitHudTabsMath.SectionPicture.Story: return Icons.Chronicle;
                case UiKitHudTabsMath.SectionPicture.Bonds: return Icons.Bonds;
                case UiKitHudTabsMath.SectionPicture.Strangers: return Icons.Visitor;
                case UiKitHudTabsMath.SectionPicture.WorldEvents: return Icons.WorldEvent;
                case UiKitHudTabsMath.SectionPicture.World: return Icons.World;
                case UiKitHudTabsMath.SectionPicture.Region: return Icons.LensStance;
                // The mark of the colony's own book of the gods (its page's heading): the colony's book, nothing of the gods themselves.
                case UiKitHudTabsMath.SectionPicture.Gods: return Icons.Journal ?? Icons.Chronicle;
                case UiKitHudTabsMath.SectionPicture.Colonies: return Icons.Colony;
                case UiKitHudTabsMath.SectionPicture.Land: return Icons.LensLand;
                case UiKitHudTabsMath.SectionPicture.Weather: return WeatherPage.Icon ?? Icons.World;
                case UiKitHudTabsMath.SectionPicture.Touches: return Icons.Wishes;
                case UiKitHudTabsMath.SectionPicture.Defense: return Icons.Defenses;
                case UiKitHudTabsMath.SectionPicture.Rooms: return Icons.Rooms;
                case UiKitHudTabsMath.SectionPicture.Making: return Icons.Making;
                case UiKitHudTabsMath.SectionPicture.Plan: return Icons.Plan;
                case UiKitHudTabsMath.SectionPicture.Hooks: return Icons.CatManagement;
                case UiKitHudTabsMath.SectionPicture.Era: return Icons.CatLowTech;
                case UiKitHudTabsMath.SectionPicture.Checks: return Icons.CatNumbers;
                case UiKitHudTabsMath.SectionPicture.Messages: return Icons.Inbox;
                case UiKitHudTabsMath.SectionPicture.Map: return Icons.ModeMap;
                case UiKitHudTabsMath.SectionPicture.Alerts: return Icons.Warning;
                case UiKitHudTabsMath.SectionPicture.Buttons: return Icons.More;
                case UiKitHudTabsMath.SectionPicture.Cards: return Icons.ColonistCard;
                case UiKitHudTabsMath.SectionPicture.Portraits: return Icons.People;
                case UiKitHudTabsMath.SectionPicture.Panels: return HudIcons.Panels ?? Icons.Overview;
                case UiKitHudTabsMath.SectionPicture.Mods: return Icons.CatMods;
                default: return null;
            }
        }
    }
}
