using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The on-screen panels', the inspect tabs' and the settings' review for looks (the player's rule since 3 December 2026,
/// "Looks matter": the game's own pictures beside what they name; docs/ui-review/hud-tabs.md, UI/UiKitHudTabs.cs, its pure
/// rules UI/UiKitHudTabsMath.cs): the vitals' food and medicine by the meal and the medicine the colony holds most of; a work
/// row's mark led by the colonist bar's own idle, break and medical rest marks or the game's draft command; the Following
/// panel's lines by a person's face, a people's icon, a place's world icon; the mood board's and the hover card's break by the
/// colonist bar's mark and bleeding by the Health tab's drop of blood; each panel by its own icon on the edit bar and in its
/// options; a picture beside each settings section's heading; the Mood tab headed by the face. Each with Rimfolk's glyph where
/// the game has no picture, nothing found while drawing, nothing new saved, no new words, the "Doing" line left as it is.
/// </summary>
public static class UiReviewHudTabsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the panels' and tabs' looks: " + what);
        }

        // ================= A work row's mark =================

        const UiKitHudTabsMath.MarkPicture None = UiKitHudTabsMath.MarkPicture.None, Idle = UiKitHudTabsMath.MarkPicture.Idle,
            Break = UiKitHudTabsMath.MarkPicture.Break, BreakAggro = UiKitHudTabsMath.MarkPicture.BreakAggro,
            Drafted = UiKitHudTabsMath.MarkPicture.Drafted, MedicalRest = UiKitHudTabsMath.MarkPicture.MedicalRest;
        UiKitHudTabsMath.MarkPicture Mark(bool inBreak = false, bool aggro = false, bool downed = false, bool medicalBed = false, bool drafted = false,
            bool idle = false, bool timeOff = false) => UiKitHudTabsMath.MarkOf(inBreak, aggro, downed, medicalBed, drafted, idle, timeOff);

        C(Mark(idle: true) == Idle && Mark(drafted: true) == Drafted && Mark(inBreak: true) == Break && Mark(inBreak: true, aggro: true) == BreakAggro,
            "idle, drafted and a break by the colonist bar's and the draft command's own pictures, a break that hurts by its own");
        C(Mark(downed: true, medicalBed: true) == MedicalRest && Mark(downed: true) == None, "down in a medical bed by its mark; down elsewhere the word alone");
        C(Mark(inBreak: true, downed: true, drafted: true, idle: true) == Break && Mark(downed: true, medicalBed: true, drafted: true, idle: true) == MedicalRest
          && Mark(drafted: true, idle: true) == Drafted, "the picture in the order the mark itself is chosen: a break, down, drafted, idle");
        C(Mark(inBreak: true, aggro: true, timeOff: true) == None && Mark(idle: true, timeOff: true) == None && Mark() == None,
            "time off under way and no mark at all keep the word alone");

        // ================= A followed thing =================

        const UiKitHudTabsMath.FollowPicture Glyph = UiKitHudTabsMath.FollowPicture.Glyph, Face = UiKitHudTabsMath.FollowPicture.Face,
            People = UiKitHudTabsMath.FollowPicture.People, Place = UiKitHudTabsMath.FollowPicture.Place;
        UiKitHudTabsMath.FollowPicture Follow(CardKind k, bool gone = false, bool pawn = false, bool people = false, bool place = false) =>
            UiKitHudTabsMath.FollowOf(k, gone, pawn, people, place);

        C(Follow(CardKind.Colonist, pawn: true) == Face && Follow(CardKind.Person, pawn: true, people: true) == Face,
            "a colonist or a person the game still has by their face");
        C(Follow(CardKind.Person, people: true) == People && Follow(CardKind.Person) == Glyph && Follow(CardKind.Colonist) == Glyph,
            "a person the game no longer has by their people's icon, else the glyph");
        C(Follow(CardKind.People, people: true) == People && Follow(CardKind.House, people: true) == People && Follow(CardKind.People) == Glyph,
            "a people or a house by the people's icon");
        C(Follow(CardKind.Place, place: true) == Place && Follow(CardKind.Place) == Glyph, "a place by its world icon, once it is found on the world");
        C(new[] { CardKind.Tie, CardKind.Event, CardKind.Letter, CardKind.None }.All(k => Follow(k, pawn: true, people: true, place: true) == Glyph),
            "a tie, a world event, a letter keep Rimfolk's glyphs");
        C(new[] { CardKind.Colonist, CardKind.Person, CardKind.People, CardKind.Place }.All(k => Follow(k, gone: true, pawn: true, people: true, place: true) == Glyph),
            "anything gone keeps its glyph");

        // ================= A vitals line's stock =================

        C(UiKitHudTabsMath.MostHeld(new List<int> { 3, 7, 7, 1 }) == 1 && UiKitHudTabsMath.MostHeld(new List<int> { 0, 0, 5 }) == 2,
            "the kind held most of, the first of equals so the picture doesn't flicker");
        C(UiKitHudTabsMath.MostHeld(null) == -1 && UiKitHudTabsMath.MostHeld(new List<int>()) == -1 && UiKitHudTabsMath.MostHeld(new List<int> { 0, 0 }) == -1
          && UiKitHudTabsMath.MostHeld(new List<int> { -2 }) == -1, "none held: the line's own fallback");
        C(UiKitHudTabsMath.StockPictureFor >= 5f && UiKitHudTabsMath.StockPictureFor <= 30f, "the stock looked at again every few seconds, not every gather");

        // ================= Sizes =================

        C(UiKitHudTabsMath.FaceScale >= 1f && UiKitHudTabsMath.FaceScale <= 1.5f, "a followed face a little larger than the glyph, as a face reads smaller");
        C(UiKitHudTabsMath.MarkIconShare > 0.5f && UiKitHudTabsMath.MarkIconShare <= 1f && UiKitHudTabsMath.MarkIconGap >= 1f && UiKitHudTabsMath.MarkIconGap <= 6f,
            "a mark's picture inside its chip, a little room after it");
        C(UiKitHudTabsMath.SectionPictureBox >= 14f && UiKitHudTabsMath.SectionPictureBox <= 20f, "a section's picture fits its heading's line (22) above the divider");

        // ================= The code =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string kit = Code("UI/UiKitHudTabs.cs"), kitMath = Code("UI/UiKitHudTabsMath.cs"), catalog = Code("UI/SettingsCatalog.cs");
        string lines = Code("Hud/HudLines.cs"), linesLook = Code("Hud/Look/HudLinesLook.cs"), vitals = Code("Hud/HudVitals.cs"), following = Code("Hud/HudFollowing.cs");
        string work = Code("Hud/HudWork.cs"), workLook = Code("Hud/Look/HudWorkLook.cs"), mood = Code("Hud/HudMood.cs"), concerns = Code("Hud/HudConcerns.cs");
        string board = Code("Hud/HudMoodBoard.cs"), boardLook = Code("Hud/Look/HudMoodBoardLook.cs"), hover = Code("Hud/HudHoverCard.cs");
        string hoverLook = Code("Hud/Look/HudHoverCardLook.cs"), options = Code("Hud/Dialog_HudPanel.cs"), manager = Code("Hud/HudManager.cs");
        string settings = Code("UI/SettingsWindow.cs"), moodTab = Code("Moods/ITab_Pawn_Mood.cs"), doing = Code("UI/NpcDoing.cs");

        // Every settings section has a deliberate picture, so a new one is not left out unseen.
        var sectionKeys = Regex.Matches(catalog, @"Section\(""(?<k>[^""]+)""\)").Cast<Match>().Select(m => m.Groups["k"].Value).Distinct().ToList();
        var hauling = Regex.Match(catalog, @"HaulingSection\s*=\s*""(?<k>[^""]+)""");
        if (hauling.Success) sectionKeys.Add(hauling.Groups["k"].Value);
        C(sectionKeys.Count >= 50, "the settings' sections read from the catalogue (" + sectionKeys.Count + ")");
        var unpictured = sectionKeys.Where(k => UiKitHudTabsMath.SectionOf(k) == UiKitHudTabsMath.SectionPicture.None).ToList();
        C(unpictured.Count == 0, "every settings section has a picture" + (unpictured.Count > 0 ? " (none for " + string.Join(", ", unpictured) + ")" : ""));
        C(UiKitHudTabsMath.SectionOf(null) == UiKitHudTabsMath.SectionPicture.None && UiKitHudTabsMath.SectionOf("CC_SetSec_SomethingNew") == UiKitHudTabsMath.SectionPicture.None,
            "an unknown section keeps its plain heading");
        C(sectionKeys.Where(k => k.StartsWith("CC_SetSec_Mod_")).All(k => UiKitHudTabsMath.SectionOf(k) == UiKitHudTabsMath.SectionPicture.Mods),
            "every other mod's section by the mods' glyph");
        var game = new[] { "CC_SetSec_Weapons", "CC_SetSec_Apparel", "CC_SetSec_Items", "CC_SetSec_TradeScreen", "CC_SetSec_BuildMenu", "CC_SetSec_Stores",
            "CC_SetSec_Hauling", "CC_SetSec_Journeys", "CC_SetSec_Wild", "CC_Settings_AilmentsHeader", "CC_SetSec_Hurts", "CC_SetSec_ColonistBar", "CC_SetSec_Peoples",
            "CC_SetSec_Neighbours" };
        C(game.All(k => UiKitHudTabsMath.GamePicture(UiKitHudTabsMath.SectionOf(k))), "the sections about a game thing by the game's own picture");
        C(sectionKeys.Except(game).All(k => !UiKitHudTabsMath.GamePicture(UiKitHudTabsMath.SectionOf(k))), "Rimfolk's own ideas by Rimfolk's glyphs");
        C(UiKitHudTabsMath.SectionOf("CC_SetSec_TradeScreen") == UiKitHudTabsMath.SectionPicture.Silver, "the trade screen by its silver");
        C(!kitMath.Contains("using RimWorld") && !kitMath.Contains("using Verse") && !kitMath.Contains("UnityEngine"), "the rules plain .NET, tested as they are");

        // The kit: the game's own pictures loaded once and softly, Rimfolk's glyph where a version lacks one.
        C(kit.Contains("\"UI/Icons/ColonistBar/Idle\"") && kit.Contains("\"UI/Icons/ColonistBar/MentalStateNonAggro\"") && kit.Contains("\"UI/Icons/ColonistBar/MentalStateAggro\"")
          && kit.Contains("\"UI/Icons/ColonistBar/MedicalRest\"") && kit.Contains("\"UI/Commands/Draft\"") && kit.Contains("t == BaseContent.BadTex ? null : t"),
            "the colonist bar's own marks and the draft command, none where a version lacks one");
        C(kit.Contains("return BreakTex ?? BreakAggroTex;") && kit.Contains("return BreakAggroTex ?? BreakTex;"), "one break mark stands in for the other");
        C(kit.Contains("GetNamedSilentFail(\"FoodMeals\")") && kit.Contains("cat.DescendantThingDefs") && kit.Contains("counter.GetCount(d)")
          && kit.Contains("UiKitHudTabsMath.MostHeld(counts)") && kit.Contains("now - at >= UiKitHudTabsMath.StockPictureFor"),
            "the meal and medicine held most of (every mod's alike, as the resource list counts them), looked at again every few seconds");
        C(kit.Contains("new UiKitRegion.Picture(tex, def.uiIconColor)") && kit.Contains("HiredUi.IconOf(def)"), "a thing by its own icon in its colour, drawn directly");
        C(kit.Contains("UiKit.Portrait(") && kit.Contains("UiKitHudTabsMath.FaceScale") && kit.Contains("UiKitRegion.Draw(HudLook.Snap(icon), picture)")
          && kit.Contains("if (!picture.Has) return false;"), "a line's lead: a face, else the game's picture, else the glyph as before");
        C(kit.Contains("sections.TryGetValue(key, out var kept)") && kit.Contains("sections[key] = (tex, c, isGame);"), "a section's picture found once");
        C(kit.Contains("tex = Fallback(pic);") && kit.Contains("CouncilLog.ErrorOnce(\"settings: a section's picture\", e)"),
            "a game picture the game lacks falls back to Rimfolk's glyph");
        C(kit.Contains("UiKitHudTabsMath.SectionPictureBox") && kit.Contains("side = game ? box : UiKit.IconDense") && kit.Contains("UiKit.Divider(x, y + 22f, lead);")
          && kit.Contains("UiKit.SectionTitle(x + lead, y,"), "the game's picture at a row's size, a glyph at the headings' size in the same room, the heading's line under both");
        C(kit.Contains("tex = DraftTex;") && kit.Contains("MeleeWeapon_LongSword"), "weapons by the game's crossed swords, a weapon's icon where the version lacks them");
        C(kit.Contains("TexButton.ShowColonistBar") && kit.Contains("MainButtonDefOf.Factions?.Icon") && kit.Contains("LetterDefOf.NeutralEvent?.Icon")
          && kit.Contains("ThingDefOf.Silver") && kit.Contains("ThingDefOf.Shelf") && kit.Contains("\"UI/Designators/Haul\"") && kit.Contains("\"UI/Commands/FormCaravan\""),
            "the colonist bar's button, the factions tab, the letter, silver, the shelf, hauling and journeys by the game's own");
        C(kit.Contains("Icons.Journal ?? Icons.Chronicle") && !kit.Contains("Gods.") && !kit.Contains("Favour") && !kit.Contains("GodLore"),
            "the gods' section by the colony's book, no god shown, no favour");
        C(!kit.Contains("Scribe") && !kit.Contains("ExposeData") && !kitMath.Contains("Scribe"), "nothing new saved");
        C(!kit.Contains("Translate(") && !kitMath.Contains("Translate("), "no new words: the pictures name what the words already say");

        // The panels' lines: a face or the game's picture in the glyph's place, in both looks; the compact tooltip made when gathered.
        C(lines.Contains("public Pawn face;") && lines.Contains("public UiKitRegion.Picture picture;"), "a line can carry a face or a picture");
        C(lines.Contains("!UiKitHudTabs.Lead(iconRect, rh, l.face, l.picture,") && linesLook.Contains("!UiKitHudTabs.Lead(iconRect, rh, l.face, l.picture,")
          && lines.Contains("&& l.icon != null)") && linesLook.Contains("&& l.icon != null)"), "both looks lead with the face or the picture, else the glyph");
        C(lines.Contains("if (st.compact)") && lines.Contains("l.compactTip = l.text +") && lines.Contains("compact ? l.compactTip ?? l.tip : l.tip")
          && !lines.Contains("compact ? l.text + (l.tip"), "the compact cell's tooltip made when gathered, in either look, not joined every frame");
        C(vitals.Contains("line.picture = mealPicture.Of(map, UiKitHudTabs.Meals, ThingDefOf.MealSimple);")
          && vitals.Contains("line.picture = medicinePicture.Of(map, ThingCategoryDefOf.Medicine, ThingDefOf.MedicineIndustrial);"),
            "food by the meal held most of, medicine by the medicine held most of");
        C(vitals.Contains("Add(PartFood, Icons.CatFood,") && vitals.Contains("Add(PartMedicine, Icons.CatHealth,") && vitals.Contains("Add(PartRaid, Icons.Raid,"),
            "the glyphs kept where the game has no picture, and as the fallback");
        C(following.Contains("Picture(line, l);") && following.Contains("UiKitHudTabsMath.FollowOf(kind, l.gone, l.pawn != null, l.faction != null, place != null)")
          && following.Contains("line.face = l.pawn;") && following.Contains("line.picture = UiKitRegion.Of(l.faction);") && following.Contains("line.picture = UiKitRegion.Of(place);")
          && following.Contains("CouncilLog.ErrorOnce(\"following panel: a thing's picture\", e)"), "a followed thing's picture picked when the panel gathers");

        // The work panel: the mark's picture picked with the row, drawn in its own colours in both looks.
        C(work.Contains("public UiKitHudTabsMath.MarkPicture markPic;") && work.Contains("row.markPic = UiKitHudTabsMath.MarkOf(inBreak, inBreak && p.InAggroMentalState, p.Downed, medicalBed, p.Drafted, row.idle, false);")
          && work.Contains("bed.Medical"), "a row's mark picture picked with the row, a medical bed known");
        C(work.Contains("var pic = UiKitHudTabs.Mark(row.markPic);") && work.Contains("UiKit.Icon(new Rect(right - ic,") && work.Contains(", pic, Color.white);"),
            "the classic look's picture before the mark's word, in its own colours");
        C(workLook.Contains("var pic = row.off == TimeOffKind.None ? UiKitHudTabs.Mark(row.markPic) : null;") && workLook.Contains("UiKitHudTabsMath.MarkIconShare")
          && workLook.Contains("HudLook.Icon(new Rect(chip.x + HudLookMath.At(3f, s),") && workLook.Contains("new Rect(chip.x + lead, chip.y, chip.width - lead, ch), mark, UiKit.Ink"),
            "Rimfolk's look: the picture at the chip's start, the word in ink after it; time off without one");
        C(work.Contains("if (Previews.Shown.IsNone) Tip(rr, row.tip);") && !work.Contains("var data = row;"), "the classic look's tooltip made with the row, no closure each frame");

        // A break by the colonist bar's mark, bleeding by the drop of blood.
        C(mood.Contains("public bool aggro;") && mood.Contains("h.aggro = h.inBreak && p.InAggroMentalState;"), "a break that hurts known when the board gathers");
        C(boardLook.Contains("var bm = UiKitHudTabs.BreakMark(h.aggro);") && boardLook.Contains("Mark(bm ?? Icons.Warning, bm != null ? Color.white : UiKit.Danger, h.breakTip);")
          && board.Contains("var bm = UiKitHudTabs.BreakMark(h.aggro);") && board.Contains("Mark(bm ?? Icons.Warning, bm != null ? Color.white : UiKit.Bad,"),
            "the mood board's break by the colonist bar's mark in both looks, the warning glyph without it");
        C(concerns.Contains("public bool own;") && concerns.Contains("new HudConcern(score, text, game ?? glyph) { own = game != null }")
          && concerns.Contains("public Color IconColor(Color line) => own ? Color.white : line;"), "a concern with one of the game's pictures drawn in its own colours");
        C(concerns.Contains("HudConcern.Pictured(HudRank.Bleeding(hours), text, UiKitHudTabs.Bleeding, Icons.CatHealth)")
          && concerns.Contains("HudConcern.Pictured(h.risk, moodText, UiKitHudTabs.BreakMark(h.aggro), Icons.Warning)"), "bleeding by the drop of blood, a break by its mark");
        C(hover.Contains("con.IconColor(color)") && hoverLook.Contains("con.icon != null ? con.IconColor(color) : color"), "the hover card draws them in their own colours in both looks");

        // Each panel by its own icon: its options and the edit bar.
        C(options.Contains("protected override Texture2D FrameIcon => HudIcons.For(id) ?? Icons.Pin;"), "a panel's options by the panel's own icon");
        C(manager.Contains("var icon = HudIcons.For(id);") && manager.Contains("UiKit.Icon(new Rect(x, y + 4f, 16f, 16f), icon, on ? UiKit.Gold : UiKit.Faint);")
          && manager.Contains("Text.CalcSize(label).x + 32f + iw"), "the edit bar's switches each by the panel's icon, gold when on, the width made room for it");

        // The settings: each section's heading through the kit; the search's headings as before.
        C(settings.Contains("SectionHeader(0f, y, view.width, SectionLabel(section), SectionNoteKey(section), null, y == 0f, null, section);")
          && settings.Contains("UiKitHudTabs.SectionTitle(x, y + top, width, text, pictureOf, right)") && settings.Contains("PageIcon(e.page), y == 0f, \"CC_SetUI_GoToPage\".Translate());"),
            "a page's sections by their pictures; the search's headings by their page's glyph as before");

        // The Mood tab headed by the face.
        C(moodTab.Contains("UiKit.Portrait(new Rect(rect.x, rect.y + 1f, HeadFace, HeadFace), p, MoodView.ColorFor(mood.now - mood.minor));")
          && !moodTab.Contains("UiKit.Icon(new Rect(rect.x, rect.y + 4f, 22f, 22f), Icons.Moods"), "the Mood tab headed by their face, ringed in the colour of their mood");

        // Left as it is: the "Doing" line, matched to RimHUD's Activity line.
        C(!doing.Contains("UiKitHudTabs"), "the Doing line left as it is");
        return n;
    }
}
