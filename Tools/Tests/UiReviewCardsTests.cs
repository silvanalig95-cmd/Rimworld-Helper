using System;
using System.Collections.Generic;
using System.IO;
using ColonyCouncil;

/// <summary>
/// The cards' review for looks (the player's rule since 3 December 2026, "Looks matter": the game's own pictures beside what
/// they name; docs/ui-review/cards.md, UI/UiKitCards2.cs, its pure rules UI/UiKitCards2Math.cs): an event card's answer
/// lines with the game's picture of what they name (silver, the goods, the people) or the face of the one person they are
/// about; its "See also" links by the picture of what they open; a card's chips by the picture of what they lead to; the
/// letters read again with the one they are with at the head and each sheet by its writer's face; the letter window with
/// their people, the writer and the rider by their faces and the help by the game's pictures; the item and weapon cards'
/// colonist by their face; the Almanac's expansion parts by the game's own icons; the portrait's distance as bars and its
/// rules as pills. Each keeps its look from before where the game has no picture, nothing new saved, no address or Almanac
/// keyword moved, the gods' card showing nothing more.
/// </summary>
public static class UiReviewCardsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the cards' looks: " + what);
        }

        // ================= Which picture an answer's line takes =================

        var names = new List<string> { "Mara", "Tam", "Ana" };
        C(UiKitCards2Math.PictureFor(HintTopic.Silver, null, "everyone (10)", names, out int who) == RowPicture.Silver && who == -1,
            "silver by silver's own icon, whoever it touches");
        C(UiKitCards2Math.PictureFor(HintTopic.Goods, "wood", null, names, out who) == RowPicture.Thing && who == -1, "goods by the thing's own icon");
        C(UiKitCards2Math.PictureFor(HintTopic.Goods, " ", "Mara", names, out who) == RowPicture.None && who == -1, "goods with no name kept: no picture, not even the person's");
        C(UiKitCards2Math.PictureFor(HintTopic.Goodwill, "the Kiln Guild", null, names, out who) == RowPicture.People, "goodwill by the people's icon");
        C(UiKitCards2Math.PictureFor(HintTopic.Goodwill, null, null, names, out _) == RowPicture.None, "goodwill with no people named: no picture");
        C(UiKitCards2Math.PictureFor(HintTopic.Mood, "Grateful", "Tam", names, out who) == RowPicture.Person && who == 1, "a mood for one person by their face");
        C(UiKitCards2Math.PictureFor(HintTopic.Trust, null, " Ana ", names, out who) == RowPicture.Person && who == 2, "a name with spaces round it is still theirs");
        C(UiKitCards2Math.PictureFor(HintTopic.Mood, null, "Mara and Tam", names, out who) == RowPicture.None && who == -1
          && UiKitCards2Math.PictureFor(HintTopic.Mood, null, "everyone (10)", names, out who) == RowPicture.None,
            "a line about several people or everyone has no face");
        C(UiKitCards2Math.PictureFor(HintTopic.Opinion, null, "mara", names, out who) == RowPicture.None, "names compared as they are written");
        C(UiKitCards2Math.PictureFor(HintTopic.Skill, null, "Bea", names, out who) == RowPicture.None && who == -1, "someone not among the letter's people has no face");
        C(UiKitCards2Math.PictureFor(HintTopic.Mood, null, "Mara", new List<string> { "Mara", "Tam", "Mara" }, out who) == RowPicture.None && who == -1,
            "two of the same name: neither face, the words say who");
        C(UiKitCards2Math.PictureFor(HintTopic.None, null, "Mara", null, out who) == RowPicture.None
          && UiKitCards2Math.PictureFor(HintTopic.None, null, null, names, out who) == RowPicture.None
          && UiKitCards2Math.PictureFor(HintTopic.Play, null, "Mara", new List<string> { null, "Mara" }, out who) == RowPicture.Person && who == 1,
            "no names or no one named, no face; a person missing from the list is passed over");

        // ================= Where the lines' words start =================

        float plain = UiKitCards2Math.RowIndent(false), pictured = UiKitCards2Math.RowIndent(true);
        C(Math.Abs(plain - 12f) < 0.01f, "a card with no pictures keeps its words where they were (12 in from the dot)");
        C(pictured >= UiKitCards2Math.RowDot + UiKitCards2Math.RowPictureSide + 2f * UiKitCards2Math.RowGap && pictured < 40f,
            "with pictures the words start after the dot and the picture, and not far after");
        C(UiKitCards2Math.RowPictureSide >= 14f && UiKitCards2Math.RowPictureSide <= 18f, "a line's picture about the height of its tiny words");
        C(UiKitCards2Math.HeadingFace >= 20f && UiKitCards2Math.SheetFace >= 16f && UiKitCards2Math.LetterHeadFace >= 40f,
            "faces large enough to tell: by a heading, on a sheet, at the head of the letters");

        // ================= The Almanac's parts and the portrait's distance =================

        C(UiKitCards2Math.ExpansionOf("Royalty") == "Royalty" && UiKitCards2Math.ExpansionOf("Ideology") == "Ideology" && UiKitCards2Math.ExpansionOf("Biotech") == "Biotech"
          && UiKitCards2Math.ExpansionOf("Anomaly") == "Anomaly" && UiKitCards2Math.ExpansionOf("Odyssey") == "Odyssey", "the five expansion parts by the expansions' own names");
        C(UiKitCards2Math.ExpansionOf("Basics") == null && UiKitCards2Math.ExpansionOf("Mods") == null && UiKitCards2Math.ExpansionOf("Food") == null
          && UiKitCards2Math.ExpansionOf(null) == null, "Rimfolk's own parts keep Rimfolk's glyphs");
        C(Math.Abs(UiKitCards2Math.CostShare(2f, 4f) - 0.5f) < 0.001f && UiKitCards2Math.CostShare(4f, 4f) == 1f && UiKitCards2Math.CostShare(5f, 4f) == 1f,
            "a part of the distance as its share of the largest, never past the whole");
        C(UiKitCards2Math.CostShare(0f, 4f) == 0f && UiKitCards2Math.CostShare(3f, 0f) == 0f && UiKitCards2Math.CostShare(-1f, 4f) == 0f,
            "nothing for no distance, nor when every part is nothing");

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
        string kit = Code("UI/UiKitCards2.cs"), kitMath = Code("UI/UiKitCards2Math.cs");
        string cardModel = Code("UI/EventCards/EventCardModel.cs"), cardWindow = Code("UI/EventCards/EventCardWindow.cs");
        string model = Code("UI/Cards/CardModel.cs"), view = Code("UI/Cards/CardView.cs"), previews = Code("UI/Cards/Previews.cs");
        string read = Code("Letters/LetterReadWindow.cs"), dialog = Code("World/NeighboursPanel.cs"), letters = Code("World/NeighbourLetters.cs");
        string item = Code("UI/ItemCardWindow.cs"), weapon = Code("Weapons/WeaponCardWindow.cs"), almanac = Code("Almanac/AlmanacPanel.cs");
        string about = Code("UI/Faces/PortraitAboutWindow.cs"), god = Code("Gods/Presence/GodCard.cs"), colonist = Code("UI/ColonistCard/ColonistCardWindow.cs");

        // The kit: the game's own pictures, found when a card is built, the look from before where there is none.
        C(kit.Contains("UiKitRegion.Of(ThingDefOf.Silver)") && kit.Contains("UiKitRegion.Of(UiKitRegion.ThingByLabel(about))") && kit.Contains("UiKitRegion.Of(PeopleNamed(about))"),
            "a line's picture: silver's own icon, the goods' by their name, the people's by theirs");
        C(kit.Contains("!f.Hidden && !f.IsPlayer && string.Equals(f.Name, n, StringComparison.Ordinal)"), "a people found by its whole name, never a hidden one or the colony's own");
        C(kit.Contains("UiKit.Portrait(r, face, UiKit.WithAlpha(ring, 0.9f), alpha)") && kit.Contains("UiKitRegion.Draw(r, pic, alpha)") && kit.Contains("can ? 1f : 0.45f"),
            "a face ringed in its line's colour, else the game's picture, faded where the answer can't be chosen");
        C(kit.Contains("UiKitRegion.Of(h.thing.def)") && kit.Contains("h.def is ThingDef td") && kit.Contains("UiKitRegion.Of(h.faction)")
          && kit.Contains("UiKitRegion.Of(h.worldObject)") && kit.Contains("new UiKitRegion.Picture(h.ideo.Icon, h.ideo.Color)") && kit.Contains("Widgets.CanDrawIconFor(def)"),
            "a link by the picture of what it opens: a thing, a people, a place, a faith, or any def the game draws");
        C(kit.Contains("ThingRefs.Pawn(r)") && kit.Contains("ThingRefs.WorldObject(r)") && kit.Contains("ThingRefs.Faction(r)") && kit.Contains("ThingRefs.Notable(r)?.faction"),
            "a chip's picture: a person's face (their people's icon when only their name is known), a place's world icon, a people's icon");
        C(kit.Contains("UiKit.ThingChipWidth(label, maxWidth)") && kit.Contains("Previews.Hover(thing, r)") && kit.Contains("Cards.Open(thing)")
          && kit.Contains("LinkText.Underline(") && kit.Contains("else UiKit.Picture(picRect, pawn, faction, icon, UiKit.Faint)"),
            "the chip measured, linked, previewed and opened as the kit's own, its old picture where none is found");
        C(kit.Contains("UiKit.RoundBox(r, over ? UiKit.RaisedHover : UiKit.Raised") && kit.Contains("Widgets.DrawBoxSolidWithOutline(r, over ? UiKit.CardHover : UiKit.CardFill"),
            "the chip in Rimfolk's own look and in the game's");
        C(kit.Contains("if (who == null || who.Discarded) return UiKit.SectionTitle(x, y, w, title);") && kit.Contains("UiKit.Portrait(face, who, UiKit.TrustRing(who))")
          && kit.Contains("UiKit.Divider(x, y + 22f, off)"), "a heading with the colonist's face, its line under the face too, the plain heading without one");
        C(kit.Contains("new FloatMenuOption(label, pick, p, Color.white)") && kit.Contains("p == null ? new FloatMenuOption(label, pick)"),
            "a colonist in a menu by their portrait, as the game's own menus show people");
        C(kit.Contains("DefDatabase<ExpansionDef>.GetNamedSilentFail(name)") && kit.Contains("ContentFinder<Texture2D>.Get(def.iconPath, false)")
          && kit.Contains("expansionIcons[c] = tex;") && kit.Contains("UiKit.Icon(r, Icons.For(c), tint)"),
            "an expansion's own icon loaded softly and found once, Rimfolk's glyph where the game has none");
        C(!kit.Contains("Translate(") && !kit.Contains("ExposeData") && !kit.Contains("Scribe_"), "the kit has no words of its own and saves nothing");
        C(!kitMath.Contains("using Verse") && !kitMath.Contains("using UnityEngine") && !kitMath.Contains("using RimWorld"), "the rules are plain .NET");

        // The event card: its answer lines and its links with their pictures, found when it opens.
        C(cardModel.Contains("row.kind = UiKitCards2Math.PictureFor(l.topic, l.about, l.who, names, out int person)") && cardModel.Contains("row.face = people[person].pawn")
          && cardModel.Contains("row.pic = UiKitCards2.PictureOf(row.kind, l.about)"), "each cost or risk line's picture found when the card is built");
        C(cardModel.Contains("c.rows.Add(Row(l, t, -1, false))") && cardModel.Contains("c.rows.Add(Row(l, t, l.Sign, true))")
          && cardModel.Contains("c.rows.Add(new EventCardRow { text = head, risk = true })"), "costs and the gamble's lines take pictures; the gamble's own line keeps its dot");
        C(cardModel.Contains("c.indent = UiKitCards2Math.RowIndent(pictured)") && cardModel.Contains("foreach (var p in people) names.Add(p.pawn?.LabelShort);"),
            "the words of a card's lines start together, the names of its people kept for the faces");
        C(cardModel.Contains("c.linkPic = UiKitCards2.LinkPicture(o.hyperlink)") && cardModel.Contains("c.linkDefIcon = !c.linkPic.Has && UiKitCards2.DefHasIcon(c.linkDef)"),
            "a link's picture found when the card is built");
        C(cardWindow.Contains("UiKitCards2.LinePicture(") && cardWindow.Contains("UiKit.DiscFill(new Rect(x + 1f, y + 5f, UiKitCards2Math.RowDot, UiKitCards2Math.RowDot)")
          && cardWindow.Contains("float tx = x + a.indent, tw = inner - a.indent;"), "a line drawn with its dot, then its picture, then its words");
        C(cardWindow.Contains("foreach (var r in a.rows) h += RowHeight(r, inner - a.indent) + 1f;") && cardWindow.Contains("Mathf.Max(h, UiKitCards2Math.RowPictureSide + 1f)"),
            "a card measured as it is drawn: each line at least its picture's height");
        C(cardWindow.Contains("if (l.linkPic.Has) UiKitRegion.Draw(ir, l.linkPic);") && cardWindow.Contains("else if (l.linkDefIcon) Widgets.DefIcon(ir, l.linkDef);")
          && cardWindow.Contains("else UiKit.Icon(ir, TexButton.Info, UiKit.Faint);"), "a link by its picture, a def by the game's drawing, else the info mark");
        C(!cardWindow.Contains("CalcHeight(r.text, inner - 12f)") && !cardWindow.Contains("UiKitCards2.PictureOf(") && !cardWindow.Contains("UiKitCards2.LinkPicture("),
            "nothing found while drawing");

        // The cards: chips by the picture of what they lead to.
        C(model.Contains("if (f == null && icon == null) c.pic = UiKitCards2.ChipPicture(r, out c.pawn);"), "a chip's picture found when the card is built, unless one was given");
        C(view.Contains("UiKitCards2.PictureChip(cx, cy, c.thing, c.text, c.pawn, c.faction, c.icon, c.pic, w)") && view.Contains("UiKit.StateChip(cx, cy, c.text, c.color, w, c.tip)"),
            "the head's chips drawn with their pictures, states as before");
        C(previews.Contains("hintWord ??= \"CC_Card_PreviewHint\".Translate().Resolve()") && !previews.Contains("\"CC_Card_PreviewHint\".Translate(), UiKit.Dim"),
            "a preview's hint translated once, not each frame");

        // Letters read again: the one they are with, each sheet by its writer's face.
        C(read.Contains("headFace = with.pawn;") && read.Contains("headRing = NotableBook.RegardColor(op);") && read.Contains("headName = NotableBook.Called(with);"),
            "the head made once: their face ringed by their regard, who they are");
        C(read.Contains("UiKit.FactionChip(cx, cy, headPeople") && read.Contains("UiKit.StateChip(cx, cy, headRegard, headRing"), "their people by its icon, their regard in its colour");
        C(read.Contains("Previews.Hover(thing, face)") && read.Contains("Cards.Open(thing)"), "their face previews and opens their card");
        C(read.Contains("sheet.face = p.ours ? Writer(p.who, ourWriter) : with?.pawn;") && read.Contains("PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists")
          && read.Contains("NeighbourLetters.Get(x.letterId)?.writer"), "each sheet's writer found once: the letter's own writer, else the colonist of that name, theirs the one written to");
        C(read.Contains("UiKit.Portrait(new Rect(hx, y, fs, fs), s.face") && read.Contains("y += faced ? 24f : 20f;"), "a sheet's head by its writer's face, as before without one");
        C(read.Contains("LetterPaper.Draw(sheet, s.pages[s.page], textH)"), "the letters still on their paper");

        // The letter window: their people, the writer and the rider by their faces, the help by the game's pictures.
        C(dialog.Contains("UiKit.FactionChip(rx, y + 24f, people, 20f,") && dialog.Contains("!to.faction.Hidden"), "whom by their people's icon in its colour beside their regard");
        C(dialog.Contains("UiKit.Portrait(new Rect(wx, y + 1f, 24f, 24f), writer, UiKit.TrustRing(writer))")
          && dialog.Contains("UiKitCards2.PawnOption(WriterLabel(p), () => writer = p, p)"), "who writes by their face, and each to choose from by theirs");
        C(dialog.Contains("UiKit.Portrait(new Rect(rdx, y, 24f, 24f), rider, UiKit.TrustRing(rider))") && dialog.Contains("UiKitCards2.PawnOption(p.LabelShort, () => rider = p, p)"),
            "the colony's rider by their face, and each to choose from");
        C(dialog.Contains("UiKitCards2.PawnOption(NotableBook.Called(m), () => Pick(m), m.pawn)"), "the others of the town by their faces");
        C(dialog.Contains("helpMedicine = UiKitRegion.Of(NeighbourLetters.HelpLook(\"medicine\", to.faction, map));") && dialog.Contains("UiKitRegion.Draw(new Rect(inRect.x + 124f, y + 3f, 18f, 18f), helpMedicine);")
          && dialog.Contains("float hx = helpMedicine.Has ? 22f : 0f"), "the help by the game's pictures of medicine and food, found twice a second, the words where they were without one");
        C(letters.Contains("public static ThingDef HelpLook(string help, Faction f, Map map)") && letters.Contains("var age = MedicineAge(f, map);")
          && letters.Contains("ThingRoles.Fallback(ThingRole.Medicine, MedicineAge(f, map))") && letters.Contains("ThingRoles.Pick(ThingRole.Medicine, age)"),
            "the medicine's picture of the age they send it in, by the same rule as what they send, which still picks from every mod's things");

        // The item and weapon cards: the colonist they speak for by their face.
        C(item.Contains("UiKitCards2.FaceHeading(0f, y, w - 150f, who, title)") && item.Contains("UiKitCards2.PawnOption(p.LabelShortCap, () => Choose(pick), p)"),
            "the item card's colonist by their face, and each to choose from by theirs");
        C(weapon.Contains("UiKitCards2.FaceHeading(0f, y, w - 150f, who, head)") && weapon.Contains("UiKitCards2.PawnOption(p.LabelShortCap, () => Choose(pick), p)"),
            "the weapon card's the same");

        // The Almanac: the expansion parts by the game's own icons, everywhere a part's icon shows.
        C(almanac.Contains("UiKitCards2.AlmanacIcon(ir, cat.Value, active ? UiKit.Gold : Faint, active)") && almanac.Contains("UiKitCards2.AlmanacIcon(ir, selected.category, UiKit.Gold, true)")
          && almanac.Contains("UiKitCards2.AlmanacIcon(new Rect(6f, y + 5f, 14f, 14f), a.category") && almanac.Contains("UiKitCards2.AlmanacIcon(new Rect(0f, y + 2f, icon, icon), a.category"),
            "the list of parts, the folded strip, the list of pages and a page's head");
        C(!almanac.Contains("Icons.For(a.category)") && !almanac.Contains("Icons.For(c))") && almanac.Contains("UiKit.Icon(ir, Icons.Almanac,"), "no part's glyph left behind; \"All\" keeps the Almanac's");

        // The portrait's About window: the distance's parts as bars, the rules as pills.
        C(about.Contains("UiKit.Bar(new Rect(lw + 6f, y + 8f,") && about.Contains("UiKitCards2Math.CostShare(cost, most)") && about.Contains("\"CC_PortraitAbout_CostTotal\", p.Total, -1f, true"),
            "each part of the distance as a bar against the largest; the sum as its number");
        C(about.Contains("UiKit.Pill(w - pw, y + 2f, word, met ? UiKit.Good : UiKit.Bad"), "each rule met or not as a pill in its colour");
        C(about.Contains("cost.ToString(\"0.00\", CultureInfo.InvariantCulture)"), "the exact numbers kept beside the bars");

        // The gods' card: its words made once, and nothing more shown (the gods are unseen).
        C(god.Contains("string text = words ??= letter.Text.Resolve();"), "the god's card's words made once, not each frame");
        C(!god.Contains("UiKitCards2") && !god.Contains("Favour") && !god.Contains("Bar(") && !god.Contains("Meter("), "the god's card shows nothing more: no favour, no bar, no number");

        // Kept as they were.
        C(!colonist.Contains("UiKitCards2"), "the colonist card kept as it was");

        // No new words, nothing saved.
        C(!File.Exists(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_Cards.xml")) || File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_Cards.xml")).Contains("CC_UiCards_"),
            "the review's words, if any, in their own file");
        C(!cardModel.Contains("Scribe_") && !model.Contains("Scribe_") && !read.Contains("Scribe_"), "nothing new saved");
        return n;
    }
}
