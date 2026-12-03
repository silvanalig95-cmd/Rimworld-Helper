using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// Rimfolk's interface icons: white glyphs in Textures/ColonyCouncil/Icons (drawn by Tools/make_icons.py), tinted
    /// when drawn like vanilla's. A missing file loads as null and is simply not drawn.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class Icons
    {
        // Sections
        public static readonly Texture2D Colony = Load("Colony");
        public static readonly Texture2D People = Load("People");
        public static readonly Texture2D Council = Load("Council");
        public static readonly Texture2D History = Load("History");
        public static readonly Texture2D Almanac = Load("Almanac");

        // Pages
        public static readonly Texture2D Overview = Load("Overview");
        public static readonly Texture2D Priorities = Load("Priorities");
        public static readonly Texture2D Moods = Load("Moods");
        public static readonly Texture2D World = Load("World");
        public static readonly Texture2D Rooms = Load("Rooms");
        public static readonly Texture2D Roster = Load("Roster");
        public static readonly Texture2D Bonds = Load("Bonds");
        public static readonly Texture2D Wishes = Load("Wishes");
        public static readonly Texture2D Decrees = Load("Decrees");
        public static readonly Texture2D Ambition = Load("Ambition");
        public static readonly Texture2D Ways = Load("Ways");
        public static readonly Texture2D Chronicle = Load("Chronicle");
        public static readonly Texture2D Dreams = Load("Dreams");
        public static readonly Texture2D Journals = Load("Journals");
        public static readonly Texture2D Week = Load("Week");
        public static readonly Texture2D Table = Load("Table");
        public static readonly Texture2D Dilemmas = Load("Dilemmas");
        public static readonly Texture2D Defenses = Load("Defenses");

        // The corner's way back and forward (UI/Cards/Nav.cs)
        public static readonly Texture2D Back = Load("Back");
        public static readonly Texture2D Forward = Load("Forward");
        // The corner's inbox (This week, with its count) and search (UI/WindowTabs.cs, UI/Search.cs)
        public static readonly Texture2D Inbox = Load("Inbox");
        public static readonly Texture2D Search = Load("Search");

        /// <summary>The game's own gear (its inspect pane's settings button, and Rimfolk's panels' options), loaded softly.</summary>
        public static readonly Texture2D GameGear = ContentFinder<Texture2D>.Get("UI/Buttons/OpenInspectSettings", false);
        /// <summary>Rimfolk's own gear, where the game has none.</summary>
        public static readonly Texture2D OwnGear = Load("Settings");
        /// <summary>The gear beside each view's "?" that opens Rimfolk's settings (UiKit.SettingsButton): the game's, else Rimfolk's.</summary>
        public static Texture2D Gear => GameGear ?? OwnGear;

        // The region window's views, its map's lenses and modes (UI/Region/)
        public static readonly Texture2D Away = Load("Away");
        public static readonly Texture2D LensLand = Load("LensLand");
        public static readonly Texture2D LensStance = Load("LensStance");
        public static readonly Texture2D LensFortunes = Load("LensFortunes");
        public static readonly Texture2D LensThreats = Load("LensThreats");
        public static readonly Texture2D LensTrade = Load("LensTrade");
        public static readonly Texture2D LensOurs = Load("LensOurs");
        public static readonly Texture2D ModeMap = Load("ModeMap");
        public static readonly Texture2D ModeList = Load("ModeList");

        // Markers
        public static readonly Texture2D Pin = Load("Pin");
        public static readonly Texture2D More = Load("More");
        public static readonly Texture2D Plan = Load("Plan");
        public static readonly Texture2D Base = Load("Base");
        public static readonly Texture2D Making = Load("Making");
        public static readonly Texture2D Rearrange = Load("Rearrange");
        public static readonly Texture2D Trust = Load("Trust");
        public static readonly Texture2D Office = Load("Office");
        public static readonly Texture2D LifeGoal = Load("LifeGoal");
        public static readonly Texture2D Secret = Load("Secret");
        public static readonly Texture2D Vendetta = Load("Vendetta");
        public static readonly Texture2D Nemesis = Load("Nemesis");
        public static readonly Texture2D Dream = Load("Dream");
        public static readonly Texture2D Journal = Load("Journal");
        public static readonly Texture2D WorldEvent = Load("WorldEvent");
        public static readonly Texture2D Raid = Load("Raid");
        public static readonly Texture2D Trader = Load("Trader");
        public static readonly Texture2D Visitor = Load("Visitor");
        public static readonly Texture2D Death = Load("Death");
        public static readonly Texture2D Birth = Load("Birth");
        public static readonly Texture2D Wedding = Load("Wedding");
        public static readonly Texture2D Decree = Load("Decree");
        public static readonly Texture2D Promise = Load("Promise");
        public static readonly Texture2D Warning = Load("Warning");
        public static readonly Texture2D Heart = Load("Heart");
        public static readonly Texture2D TrendUp = Load("TrendUp");
        public static readonly Texture2D TrendDown = Load("TrendDown");
        /// <summary>A colonist's card (UI/ColonistCard/): a card with someone's head and shoulders and three lines.</summary>
        public static readonly Texture2D ColonistCard = Load("ColonistCard");

        // Almanac categories
        public static readonly Texture2D CatBasics = Load("CatBasics");
        public static readonly Texture2D CatFood = Load("CatFood");
        public static readonly Texture2D CatDefense = Load("CatDefense");
        public static readonly Texture2D CatHealth = Load("CatHealth");
        public static readonly Texture2D CatManagement = Load("CatManagement");
        public static readonly Texture2D CatLowTech = Load("CatLowTech");
        public static readonly Texture2D CatRoomDesign = Load("CatRoomDesign");
        public static readonly Texture2D CatRoyalty = Load("CatRoyalty");
        public static readonly Texture2D CatIdeology = Load("CatIdeology");
        public static readonly Texture2D CatBiotech = Load("CatBiotech");
        public static readonly Texture2D CatAnomaly = Load("CatAnomaly");
        public static readonly Texture2D CatOdyssey = Load("CatOdyssey");
        public static readonly Texture2D CatNumbers = Load("CatNumbers");
        public static readonly Texture2D CatMods = Load("CatMods");

        private static Texture2D Load(string name) => ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/" + name, false);

        /// <summary>The icon for a kind of chronicle entry.</summary>
        public static Texture2D For(ChronicleKind k)
        {
            switch (k)
            {
                case ChronicleKind.WishMade:
                case ChronicleKind.WishGranted:
                case ChronicleKind.WishExpired:
                case ChronicleKind.WishDismissed:
                case ChronicleKind.Petition: return Wishes;
                case ChronicleKind.PersonalTouch: return Promise;
                case ChronicleKind.Meeting: return Council;
                case ChronicleKind.AmbitionChosen:
                case ChronicleKind.AmbitionAchieved:
                case ChronicleKind.AmbitionFailed:
                case ChronicleKind.AmbitionAbandoned: return Ambition;
                case ChronicleKind.Council: return Decree;
                case ChronicleKind.Bond: return Bonds;
                case ChronicleKind.Life: return LifeGoal;
                case ChronicleKind.Secret: return Secret;
                case ChronicleKind.Loss: return Death;
                case ChronicleKind.Dream: return Dream;
                case ChronicleKind.Stranger: return Visitor;
                case ChronicleKind.World: return WorldEvent;
                default: return Journal;
            }
        }

        /// <summary>The icon for a kind of bond.</summary>
        public static Texture2D For(TieKind k)
        {
            switch (k)
            {
                case TieKind.Friends: return Heart;
                case TieKind.Rivals: return Raid;
                case TieKind.Comrades: return CatDefense;
                case TieKind.Mentor: return Chronicle;
                default: return Bonds;
            }
        }

        /// <summary>The icon for a part of the almanac.</summary>
        public static Texture2D For(AlmanacCategory c)
        {
            switch (c)
            {
                case AlmanacCategory.Basics: return CatBasics;
                case AlmanacCategory.Council: return Council;
                case AlmanacCategory.Food: return CatFood;
                case AlmanacCategory.Rooms: return Rooms;
                case AlmanacCategory.Mood: return Moods;
                case AlmanacCategory.Defense: return CatDefense;
                case AlmanacCategory.Defending: return Defenses ?? CatDefense;
                case AlmanacCategory.Health: return CatHealth;
                case AlmanacCategory.Management: return CatManagement;
                case AlmanacCategory.LowTech: return CatLowTech;
                case AlmanacCategory.RoomDesign: return CatRoomDesign;
                case AlmanacCategory.Mistakes: return Warning;
                case AlmanacCategory.Royalty: return CatRoyalty;
                case AlmanacCategory.Ideology: return CatIdeology;
                case AlmanacCategory.Biotech: return CatBiotech;
                case AlmanacCategory.Anomaly: return CatAnomaly;
                case AlmanacCategory.Odyssey: return CatOdyssey;
                case AlmanacCategory.Numbers: return CatNumbers;
                case AlmanacCategory.Mods: return CatMods;
                default: return Almanac;
            }
        }
    }

    /// <summary>
    /// The building blocks every Rimfolk page is drawn with, so the pages share one look: the palette, spacing, and
    /// helpers for page headers, cards, pills, meters, portraits and chips. Each draws in the game's visual language (dark
    /// panels, white and gray text, small accents, tinted white icons), or, inside a window in Rimfolk's frame with
    /// "Rimfolk's own look" on, in Rimfolk's own (rounded, flat, the mockup's palette: UI/UiKitSkin.cs).
    /// </summary>
    [StaticConstructorOnStartup]
    public static partial class UiKit
    {
        private static readonly Dictionary<int, GUIStyle> sizedStyles = new Dictionary<int, GUIStyle>();

        /// <summary>
        /// The game's medium font at a size of its own, plain text (no tags), for large letters: measure and draw with the same
        /// style. The game's own measuring (Text.CalcSize, Text.CalcHeight) strips size tags first, so text drawn with
        /// "&lt;size=26&gt;" is measured at the small size and comes out cut or clipped.
        /// </summary>
        public static GUIStyle Sized(int size, TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = true)
        {
            int key = size * 100 + (int)anchor * 2 + (wrap ? 1 : 0);
            if (!sizedStyles.TryGetValue(key, out var style))
            {
                style = new GUIStyle(Text.fontStyles[(int)GameFont.Medium]) { fontSize = size, alignment = anchor, wordWrap = wrap, richText = false };
                sizedStyles[key] = style;
            }
            return style;
        }

        /// <summary>Plain text in a <see cref="Sized"/> style at a width: its height, and drawn in a colour; the height drawn.</summary>
        public static float SizedLabel(float x, float y, float w, string text, int size, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            if (text.NullOrEmpty()) return 0f;
            var style = Sized(size, anchor);
            var content = new GUIContent(text.StripTags());
            float h = style.CalcHeight(content, w);
            var was = GUI.color;
            GUI.color = color;
            GUI.Label(new Rect(x, y, w, h), content, style);
            GUI.color = was;
            return h;
        }

        // ---------------- Tokens ----------------
        // The colours by meaning (docs/design/interface.md, "Colour"), one set for every page and window: a page draws
        // with these and makes no colour of its own (Tools/Tests/LookTests.cs reads every file under UI/ for one). Colour
        // carries meaning only, and always beside a word or an icon, never alone. A token made fainter (WithAlpha) or
        // quieter (Quieter) keeps its meaning. The tokens end at "End of the tokens"; nothing else in UiKit makes a colour.
        // Each token has two values: the game's look (as Rimfolk was drawn before) and Rimfolk's own (the setting "Rimfolk's
        // own look", docs/design/rimfolk-look.md, its palette in UI/SkinMath.cs). A window in Rimfolk's frame draws its
        // contents in its own look (OwnLook, set by UI/WindowFrame.cs), every other place in the game's.

        /// <summary>Text.</summary>
        public static Color Ink => own ? own_Ink : game_Ink;
        /// <summary>Secondary text: what something is, a note, a date.</summary>
        public static Color Faint => own ? own_Faint : game_Faint;
        /// <summary>Quiet: what is out of reach, past or empty.</summary>
        public static Color Dim => own ? own_Dim : game_Dim;
        /// <summary>A section's heading.</summary>
        public static Color Heading => own ? own_Heading : game_Heading;
        /// <summary>Ours, chosen, the colony; the mode or tab that shows. In Rimfolk's own look, its one accent.</summary>
        public static Color Gold => own ? own_Gold : game_Gold;
        /// <summary>A name that leads to its card: a light parchment, a little warmer than the text, a dotted line under it.</summary>
        public static Color Link => own ? own_Link : game_Link;
        public static Color LinkLine => own ? own_LinkLine : game_LinkLine;
        public static Color LinkHot => own ? own_LinkHot : game_LinkHot;
        /// <summary>A stance or a state that is good: friendly, allied, well, for (green, or the own look's blue).</summary>
        public static Color Warm => own ? own_Warm : game_Warm;
        /// <summary>A stance neither warm nor sour: neutral or wary; what is under way.</summary>
        public static Color Cool => own ? own_Cool : game_Cool;
        /// <summary>Hostile, bad, against (red, or the own look's orange).</summary>
        public static Color Sour => own ? own_Sour : game_Sour;
        /// <summary>Needs the player soon.</summary>
        public static Color Soon => own ? own_Soon : game_Soon;
        /// <summary>Harm now: brighter than Sour, always with the warning icon.</summary>
        public static Color Danger => own ? own_Danger : game_Danger;
        /// <summary>Finished, kept, answered.</summary>
        public static Color Done => own ? own_Done : game_Done;
        /// <summary>World events and news from afar.</summary>
        public static Color World => own ? own_World : game_World;

        // Surfaces: translucent in the game's look, so they sit on any of the game's panels (the drawer's and a preview's are
        // solid); in Rimfolk's own, the palette's panels and edges.
        public static Color CardFill => own ? own_CardFill : game_CardFill;
        public static Color CardHover => own ? own_CardHover : game_CardHover;
        public static Color CardSelected => own ? own_CardSelected : game_CardSelected;
        public static Color CardBorder => own ? own_CardBorder : game_CardBorder;
        public static Color ZebraFill => own ? own_ZebraFill : game_ZebraFill;
        public static Color DividerColor => own ? own_DividerColor : game_DividerColor;
        /// <summary>A meter's or a bar's dark track, and its edge.</summary>
        public static Color MeterBack => own ? own_MeterBack : game_MeterBack;
        public static Color MeterEdge => own ? own_MeterEdge : game_MeterEdge;
        /// <summary>A dark backing under words drawn on a picture (a map's labels, its legend), and behind an icon.</summary>
        public static Color Shade => own ? own_Shade : game_Shade;
        /// <summary>The ground of a map drawn in a page, and a portrait's or a badge's disc.</summary>
        public static Color Ground => own ? own_Ground : game_Ground;
        public static Color PortraitBack => own ? own_PortraitBack : game_PortraitBack;
        public static Color DrawerFill => own ? own_DrawerFill : game_DrawerFill;
        public static Color PreviewFill => own ? own_PreviewFill : game_PreviewFill;
        public static Color PreviewEdge => own ? own_PreviewEdge : game_PreviewEdge;
        /// <summary>The count badge's plate: the gold, darkened.</summary>
        public static Color BadgeFill => own ? own_BadgeFill : game_BadgeFill;

        // Rimfolk's own frame and controls (UI/UiKitSkin.cs, UI/WindowFrame.cs): the same in either look, drawn only in its own.
        /// <summary>The window's ground, a panel on it, and a card, button or field raised on the panel.</summary>
        public static readonly Color WindowGround = Hex(SkinMath.WindowGround), Panel = Hex(SkinMath.Panel), Raised = Hex(SkinMath.Raised);
        /// <summary>A raised thing under the mouse, and held down.</summary>
        public static readonly Color RaisedHover = Hex(SkinMath.RaisedHover), Pressed = Hex(SkinMath.Pressed);
        /// <summary>The faint edge around a card, a field, the window; and under the mouse.</summary>
        public static readonly Color Edge = Hex(SkinMath.Edge), EdgeStrong = Hex(SkinMath.EdgeStrong);
        /// <summary>The one accent (a primary button, a lit tab, a focused field), under the mouse, held, and the word on it.</summary>
        public static readonly Color Accent = Hex(SkinMath.Accent), AccentHover = Hex(SkinMath.AccentHover), AccentPressed = Hex(SkinMath.AccentPressed),
            AccentInk = Hex(SkinMath.AccentInk);
        /// <summary>The soft shadow under the window and a card.</summary>
        public static readonly Color ShadowInk = new Color(0f, 0f, 0f, 0.45f);
        /// <summary>Plain white, for the kit's white textures and the game's icons drawn as they are.</summary>
        public static readonly Color Plain = Color.white;

        // The names the pages used before the tokens, each now one of them, so code that reads them draws the same set.
        public static Color Good => Warm;
        public static Color Bad => Sour;
        public static Color Warn => Soon;
        public static Color Info => Cool;
        public static Color Neutral => Faint;
        public static Color Quote => Ink;
        public static Color HeaderColor => Heading;
        public static Color DreamColor => Faint;
        public static Color LossColor => Faint;
        public static Color StrangerColor => Cool;
        public static Color WorldColor => World;

        /// <summary>Whether a window in Rimfolk's frame is drawing its contents in Rimfolk's own look now (UI/WindowFrame.cs sets it).</summary>
        private static bool own;

        // The game's look: the values Rimfolk drew with before its own.
        private static readonly Color game_Ink = Color.white;
        private static readonly Color game_Faint = new Color(0.7f, 0.7f, 0.7f);
        private static readonly Color game_Dim = new Color(0.5f, 0.5f, 0.5f);
        private static readonly Color game_Heading = new Color(0.95f, 0.85f, 0.6f);
        private static readonly Color game_Gold = new Color(1f, 0.83f, 0.47f);
        private static readonly Color game_Link = new Color(0.945f, 0.863f, 0.667f);
        private static readonly Color game_LinkLine = new Color(0.945f, 0.863f, 0.667f, 0.5f);
        private static readonly Color game_LinkHot = new Color(1f, 0.949f, 0.812f);
        private static readonly Color game_Warm = new Color(0.52f, 0.85f, 0.5f);
        private static readonly Color game_Cool = new Color(0.616f, 0.714f, 0.839f);
        private static readonly Color game_Sour = new Color(0.93f, 0.45f, 0.38f);
        private static readonly Color game_Soon = new Color(0.95f, 0.66f, 0.28f);
        private static readonly Color game_Danger = new Color(1f, 0.353f, 0.282f);
        private static readonly Color game_Done = new Color(0.561f, 0.627f, 0.561f);
        private static readonly Color game_World = new Color(0.72f, 0.8f, 0.95f);
        private static readonly Color game_CardFill = new Color(1f, 1f, 1f, 0.035f);
        private static readonly Color game_CardHover = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color game_CardSelected = new Color(1f, 1f, 1f, 0.11f);
        private static readonly Color game_CardBorder = new Color(1f, 1f, 1f, 0.09f);
        private static readonly Color game_ZebraFill = new Color(1f, 1f, 1f, 0.03f);
        private static readonly Color game_DividerColor = new Color(1f, 1f, 1f, 0.13f);
        private static readonly Color game_MeterBack = new Color(0f, 0f, 0f, 0.4f);
        private static readonly Color game_MeterEdge = new Color(1f, 1f, 1f, 0.1f);
        private static readonly Color game_Shade = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color game_Ground = new Color(0.07f, 0.08f, 0.09f, 1f);
        private static readonly Color game_PortraitBack = new Color(0.12f, 0.13f, 0.14f, 1f);
        private static readonly Color game_DrawerFill = new Color(0.125f, 0.141f, 0.157f, 1f);
        private static readonly Color game_PreviewFill = new Color(0.165f, 0.184f, 0.204f, 1f);
        private static readonly Color game_PreviewEdge = new Color(0.298f, 0.318f, 0.341f, 1f);
        private static readonly Color game_BadgeFill = new Color(0.62f, 0.45f, 0.16f, 1f);

        // Rimfolk's own look: the mockup's palette (UI/SkinMath.cs), the stances in blue and orange.
        private static readonly Color own_Ink = Hex(SkinMath.Ink);
        private static readonly Color own_Faint = Hex(SkinMath.Faint);
        private static readonly Color own_Dim = Hex(SkinMath.Dim);
        private static readonly Color own_Heading = Hex(SkinMath.Heading);
        private static readonly Color own_Gold = Hex(SkinMath.Accent);
        private static readonly Color own_Link = Hex(SkinMath.Link);
        private static readonly Color own_LinkLine = Hex(SkinMath.Link, 0.5f);
        private static readonly Color own_LinkHot = Hex(SkinMath.LinkHot);
        private static readonly Color own_Warm = Hex(SkinMath.Ally);
        private static readonly Color own_Cool = Hex(SkinMath.Cool);
        private static readonly Color own_Sour = Hex(SkinMath.Foe);
        private static readonly Color own_Soon = Hex(SkinMath.Soon);
        private static readonly Color own_Danger = Hex(SkinMath.Danger);
        private static readonly Color own_Done = Hex(SkinMath.Done);
        private static readonly Color own_World = Hex(SkinMath.World);
        private static readonly Color own_CardFill = Hex(SkinMath.Raised, 0.55f);
        private static readonly Color own_CardHover = Hex(SkinMath.RaisedHover);
        private static readonly Color own_CardSelected = Hex(SkinMath.Accent, 0.13f);
        private static readonly Color own_CardBorder = Hex(SkinMath.Edge);
        private static readonly Color own_ZebraFill = new Color(1f, 1f, 1f, 0.022f);
        private static readonly Color own_DividerColor = Hex(SkinMath.Edge, 0.8f);
        private static readonly Color own_MeterBack = Hex(SkinMath.WindowGround);
        private static readonly Color own_MeterEdge = Hex(SkinMath.Edge);
        private static readonly Color own_Shade = Hex(SkinMath.WindowGround, 0.82f);
        private static readonly Color own_Ground = Hex(0x141618);
        private static readonly Color own_PortraitBack = Hex(SkinMath.Raised);
        private static readonly Color own_DrawerFill = Hex(SkinMath.Raised);
        private static readonly Color own_PreviewFill = Hex(SkinMath.Raised);
        private static readonly Color own_PreviewEdge = Hex(SkinMath.EdgeStrong);
        private static readonly Color own_BadgeFill = Hex(SkinMath.AccentPressed);

        /// <summary>A palette value as a colour.</summary>
        private static Color Hex(uint rgb, float alpha = 1f) => new Color(SkinMath.R(rgb), SkinMath.G(rgb), SkinMath.B(rgb), alpha);

        /// <summary>The qualities' colours, awful to legendary (ItemPortraitMath: the game has none), the same in either look.</summary>
        private static readonly Color[] qualityColours = Array.ConvertAll(ItemPortraitMath.QualityColours, c => Hex(c));

        /// <summary>
        /// The weather page's colours, the same in either look (both grounds are dark; Weather/WeatherChartMath.cs has their
        /// values and why): the temperature scale's stops, cold to hot, with a grey middle at a mild temperature; and the
        /// weather's own, rain blue, snow white, a storm amber, fog grey, days warm enough for crops green, the sun's light pale
        /// gold. Each is drawn beside its word, icon or the scale's legend.
        /// </summary>
        public static readonly Color[] TempScale = Array.ConvertAll(WeatherChartMath.TempStopRgb, c => Hex(c));

        public static readonly Color WxRain = Hex(WeatherChartMath.RainRgb), WxSnow = Hex(WeatherChartMath.SnowRgb), WxStorm = Hex(WeatherChartMath.StormRgb),
            WxFog = Hex(WeatherChartMath.FogRgb), WxGrow = Hex(WeatherChartMath.GrowRgb), WxSun = Hex(WeatherChartMath.SunRgb);

        // ---------------- End of the tokens ----------------

        /// <summary>A token a step quieter (toward Faint): "likes" beside "loves", "dislikes" beside "hates".</summary>
        public static Color Quieter(Color c, float t = 0.45f) => Color.Lerp(c, Faint, t);

        /// <summary>A token as a faint wash behind a card or a row (in force, chosen, asked for).</summary>
        public static Color Wash(Color c) => WithAlpha(c, 0.07f);

        /// <summary>A temperature's colour on the weather page's scale (<see cref="TempScale"/>), blended between its two stops.</summary>
        public static Color TempColor(float t)
        {
            WeatherChartMath.TempStop(t, out int i, out float f);
            return Color.Lerp(TempScale[i], TempScale[i + 1], f);
        }

        /// <summary>An advice's level by its token: harm now, bad, soon, worth knowing, an idea.</summary>
        public static Color LevelColor(AdviceLevel level)
        {
            switch (level)
            {
                case AdviceLevel.Critical: return Danger;
                case AdviceLevel.High: return Sour;
                case AdviceLevel.Medium: return Soon;
                case AdviceLevel.Low: return Faint;
                default: return Cool;
            }
        }

        // ---------------- The grid ----------------
        // docs/design/interface.md, "Spacing and sizes": a 4 pixel grid; the pages lay out with these.

        /// <summary>Window and drawer padding.</summary>
        public const float Padding = 12f;
        /// <summary>Between sections.</summary>
        public const float SectionGap = 16f;
        /// <summary>Between cards.</summary>
        public const float CardGap = 8f;
        /// <summary>Inside a card.</summary>
        public const float CardInset = 10f;
        /// <summary>A row in a dense list.</summary>
        public const float RowDense = 22f;
        /// <summary>A standard row, and a button.</summary>
        public const float RowStandard = 28f;
        /// <summary>A row with a portrait, or with a second line.</summary>
        public const float RowPortrait = 40f;
        /// <summary>A card's head.</summary>
        public const float CardHeadHeight = 56f;
        /// <summary>Icons: in a dense row, in a row, in the corner and on a card's head.</summary>
        public const float IconDense = 14f, IconRow = 18f, IconHead = 24f;

        public const float Gap = 8f;
        public const float Pad = 8f;
        /// <summary>Height of <see cref="PageHeader"/>, with the space below it.</summary>
        public const float HeaderHeight = 56f;
        /// <summary>Height of <see cref="SectionTitle"/>, with the space below it.</summary>
        public const float SectionHeight = 32f;
        public const float RowHeight = RowStandard;
        /// <summary>Height of <see cref="Meter"/>: a line of tiny text and the bar under it.</summary>
        public const float MeterHeight = 28f;

        /// <summary>Pills use the tiny font; languages without one fall back to the small font, which needs more room.</summary>
        public static float PillHeight => Text.TinyFontSupported ? 18f : 22f;

        // ---------------- Colors by meaning ----------------

        /// <summary>Gray for neutral, greener with trust, redder with bitterness.</summary>
        public static Color TrustColor(float trust) =>
            trust >= 0f ? Color.Lerp(Neutral, Good, Mathf.Clamp01(trust / 100f)) : Color.Lerp(Neutral, Bad, Mathf.Clamp01(-trust / 100f));

        public static Color TieColor(TieKind k)
        {
            switch (k)
            {
                case TieKind.Friends: return Warm;
                case TieKind.Rivals: return Sour;
                case TieKind.Comrades: return Cool;
                case TieKind.Mentor: return Gold;
                default: return Faint;
            }
        }

        public static Color ReactionColor(DecreeReaction r)
        {
            switch (r)
            {
                case DecreeReaction.Love: return Warm;
                case DecreeReaction.Like: return Quieter(Warm);
                case DecreeReaction.Dislike: return Quieter(Sour);
                case DecreeReaction.Hate: return Sour;
                default: return Faint;
            }
        }

        /// <summary>A chronicle entry's colour by what it means: good news warm, what came to nothing quiet, the council's choices gold.</summary>
        public static Color ChronicleColor(ChronicleKind k)
        {
            switch (k)
            {
                case ChronicleKind.WishGranted:
                case ChronicleKind.AmbitionAchieved:
                case ChronicleKind.PersonalTouch: return Warm;
                case ChronicleKind.WishExpired:
                case ChronicleKind.AmbitionFailed:
                case ChronicleKind.AmbitionAbandoned:
                case ChronicleKind.WishDismissed: return Faint;
                case ChronicleKind.Meeting:
                case ChronicleKind.AmbitionChosen:
                case ChronicleKind.Council: return Gold;
                case ChronicleKind.Loss: return Faint;
                case ChronicleKind.Stranger: return Cool;
                case ChronicleKind.World: return World;
                default: return Ink;
            }
        }

        /// <summary>Green with plenty of time left, orange when it's getting short, red at the end.</summary>
        public static Color Urgency(float fractionLeft) => fractionLeft > 0.5f ? Warm : fractionLeft > 0.25f ? Soon : Sour;

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // ---------------- Text ----------------

        private static readonly Dictionary<(string, int, int), string> fitted = new Dictionary<(string, int, int), string>();
        private static readonly Dictionary<int, string> durations = new Dictionary<int, string>();

        /// <summary>The text cut with "..." to fit the width in the current font. Remembered, so it's cheap every frame.</summary>
        public static string Fit(string text, float width)
        {
            if (text.NullOrEmpty()) return text ?? "";
            if (width <= 4f) return "";
            var key = (text, (int)Text.Font, Mathf.RoundToInt(width));
            if (fitted.TryGetValue(key, out var s)) return s;
            if (fitted.Count > 4000) fitted.Clear();
            s = Text.CalcSize(text).x <= width ? text : text.Truncate(width);
            fitted[key] = s;
            return s;
        }

        /// <summary>"3.5 days" or "5 hours", remembered by the hour so meters don't format text every frame.</summary>
        public static string Duration(int ticks)
        {
            int hours = Mathf.Max(0, ticks) / GenDate.TicksPerHour;
            if (durations.TryGetValue(hours, out var s)) return s;
            if (durations.Count > 2000) durations.Clear();
            s = TextUtil.DaysString(Mathf.Max(1, hours) * GenDate.TicksPerHour);
            durations[hours] = s;
            return s;
        }

        /// <summary>One line of text, cut to fit, with the whole text as a tooltip when it had to be cut.</summary>
        public static void LabelFit(Rect r, string text, Color color, GameFont font = GameFont.Small, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            if (text.NullOrEmpty()) return;
            var oldFont = Text.Font;
            Text.Font = font;
            string s = Fit(text, r.width);
            Text.Anchor = anchor;
            GUI.color = color;
            Widgets.Label(r, s);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = oldFont;
            if (s.Length != text.Length) TooltipHandler.TipRegion(r, text);
        }

        /// <summary>Wrapped text in a color; returns its height.</summary>
        public static float Paragraph(float x, float y, float width, string text, Color color, GameFont font = GameFont.Small)
        {
            if (text.NullOrEmpty()) return 0f;
            var oldFont = Text.Font;
            Text.Font = font;
            float h = Text.CalcHeight(text, width);
            GUI.color = color;
            Widgets.Label(new Rect(x, y, width, h), text);
            GUI.color = Color.white;
            Text.Font = oldFont;
            return h;
        }

        // ---------------- Icons and lines ----------------

        public static void Icon(Rect r, Texture2D tex, Color color)
        {
            if (tex == null) return;
            GUI.color = color;
            GUI.DrawTexture(r, tex);
            GUI.color = Color.white;
        }

        public static void Divider(float x, float y, float width) => Widgets.DrawBoxSolid(new Rect(x, y, width, 1f), DividerColor);

        public static void Zebra(Rect r, int index)
        {
            if ((index & 1) == 1) Widgets.DrawBoxSolid(r, ZebraFill);
        }

        // ---------------- Page and section headers ----------------

        /// <summary>
        /// The top of a page: an icon, the title, a one-line subtitle and, on the right, an optional stat. Keeps
        /// <paramref name="reserveRight"/> free at the right for the page's own buttons. Returns its height:
        /// <see cref="HeaderHeight"/>, more with a view's modes under it.
        /// </summary>
        public static float PageHeader(Rect rect, Texture2D icon, string title, string subtitle, string stat = null, Color? statColor = null,
            float reserveRight = 0f, string tip = null) =>
            // Drawn in a window's view, it is that view's header, with its modes and its "?" (UI/UiKitViews.cs).
            ViewHeader(rect, icon, title, subtitle, stat, statColor, reserveRight, tip, ViewHead.Take());

        /// <summary>
        /// A section's heading inside a page, drawn as every section heading is (<see cref="SectionHeading"/>): an optional
        /// icon, the name in heading ink, an optional note on the right, and a line under it. A colour given tints the icon
        /// only (colour beside an icon, never a page's own). Returns <see cref="SectionHeight"/>, the space under it included.
        /// </summary>
        public static float SectionTitle(float x, float y, float width, string text, Texture2D icon = null, Color? color = null, string right = null)
        {
            HeadingLine(x, y, width, text, -1, right, icon, color ?? Heading, false, false);
            return SectionHeight;
        }

        /// <summary>A <see cref="SectionTitle"/> with how many it holds on a small plate after its name.</summary>
        public static float SectionTitle(float x, float y, float width, string text, int count, Texture2D icon = null, Color? color = null, string right = null)
        {
            HeadingLine(x, y, width, text, count, right, icon, color ?? Heading, false, false);
            return SectionHeight;
        }

        /// <summary>
        /// A <see cref="SectionTitle"/> that folds its section away when clicked, with the caret in front saying which
        /// way it is. <paramref name="open"/> says whether to draw the section under it; the key names the section in
        /// <paramref name="folds"/> (without folds it's a plain heading, always open). Returns <see cref="SectionHeight"/>.
        /// </summary>
        public static float FoldTitle(float x, float y, float width, string text, Folds folds, string key, out bool open, Texture2D icon = null,
            Color? color = null, string right = null)
        {
            open = folds == null || folds.IsOpen(key);
            if (folds == null) return SectionTitle(x, y, width, text, icon, color, right);
            var hit = new Rect(x, y, width, 24f);
            RowHover(hit);
            HeadingLine(x, y, width, text, -1, right, icon, color ?? Heading, true, open);
            TooltipHandler.TipRegion(hit, open ? FoldTips.Fold : FoldTips.Unfold);
            if (Widgets.ButtonInvisible(hit, false))
            {
                folds.Toggle(key);
                (open ? SoundDefOf.TabClose : SoundDefOf.TabOpen).PlayOneShotOnCamera();
            }
            return SectionHeight;
        }

        /// <summary>
        /// What a list shows when there's nothing in it (component 12): an icon and one sentence saying what will show here
        /// and what brings it, in a dashed frame, in the middle of the room given. Returns the height used.
        /// </summary>
        public static float EmptyState(float x, float y, float width, Texture2D icon, string text, float height = 110f)
        {
            Text.Font = GameFont.Small;
            const float iconSize = 26f;
            float textW = Mathf.Max(20f, Mathf.Min(width - 40f, 460f));
            float th = text.NullOrEmpty() ? 0f : Text.CalcHeight(text, textW);
            float total = (icon != null ? iconSize + 6f : 0f) + th;
            height = Mathf.Max(height, total + 36f);
            float top = y + (height - total) / 2f;
            // The frame around the words, not the whole room: it reads as one empty block wherever it is drawn.
            float tw = th > 0f ? Mathf.Min(textW, Text.CalcSize(text).x + 2f) : iconSize;
            float fw = Mathf.Min(width - 4f, Mathf.Max(tw, iconSize) + 40f);
            DashedBox(new Rect(x + (width - fw) / 2f, top - 12f, fw, total + 24f), CardBorder);
            if (icon != null) Icon(new Rect(x + width / 2f - iconSize / 2f, top, iconSize, iconSize), icon, Dim);
            if (th > 0f)
            {
                Text.Anchor = TextAnchor.UpperCenter;
                GUI.color = Faint;
                Widgets.Label(new Rect(x + (width - textW) / 2f, top + (icon != null ? iconSize + 6f : 0f), textW, th), text);
                GUI.color = Ink;
                Text.Anchor = TextAnchor.UpperLeft;
            }
            return height;
        }

        public static void EmptyState(Rect r, Texture2D icon, string text) => EmptyState(r.x, r.y, r.width, icon, text, r.height);

        // ---------------- Cards, tabs and pills ----------------

        /// <summary>A subtle filled box with a border, lighter under the mouse; an optional colored stripe down the left edge.</summary>
        public static void Card(Rect r, Color? accent = null, bool selected = false, bool hover = true)
        {
            if (own)
            {
                // Rimfolk's own look: a rounded raised card with a faint edge, the accent's edge round it when chosen.
                OwnCard(r, hover && Mouse.IsOver(r), selected);
                if (accent.HasValue) Round(new Rect(r.x + 3f, r.y + 6f, 3f, Mathf.Max(2f, r.height - 12f)), accent.Value, SkinMath.RadiusSmall);
                return;
            }
            var fill = selected ? CardSelected : hover && Mouse.IsOver(r) ? CardHover : CardFill;
            Widgets.DrawBoxSolidWithOutline(r, fill, CardBorder, 1);
            if (accent.HasValue) Widgets.DrawBoxSolid(new Rect(r.x, r.y, 3f, r.height), accent.Value);
        }

        public static float TabButtonWidth(string label, Texture2D icon)
        {
            Text.Font = GameFont.Small;
            return Text.CalcSize(label).x + 24f + (icon != null ? 23f : 0f);
        }

        /// <summary>A flat tab: icon and label, a gold line under it when active. Returns true when clicked.</summary>
        public static bool TabButton(Rect r, string label, Texture2D icon, bool active, string tip = null)
        {
            if (own)
            {
                if (active) Round(r, CardSelected, SkinMath.RadiusMedium);
                else if (Mouse.IsOver(r)) Round(r, CardHover, SkinMath.RadiusMedium);
            }
            else
            {
                if (active) Widgets.DrawBoxSolid(r, CardSelected);
                Widgets.DrawHighlightIfMouseover(r);
            }
            var c = active ? Color.white : Faint;
            Text.Font = GameFont.Small;
            float iconSize = Mathf.Min(18f, r.height - 8f);
            bool withIcon = icon != null && r.width >= iconSize + 40f;
            float avail = r.width - 12f - (withIcon ? iconSize + 5f : 0f);
            string text = Fit(label, avail);
            float tw = Text.CalcSize(text).x;
            float sx = r.center.x - ((withIcon ? iconSize + 5f : 0f) + tw) / 2f;
            if (withIcon)
            {
                Icon(new Rect(sx, r.center.y - iconSize / 2f, iconSize, iconSize), icon, active ? Gold : c);
                sx += iconSize + 5f;
            }
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = c;
            Widgets.Label(new Rect(sx, r.y, tw + 6f, r.height), text);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            if (active)
            {
                if (own) Round(new Rect(r.x + 6f, r.yMax - 2f, r.width - 12f, 2f), Gold, SkinMath.RadiusSmall);
                else Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - 2f, r.width, 2f), Gold);
            }
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            else if (text.Length != label.Length) TooltipHandler.TipRegion(r, label);
            return Widgets.ButtonInvisible(r);
        }

        /// <summary>A short colored tag ("Promised", "Last call").</summary>
        public struct PillSpec
        {
            public string label;
            public Color color;
            public Texture2D icon;
            public string tip;
            /// <summary>The thing the pill names (a people, a person), or none: with one, the pill is a link to its card.</summary>
            public ThingRef thing;

            public PillSpec(string label, Color color, Texture2D icon = null, string tip = null, ThingRef thing = default)
            {
                this.label = label;
                this.color = color;
                this.icon = icon;
                this.tip = tip;
                this.thing = thing;
            }
        }

        /// <summary>Whether a colour says something (a stance, a state), so a chip shows it as a dot: not the inks.</summary>
        private static bool Says(Color c) => c != Ink && c != Faint && c != Dim && c != Heading && c.a > 0.5f;

        public static float PillWidth(string label, Texture2D icon = null) => KeptWidth(label ?? "", GameFont.Tiny) + 12f + (icon != null ? 14f : 10f);

        /// <summary>A pill's width as drawn in its colour (a dot only where the colour says something).</summary>
        public static float PillWidth(string label, Texture2D icon, Color color) =>
            KeptWidth(label ?? "", GameFont.Tiny) + 12f + (icon != null ? 14f : Says(color) ? 10f : 0f);

        /// <summary>
        /// A tag ("In force", "Last call", "friendly"), drawn as a state chip (component 7): a small frame, its icon or a dot
        /// in its colour, and its word in ink, so the colour sits beside the word. Returns its width.
        /// </summary>
        public static float Pill(float x, float y, string label, Color color, Texture2D icon = null, string tip = null, float maxWidth = 9999f) =>
            Chip(x, y, label, color, icon, tip, maxWidth, PillHeight, false);

        /// <summary>A pill or a state chip: the frame, the icon or the dot, the word (link ink with <paramref name="link"/>). Returns its width.</summary>
        private static float Chip(float x, float y, string label, Color color, Texture2D icon, string tip, float maxWidth, float height, bool link)
        {
            if (label.NullOrEmpty()) return 0f;
            bool dot = icon == null && Says(color);
            float w = Mathf.Min(PillWidth(label, icon, color), maxWidth);
            var r = new Rect(x, y, w, height);
            if (own) RoundBox(r, Raised, Edge, SkinMath.RadiusCard);
            else Widgets.DrawBoxSolidWithOutline(r, CardFill, CardBorder, 1);
            float tx = r.x + 6f;
            if (icon != null)
            {
                Icon(new Rect(tx - 1f, r.center.y - 6f, 12f, 12f), icon, color);
                tx += 14f;
            }
            else if (dot)
            {
                DiscFill(new Rect(tx, r.center.y - 3f, 6f, 6f), color);
                tx += 10f;
            }
            LabelFit(new Rect(tx, r.y, Mathf.Max(0f, r.xMax - tx - 2f), r.height), label, link ? Mouse.IsOver(r) ? LinkHot : Link : Says(color) ? Ink : color,
                GameFont.Tiny);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return w;
        }

        /// <summary>Pills in a row, wrapping when the width runs out. Returns the height used (0 for none). With draw off, only measures.</summary>
        public static float Pills(float x, float y, float width, List<PillSpec> pills, bool draw = true)
        {
            if (pills == null || pills.Count == 0) return 0f;
            float cx = x, cy = y, h = PillHeight;
            for (int i = 0; i < pills.Count; i++)
            {
                var p = pills[i];
                float w = Mathf.Min(PillWidth(p.label, p.icon, p.color), width);
                if (cx > x && cx + w > x + width)
                {
                    cx = x;
                    cy += h + 4f;
                }
                if (draw)
                {
                    // A pill that names a thing keeps its meaning in its colour and tooltip, and leads to the thing's card.
                    bool link = !p.thing.IsNone;
                    Chip(cx, cy, p.label, p.color, p.icon, link && Previews.Shown == p.thing ? null : p.tip, width, PillHeight, link);
                    if (link) PillLink(new Rect(cx, cy, w, PillHeight), p);
                }
                cx += w + 4f;
            }
            return cy - y + h;
        }

        /// <summary>A pill as a link: a fine line under its words, a preview after a pause, the thing's card on a click.</summary>
        private static void PillLink(Rect r, PillSpec p)
        {
            bool over = Mouse.IsOver(r);
            float lx = r.x + 6f + (p.icon != null ? 14f : Says(p.color) ? 10f : 0f);
            LinkText.Underline(lx, r.yMax - 3f, Mathf.Max(0f, Mathf.Min(r.xMax - 6f, lx + KeptWidth(p.label, GameFont.Tiny) - 2f) - lx), over);
            if (over) Previews.Hover(p.thing, r);
            if (!Widgets.ButtonInvisible(r, false)) return;
            Cards.Click();
            Cards.Open(p.thing);
        }

        // ---------------- Meters ----------------

        /// <summary>A thin bar with a dark track.</summary>
        public static void Bar(Rect r, float fill, Color color)
        {
            if (own)
            {
                // Rimfolk's own look: a rounded track and a rounded fill, no hard edges.
                RoundBox(r, MeterBack, MeterEdge, SkinMath.RadiusSmall);
                fill = Mathf.Clamp01(fill);
                if (fill > 0f) Round(new Rect(r.x + 1f, r.y + 1f, Mathf.Max(Mathf.Min(r.height - 2f, r.width - 2f), (r.width - 2f) * fill), Mathf.Max(1f, r.height - 2f)),
                    WithAlpha(color, 0.9f), SkinMath.RadiusSmall);
                return;
            }
            Widgets.DrawBoxSolidWithOutline(r, MeterBack, MeterEdge, 1);
            fill = Mathf.Clamp01(fill);
            if (fill <= 0f) return;
            var f = new Rect(r.x + 1f, r.y + 1f, Mathf.Max(1f, (r.width - 2f) * fill), Mathf.Max(1f, r.height - 2f));
            Widgets.DrawBoxSolid(f, WithAlpha(color, 0.85f));
            Widgets.DrawBoxSolid(new Rect(f.x, f.y, f.width, 1f), WithAlpha(Ink, 0.2f));
        }

        /// <summary>
        /// A labelled bar: the label on the left, the value on the right, the bar underneath. Meant for a rect
        /// <see cref="MeterHeight"/> tall.
        /// </summary>
        public static void Meter(Rect r, float fill, Color color, string label, string value = null, Texture2D icon = null, string tip = null)
        {
            float lx = r.x;
            if (icon != null)
            {
                Icon(new Rect(r.x, r.y + 2f, 14f, 14f), icon, color);
                lx += 18f;
            }
            var old = Text.Font;
            Text.Font = GameFont.Tiny;
            float vw = value.NullOrEmpty() ? 0f : Mathf.Min(Text.CalcSize(value).x + 4f, r.width * 0.6f);
            if (vw > 0f) LabelFit(new Rect(r.xMax - vw, r.y, vw, 18f), value, color, GameFont.Tiny, TextAnchor.MiddleRight);
            if (!label.NullOrEmpty()) LabelFit(new Rect(lx, r.y, Mathf.Max(0f, r.xMax - vw - 4f - lx), 18f), label, Faint, GameFont.Tiny);
            Text.Font = old;
            Bar(new Rect(r.x, r.y + 19f, r.width, Mathf.Max(4f, Mathf.Min(8f, r.height - 20f))), fill, color);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        /// <summary>Time left as a meter: the bar is the share of the time still left, colored by how close it is.</summary>
        public static void Countdown(Rect r, int ticksLeft, int totalTicks, string label, string tip = null)
        {
            float left = totalTicks > 0 ? Mathf.Clamp01(ticksLeft / (float)totalTicks) : 0f;
            Meter(r, left, Urgency(left), label, Duration(ticksLeft), null, tip);
        }

        // ---------------- Portraits and chips ----------------

        private static readonly Texture2D Disc = MakeCircle(64, 0f);
        private static readonly Texture2D Ring = MakeCircle(64, 0.8f);

        /// <summary>A round portrait this wide and up carries the mark of the person's people at its foot.</summary>
        public const float PortraitMarkFrom = 60f;

        /// <summary>
        /// A person's face in a circle, with a colored ring around it: the face engine's steady face (UI/Faces/FaceEngine.cs),
        /// framed by their own head so a child or another race's head fills it as a grown-up's does, on their own colour with
        /// a soft light behind the head, and from <see cref="PortraitMarkFrom"/> across the mark of their people at its foot.
        /// It faces <paramref name="turn"/> (two people side by side face each other), takes their pose from
        /// <see cref="FacePoseMath.PoseFrom"/> across, and shows the dead grey at any size.
        /// </summary>
        public static void Portrait(Rect r, Pawn p, Color ring, float alpha = 1f, FaceTurn turn = FaceTurn.Front)
        {
            if (p == null || Event.current.type != EventType.Repaint) return;
            var back = FaceEngine.Backdrop(p);
            GUI.color = WithAlpha(back, alpha);
            if (Disc != null) GUI.DrawTexture(r, Disc);
            else Widgets.DrawBoxSolid(r, WithAlpha(back, alpha));
            float inset = Mathf.Max(1f, Mathf.Round(r.width * 0.07f));
            var inner = r.ContractedBy(inset);
            FaceEngine.DrawRound(inner, p, FaceEngine.PoseOf(p, turn, r.width >= FacePoseMath.PoseFrom), alpha);
            PortraitEffects.Draw(inner, p, false, true, alpha);
            GUI.color = WithAlpha(ring, ring.a * alpha);
            if (Ring != null) GUI.DrawTexture(r, Ring);
            else Widgets.DrawBox(r, 2);
            GUI.color = Color.white;
            if (r.width >= PortraitMarkFrom)
            {
                float m = Mathf.Round(r.width * 0.3f);
                FaceEngine.DrawMark(new Rect(r.xMax - m, r.yMax - m, m, m), p, alpha);
            }
        }

        /// <summary>A filled circle (a glow behind a portrait, a dot at the end of a line).</summary>
        public static void DiscFill(Rect r, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (Disc == null)
            {
                Widgets.DrawBoxSolid(r, color);
                return;
            }
            GUI.color = color;
            GUI.DrawTexture(r, Disc);
            GUI.color = Color.white;
        }

        /// <summary>A colored ring (a mark picked on the region map).</summary>
        public static void RingDraw(Rect r, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color = color;
            if (Ring != null) GUI.DrawTexture(r, Ring);
            else Widgets.DrawBox(r, 2);
            GUI.color = Color.white;
        }

        /// <summary>An icon in a small dark disc with a colored ring: the nodes of a timeline.</summary>
        public static void Badge(Rect r, Texture2D icon, Color color)
        {
            if (Event.current.type == EventType.Repaint)
            {
                GUI.color = PortraitBack;
                if (Disc != null) GUI.DrawTexture(r, Disc);
                else Widgets.DrawBoxSolid(r, PortraitBack);
                GUI.color = WithAlpha(color, 0.85f);
                if (Ring != null) GUI.DrawTexture(r, Ring);
                else Widgets.DrawBox(r, 1);
                GUI.color = Color.white;
            }
            if (icon != null) Icon(r.ContractedBy(Mathf.Round(r.width * 0.24f)), icon, color);
        }

        /// <summary>
        /// A texture drawn as a circle, in horizontal strips each as wide as the circle is there; the picture moved inside the
        /// circle by <paramref name="right"/> and <paramref name="down"/> shares of it (the face engine sets a head on its
        /// body so), the circle itself staying put.
        /// </summary>
        public static void DrawInCircle(Rect r, Texture tex, float right = 0f, float down = 0f) => DrawInCircle(r, tex, new Rect(-right, down, 1f, 1f));

        /// <summary>
        /// A part of a texture drawn as a circle: <paramref name="view"/> is the part in the texture's coordinates (from its
        /// foot up; a negative width draws it mirrored), spread over the circle in horizontal strips. The circle is set on
        /// whole screen pixels first and cut on whole pixel rows (CircleStripsMath), so each strip starts where the one
        /// above it ends and no line shows between them; each strip's part of the picture is read from the same rows.
        /// </summary>
        public static void DrawInCircle(Rect r, Texture tex, Rect view)
        {
            var a = OnScreenPixels(r, out int wPx, out int hPx);
            if (wPx <= 0 || hPx <= 0 || a.width <= 0f || a.height <= 0f) return;
            // One screen pixel in this rect's own units (the interface scale and any zoom in between).
            float ux = a.width / wPx, uy = a.height / hPx;
            int step = CircleStripsMath.RowsPerStrip(hPx);
            for (int top = 0; top < hPx; top += step)
            {
                int rows = Mathf.Min(step, hPx - top);
                if (!CircleStripsMath.Strip(wPx, hPx, top, rows, out int left, out int cols)) continue;
                var strip = Rect.MinMaxRect(a.x + left * ux, a.y + top * uy, a.x + (left + cols) * ux, a.y + (top + rows) * uy);
                // Texture coordinates start at the bottom.
                float fx = (float)left / wPx, fw = (float)cols / wPx, fy = 1f - (float)(top + rows) / hPx, fh = (float)rows / hPx;
                GUI.DrawTextureWithTexCoords(strip, tex, new Rect(view.x + fx * view.width, view.y + fy * view.height, fw * view.width, fh * view.height));
            }
        }

        /// <summary>
        /// The rect set on whole screen pixels: its corners taken to the screen (the interface scale and the windows'
        /// offsets in between), rounded, and brought back, with how many pixels wide and tall it is there. Under a turned
        /// matrix (a head tilted on its body) nothing lines up with the screen's rows, so it is cut on whole units instead.
        /// GUIToScreenPoint and ScreenToGUIPoint are in both 1.6 and 1.7 (1.7 has no AlignRectToDevice with pixel counts).
        /// </summary>
        private static Rect OnScreenPixels(Rect r, out int wPx, out int hPx)
        {
            var m = GUI.matrix;
            if (Mathf.Abs(m.m01) <= 1e-4f && Mathf.Abs(m.m10) <= 1e-4f)
            {
                var s0 = GUIUtility.GUIToScreenPoint(new Vector2(r.xMin, r.yMin));
                var s1 = GUIUtility.GUIToScreenPoint(new Vector2(r.xMax, r.yMax));
                float x0 = Mathf.Round(s0.x), y0 = Mathf.Round(s0.y), x1 = Mathf.Round(s1.x), y1 = Mathf.Round(s1.y);
                wPx = Mathf.RoundToInt(x1 - x0);
                hPx = Mathf.RoundToInt(y1 - y0);
                // Only as far as it makes sense (a few times the rect's own size either way); else whole units, below.
                if (wPx > 0 && hPx > 0 && wPx < r.width * 8f + 2f && wPx > r.width / 8f - 2f && hPx < r.height * 8f + 2f && hPx > r.height / 8f - 2f)
                {
                    var g0 = GUIUtility.ScreenToGUIPoint(new Vector2(x0, y0));
                    var g1 = GUIUtility.ScreenToGUIPoint(new Vector2(x1, y1));
                    var a = Rect.MinMaxRect(g0.x, g0.y, g1.x, g1.y);
                    if (a.width > 0f && a.height > 0f && Mathf.Abs(a.x - r.x) < 2f + r.width && Mathf.Abs(a.y - r.y) < 2f + r.height) return a;
                }
            }
            wPx = Mathf.Max(1, Mathf.RoundToInt(r.width));
            hPx = Mathf.Max(1, Mathf.RoundToInt(r.height));
            return r;
        }

        private static Texture2D MakeCircle(int size, float innerFraction)
        {
            try
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {
                    name = innerFraction > 0f ? "RimfolkRing" : "RimfolkDisc",
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[size * size];
                float c = size / 2f, ro = size / 2f - 1f, ri = ro * innerFraction;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + 0.5f - c, dy = y + 0.5f - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(ro - d + 0.5f);
                        if (innerFraction > 0f) a *= Mathf.Clamp01(d - ri + 0.5f);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(true, true);
                return tex;
            }
            catch (Exception e)
            {
                Log.Warning("[Rimfolk] Couldn't make an interface texture: " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// A colonist's portrait with a ring in their trust color, and their name; clicking it opens their card. Returns the
        /// width used. With <paramref name="link"/>, the name is drawn as a link (link ink, a fine line under it) and a pause
        /// on the chip shows their preview, which then stands in for its tooltip.
        /// </summary>
        public static float PawnChip(float x, float y, Pawn p, float size = 24f, bool showName = true, float maxWidth = 160f, Color? ring = null,
            Func<string> tip = null, bool clickable = true, bool link = false)
        {
            if (p == null) return 0f;
            var comp = CouncilGameComponent.Instance;
            var rc = ring ?? (comp != null ? TrustColor(comp.standings.TrustOf(p)) : Neutral);
            float w = size;
            string name = null;
            var font = size >= 22f ? GameFont.Small : GameFont.Tiny;
            if (showName && maxWidth > size + 24f)
            {
                Text.Font = font;
                name = Fit(p.LabelShort, maxWidth - size - 6f);
                w += 5f + Text.CalcSize(name).x;
            }
            var r = new Rect(x, y, Mathf.Min(w, Mathf.Max(size, maxWidth)), size);
            if (clickable) Widgets.DrawHighlightIfMouseover(r);
            Portrait(new Rect(x, y, size, size), p, rc);
            var thing = link && clickable ? ThingRefs.Of(p) : ThingRef.None;
            bool over = Mouse.IsOver(r);
            if (name != null)
            {
                Text.Font = font;
                Text.Anchor = TextAnchor.MiddleLeft;
                var nr = new Rect(x + size + 5f, y, r.width - size - 5f, size);
                if (!thing.IsNone) GUI.color = over ? LinkHot : Link;
                Widgets.Label(nr, name);
                GUI.color = Color.white;
                if (!thing.IsNone) LinkText.Underline(nr.x, y + size / 2f + (font == GameFont.Tiny ? 6f : 8f), Mathf.Min(Text.CalcSize(name).x - 4f, nr.width), over);
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }
            if (!thing.IsNone && over) Previews.Hover(thing, r);
            var pawn = p;
            if (thing.IsNone || Previews.Shown != thing) TooltipHandler.TipRegion(r, tip ?? (() => ChipTip(pawn, clickable)), p.thingIDNumber ^ 0x51C4);
            if (clickable && Widgets.ButtonInvisible(r)) Cards.Open(p);
            return r.width;
        }

        private static string ChipTip(Pawn p, bool clickable)
        {
            var comp = CouncilGameComponent.Instance;
            string tip = p.LabelShortCap;
            if (comp != null && p.IsColonist)
                tip += "\n" + "CC_Story_Trust".Translate(("CC_Trust_" + PawnStanding.LevelFor(comp.standings.TrustOf(p))).Translate()).Resolve();
            if (clickable) tip += "\n\n" + "CC_UI_OpenPage".Translate();
            return tip;
        }

        /// <summary>A thing's icon and label. Returns the width used.</summary>
        public static float ThingChip(float x, float y, ThingDef def, string label = null, float size = 24f, float maxWidth = 200f)
        {
            if (def == null) return 0f;
            label = label ?? def.LabelCap.ToString();
            Text.Font = GameFont.Small;
            string text = Fit(label, maxWidth - size - 6f);
            float w = Mathf.Min(maxWidth, size + 5f + Text.CalcSize(text).x);
            var r = new Rect(x, y, w, size);
            try
            {
                if (Widgets.CanDrawIconFor(def)) Widgets.DefIcon(new Rect(x, y, size, size), def);
            }
            catch (Exception)
            {
                // A modded thing without a usable graphic: just the name.
            }
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(x + size + 5f, y, w - size - 5f, size), text);
            Text.Anchor = TextAnchor.UpperLeft;
            var d = def;
            TooltipHandler.TipRegion(r, () => d.LabelCap + (d.description.NullOrEmpty() ? "" : "\n\n" + d.description), d.shortHash ^ 0x7C41);
            return w;
        }

        public static float FactionChipWidth(Faction f, float height = 22f, float maxWidth = 220f)
        {
            if (f == null) return 0f;
            var old = Text.Font;
            Text.Font = GameFont.Small;
            string name = Fit(f.Name ?? f.def?.label ?? "?", maxWidth - height - 12f);
            float w = Mathf.Min(maxWidth, height + 10f + Text.CalcSize(name).x);
            Text.Font = old;
            return w;
        }

        /// <summary>
        /// A faction's icon in its color, and its name. Returns the width used. With <paramref name="link"/> (Rimfolk's
        /// windows that open cards), its name is a link: a preview after a pause, its people's card on a click.
        /// </summary>
        public static float FactionChip(float x, float y, Faction f, float height = 22f, float maxWidth = 220f, bool link = false)
        {
            if (f == null) return 0f;
            Texture2D icon = null;
            var color = Color.white;
            try
            {
                icon = f.def?.FactionIcon;
                color = f.Color;
            }
            catch (Exception)
            {
                icon = null;
            }
            if (icon == BaseContent.BadTex) icon = null;
            Text.Font = GameFont.Small;
            string name = Fit(f.Name ?? f.def?.label ?? "?", maxWidth - height - 12f);
            float w = Mathf.Min(maxWidth, height + 10f + Text.CalcSize(name).x);
            var r = new Rect(x, y, w, height);
            if (own) RoundBox(r, WithAlpha(color, 0.1f), WithAlpha(color, 0.35f), SkinMath.RadiusMedium);
            else Widgets.DrawBoxSolidWithOutline(r, WithAlpha(color, 0.1f), WithAlpha(color, 0.35f), 1);
            if (icon != null) Icon(new Rect(x + 3f, y + 2f, height - 4f, height - 4f), icon, color);
            var thing = link && !f.IsPlayer ? ThingRefs.Of(f) : ThingRef.None;
            bool over = !thing.IsNone && Mouse.IsOver(r);
            Text.Anchor = TextAnchor.MiddleLeft;
            if (!thing.IsNone) GUI.color = over ? LinkHot : Link;
            Widgets.Label(new Rect(x + height + 4f, y, w - height - 6f, height), name);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            if (!thing.IsNone)
            {
                LinkText.Underline(x + height + 4f, y + height - 4f, Mathf.Min(Text.CalcSize(name).x - 4f, w - height - 8f), over);
                if (over) Previews.Hover(thing, r);
                if (Widgets.ButtonInvisible(r, false))
                {
                    Cards.Click();
                    Cards.Open(thing);
                }
                // With previews off, the plain tooltip it always had.
                if (Previews.On) return w;
            }
            var faction = f;
            TooltipHandler.TipRegion(r, () => FactionTip(faction), f.loadID ^ 0x3F11);
            return w;
        }

        private static string FactionTip(Faction f)
        {
            try
            {
                string tip = f.Name;
                if (f.IsPlayer) return tip;
                tip += "\n" + f.PlayerRelationKind.GetLabelCap();
                if (f.def != null && !f.def.permanentEnemy) tip += " (" + f.PlayerGoodwill.ToStringWithSign() + ")";
                return tip;
            }
            catch (Exception)
            {
                return f.Name ?? "";
            }
        }
    }
}
