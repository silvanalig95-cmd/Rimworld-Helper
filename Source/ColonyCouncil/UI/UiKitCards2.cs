using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The cards' drawing helpers from their review for looks (the player's rule since 3 December 2026, "Looks matter": the
    /// game's own pictures beside what they name; docs/ui-review/cards.md). The picture before a line of what an event card's
    /// answer costs or risks (silver by its own icon, goods by theirs, a people by its icon in its colour, the one person it
    /// names by their portrait), a link's picture ("See also": the thing, the people, the place, the faith by their own), a
    /// card's chip with the picture of what it leads to (a person's portrait, a town's world icon in its colour, a people's
    /// icon), a heading with the face of the colonist an item card speaks for, a colonist offered in a menu by their portrait,
    /// and an Almanac part about one of the game's expansions by that expansion's own icon. Pictures are found when a card
    /// is built (once when it opens, or once a second), never while drawing; a line or a chip with no picture keeps its look
    /// from before. The rules are UiKitCards2Math's.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class UiKitCards2
    {
        // ================= An answer's line on the event card =================

        /// <summary>The picture of a line of what an answer does, found once when the card is built (UiKitCards2Math.PictureFor says which).</summary>
        public static UiKitRegion.Picture PictureOf(RowPicture kind, string about)
        {
            try
            {
                switch (kind)
                {
                    case RowPicture.Silver: return UiKitRegion.Of(ThingDefOf.Silver);
                    case RowPicture.Thing: return UiKitRegion.Of(UiKitRegion.ThingByLabel(about));
                    case RowPicture.People: return UiKitRegion.Of(PeopleNamed(about));
                    default: return UiKitRegion.None;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("cards: a line's picture", e);
                return UiKitRegion.None;
            }
        }

        /// <summary>The people of that name the colony knows (not a hidden one), or null.</summary>
        public static Faction PeopleNamed(string name)
        {
            if (name.NullOrEmpty()) return null;
            var all = Find.FactionManager?.AllFactionsListForReading;
            if (all == null) return null;
            string n = name.Trim();
            foreach (var f in all)
                if (f != null && !f.Hidden && !f.IsPlayer && string.Equals(f.Name, n, StringComparison.Ordinal))
                    return f;
            return null;
        }

        /// <summary>
        /// The picture before a line: the person's portrait ringed in the line's colour, else the game's picture in its own
        /// colours; faded where the answer can't be chosen now.
        /// </summary>
        public static void LinePicture(Rect r, Pawn face, UiKitRegion.Picture pic, Color ring, bool can)
        {
            float alpha = can ? 1f : 0.45f;
            if (face != null && !face.Discarded) UiKit.Portrait(r, face, UiKit.WithAlpha(ring, 0.9f), alpha);
            else if (pic.Has) UiKitRegion.Draw(r, pic, alpha);
        }

        // ================= A letter's links =================

        /// <summary>
        /// A link's picture ("See also" on the event card): the thing it opens by the game's own icon, the people by its icon in
        /// its colour, the place by its world icon, the faith by its icon in its colour. None for a def that is no thing, a
        /// quest or a title: the card draws a def the game has an icon for by the game's own drawing, the rest with the info mark.
        /// </summary>
        public static UiKitRegion.Picture LinkPicture(Dialog_InfoCard.Hyperlink h)
        {
            try
            {
                if (h.thing != null && !h.thing.Destroyed) return UiKitRegion.Of(h.thing.def);
                if (h.def is ThingDef td) return UiKitRegion.Of(td);
                if (h.faction != null) return UiKitRegion.Of(h.faction);
                if (h.worldObject != null && !h.worldObject.Destroyed) return UiKitRegion.Of(h.worldObject);
                if (h.ideo != null) return new UiKitRegion.Picture(h.ideo.Icon, h.ideo.Color);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("cards: a link's picture", e);
            }
            return UiKitRegion.None;
        }

        /// <summary>Whether the game draws an icon for a link's def that is no thing (a gene, a xenotype, an ability...), worked out once.</summary>
        public static bool DefHasIcon(Def def)
        {
            if (def == null || def is ThingDef) return false;
            try
            {
                return Widgets.CanDrawIconFor(def);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ================= A card's chip with its picture =================

        /// <summary>
        /// The picture of what a card's chip leads to, found when the card is built: a person by their portrait (<paramref
        /// name="pawn"/>), else known only by name by their people's icon; a town, a colony or a camp by its world icon in its
        /// colour; a people by its icon in its colour.
        /// </summary>
        public static UiKitRegion.Picture ChipPicture(ThingRef r, out Pawn pawn)
        {
            pawn = null;
            try
            {
                if (r.IsNone) return UiKitRegion.None;
                if (r.kind == ThingKind.Person)
                {
                    var p = ThingRefs.Pawn(r);
                    if (p != null && !p.Discarded)
                    {
                        pawn = p;
                        return UiKitRegion.None;
                    }
                    var f = ThingRefs.Notable(r)?.faction ?? WorldLedger.Person(r.ToRef())?.people;
                    return f != null && !f.IsPlayer && !f.Hidden ? UiKitRegion.Of(f) : UiKitRegion.None;
                }
                var wo = ThingRefs.WorldObject(r);
                if (wo != null) return UiKitRegion.Of(wo);
                var people = ThingRefs.Faction(r);
                if (people != null) return UiKitRegion.Of(people);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("cards: a chip's picture", e);
            }
            return UiKitRegion.None;
        }

        /// <summary>
        /// A thing's chip on a card's head, as UiKit.ThingChip draws it (its frame, its name as a link, a preview after a pause
        /// and its card on a click), with the picture of what it leads to: a portrait, else the game's picture in its own
        /// colours, else the people's icon or the glyph as before. Returns the width used.
        /// </summary>
        public static float PictureChip(float x, float y, ThingRef thing, string label, Pawn pawn, Faction faction, Texture2D icon, UiKitRegion.Picture pic,
            float maxWidth = 240f)
        {
            if (label.NullOrEmpty()) return 0f;
            float h = UiKit.ChipHeight;
            float w = UiKit.ThingChipWidth(label, maxWidth);
            var r = new Rect(x, y, w, h);
            bool over = Mouse.IsOver(r);
            if (UiKit.OwnLook) UiKit.RoundBox(r, over ? UiKit.RaisedHover : UiKit.Raised, over ? UiKit.EdgeStrong : UiKit.Edge, SkinMath.RadiusCard);
            else Widgets.DrawBoxSolidWithOutline(r, over ? UiKit.CardHover : UiKit.CardFill, UiKit.CardBorder, 1);
            var picRect = new Rect(x + 2f, y + 2f, h - 4f, h - 4f);
            if (pawn == null && pic.Has) UiKitRegion.Draw(picRect.ContractedBy(1f), pic);
            else UiKit.Picture(picRect, pawn, faction, icon, UiKit.Faint);
            var tr = new Rect(x + h + 2f, y, w - h - 6f, h);
            var old = Text.Font;
            Text.Font = GameFont.Tiny;
            string s = UiKit.Fit(label, tr.width);
            float tw = Text.CalcSize(s).x;
            Text.Font = old;
            UiKit.LabelFit(tr, s, over ? UiKit.LinkHot : UiKit.Link, GameFont.Tiny);
            if (thing.IsNone) return w;
            LinkText.Underline(tr.x, y + h - 4f, Mathf.Min(tw - 4f, tr.width), over);
            if (over) Previews.Hover(thing, r);
            if (Widgets.ButtonInvisible(r, false))
            {
                Cards.Click();
                Cards.Open(thing);
            }
            return w;
        }

        // ================= Who a card speaks for =================

        /// <summary>
        /// A section's heading with the face of the colonist it speaks for before its words ("For Mara": the item and weapon
        /// cards), the heading's line running under the face too; the face's tooltip names them. Without a colonist, the plain
        /// heading. Returns the heading's height.
        /// </summary>
        public static float FaceHeading(float x, float y, float w, Pawn who, string title)
        {
            if (who == null || who.Discarded) return UiKit.SectionTitle(x, y, w, title);
            float s = UiKitCards2Math.HeadingFace - 4f;
            var face = new Rect(x, y + 1f, s, s);
            UiKit.Portrait(face, who, UiKit.TrustRing(who));
            TooltipHandler.TipRegion(face, who.LabelShortCap);
            float off = s + 6f;
            UiKit.Divider(x, y + 22f, off);
            return UiKit.SectionTitle(x + off, y, Mathf.Max(0f, w - off), title);
        }

        /// <summary>A colonist offered in a menu by their portrait beside their name, as the game's own menus show people.</summary>
        public static FloatMenuOption PawnOption(string label, Action pick, Pawn p) =>
            p == null ? new FloatMenuOption(label, pick) : new FloatMenuOption(label, pick, p, Color.white);

        // ================= The Almanac's parts =================

        private static readonly Dictionary<AlmanacCategory, Texture2D> expansionIcons = new Dictionary<AlmanacCategory, Texture2D>();

        /// <summary>
        /// The game's own icon of the expansion an Almanac part is about (Royalty, Ideology, Biotech, Anomaly, Odyssey), found
        /// once and loaded softly; null for Rimfolk's own parts, or where the game has none, and the part keeps Rimfolk's glyph.
        /// </summary>
        public static Texture2D ExpansionIcon(AlmanacCategory c)
        {
            if (expansionIcons.TryGetValue(c, out var tex)) return tex;
            tex = null;
            try
            {
                string name = UiKitCards2Math.ExpansionOf(c.ToString());
                var def = name != null ? DefDatabase<ExpansionDef>.GetNamedSilentFail(name) : null;
                if (def != null && !def.iconPath.NullOrEmpty()) tex = ContentFinder<Texture2D>.Get(def.iconPath, false);
                if (tex == BaseContent.BadTex) tex = null;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the Almanac: an expansion's icon", e);
                tex = null;
            }
            expansionIcons[c] = tex;
            return tex;
        }

        /// <summary>
        /// An Almanac part's icon in a square: the game's expansion icon in its own colours (quieter while the part isn't
        /// chosen), else Rimfolk's glyph tinted as before.
        /// </summary>
        public static void AlmanacIcon(Rect r, AlmanacCategory c, Color tint, bool lit)
        {
            var game = ExpansionIcon(c);
            if (game == null)
            {
                UiKit.Icon(r, Icons.For(c), tint);
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            GUI.color = lit ? Color.white : UiKit.WithAlpha(Color.white, 0.7f);
            GUI.DrawTexture(r, game, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }
    }
}
