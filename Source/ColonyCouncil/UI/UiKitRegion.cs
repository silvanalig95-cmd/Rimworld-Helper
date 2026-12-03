using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The region window's drawing helpers from its review for looks (the player's rule since 3 December 2026, "Looks
    /// matter": the game's own pictures beside what they name). A picture of the game's, drawn in its own colours: a
    /// thing's icon (silver, wood, medicine, a crop, a solar panel, any mod's thing alike), a people's icon in its colour, a
    /// town's or a caravan's world icon in its people's colour. What a world event changed as a chip with that picture and
    /// its signed amount in the colour of up or down ("+100" wood, "-40" silver, "+1" goodwill with a people by its icon,
    /// "+6" prosperity at a town by its world icon); a pill with a picture beside its colour's dot (the weather's chips that
    /// name the colony's panels, turbines and crop). Each label's picture is found once and kept (UiKitRegionMath.CacheMost);
    /// drawing makes nothing new. A label nobody can tell a picture for keeps the kit's own pill.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class UiKitRegion
    {
        // ================= A picture of the game's =================

        /// <summary>A picture of the game's: a thing's def (drawn by the game's own icon drawing), or a texture in its tint.</summary>
        public readonly struct Picture
        {
            public readonly Texture2D tex;
            public readonly Color tint;
            public readonly ThingDef def;

            public Picture(Texture2D tex, Color tint, ThingDef def = null)
            {
                this.tex = tex == BaseContent.BadTex ? null : tex;
                this.tint = tint;
                this.def = def;
            }

            public bool Has => tex != null || def != null;
        }

        public static readonly Picture None = default;

        /// <summary>A thing's own icon (any mod's thing alike), or none when the game has nothing to draw for it.</summary>
        public static Picture Of(ThingDef def)
        {
            if (def == null) return None;
            try
            {
                return Widgets.CanDrawIconFor(def) ? new Picture(HiredUi.IconOf(def), Color.white, def) : None;
            }
            catch (Exception)
            {
                return None;
            }
        }

        /// <summary>A people's icon in its colour.</summary>
        public static Picture Of(Faction f)
        {
            if (f == null) return None;
            try
            {
                return new Picture(f.def?.FactionIcon, f.Color);
            }
            catch (Exception)
            {
                return None;
            }
        }

        /// <summary>A town's, a caravan's or a camp's world icon, in its colour on the game's world map.</summary>
        public static Picture Of(WorldObject o)
        {
            if (o == null) return None;
            try
            {
                return new Picture(o.ExpandingIcon, o.ExpandingIconColor);
            }
            catch (Exception)
            {
                return None;
            }
        }

        /// <summary>Draws a picture in a square: a thing by the game's own icon drawing, anything else in its tint.</summary>
        public static void Draw(Rect r, Picture p, float alpha = 1f)
        {
            if (!p.Has || Event.current.type != EventType.Repaint) return;
            try
            {
                if (p.def != null)
                {
                    GUI.color = UiKit.WithAlpha(Color.white, alpha);
                    Widgets.DefIcon(r, p.def);
                }
                else
                {
                    GUI.color = UiKit.WithAlpha(p.tint, p.tint.a * alpha);
                    GUI.DrawTexture(r, p.tex, ScaleMode.ScaleToFit);
                }
            }
            catch (Exception)
            {
                // A modded thing with a graphic the game can't draw small: nothing, the words say it.
            }
            finally
            {
                GUI.color = Color.white;
            }
        }

        // ================= Things by their labels =================

        private static Dictionary<string, ThingDef> byLabel;

        /// <summary>
        /// A thing by its label in the player's language ("wood", "herbal medicine"), as the world events keep what the colony
        /// gave and got; the stores' kinds of things first, silver as itself. Made once, from every def of the player's mods.
        /// </summary>
        public static ThingDef ThingByLabel(string label)
        {
            if (label.NullOrEmpty()) return null;
            if (byLabel == null)
            {
                byLabel = new Dictionary<string, ThingDef>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    if (ThingDefOf.Silver?.label != null) byLabel[ThingDefOf.Silver.label] = ThingDefOf.Silver;
                    // Things the stores keep before anything else that shares their name (a building, a plant, a corpse).
                    foreach (bool items in new[] { true, false })
                        foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading)
                        {
                            if (d?.label == null || d.IsCorpse || d.IsBlueprint || d.IsFrame || d.isUnfinishedThing) continue;
                            if ((d.category == ThingCategory.Item) != items) continue;
                            if (!byLabel.ContainsKey(d.label)) byLabel[d.label] = d;
                        }
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("region window: things by their names", e);
                }
            }
            return byLabel.TryGetValue(label.Trim(), out var def) ? def : null;
        }

        // ================= What a world event changed =================

        private sealed class Change
        {
            public Picture pic;
            public string amount, rest;
            public Color sign;
            public float width = -1f;
            public bool found;
        }

        private static readonly Dictionary<string, Change> changes = new Dictionary<string, Change>();
        private static readonly List<string> names = new List<string>();
        private static readonly List<Faction> peoples = new List<Faction>();
        private static readonly List<Settlement> towns = new List<Settlement>();

        /// <summary>
        /// A change's look, found once for its words: the thing it names by its own icon, else the people by theirs in their
        /// colour, else the town by its world icon; its amount's colour by its sign. Not found: the kit's own pill draws it.
        /// </summary>
        private static Change Look(string label)
        {
            if (label == null) return null;
            if (changes.TryGetValue(label, out var c)) return c;
            if (changes.Count >= UiKitRegionMath.CacheMost) changes.Clear();
            c = new Change();
            changes[label] = c;
            try
            {
                if (!UiKitRegionMath.SplitChange(label, out c.amount, out c.rest)) return c;
                int sign = WorldEventsMath.SignOf(c.amount);
                c.sign = sign > 0 ? UiKit.Good : sign < 0 ? UiKit.Bad : UiKit.Faint;
                c.pic = Of(ThingByLabel(c.rest));
                if (!c.pic.Has) c.pic = PeopleIn(c.rest);
                if (!c.pic.Has) c.pic = TownIn(c.rest);
                c.found = c.pic.Has;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("region window: a change's picture", e);
                c.found = false;
            }
            return c;
        }

        /// <summary>The people whose name stands whole in the words (the longest), by their icon in their colour.</summary>
        private static Picture PeopleIn(string words)
        {
            names.Clear();
            peoples.Clear();
            foreach (var f in Find.FactionManager?.AllFactionsListForReading ?? new List<Faction>())
            {
                if (f == null || f.Name.NullOrEmpty()) continue;
                names.Add(f.Name);
                peoples.Add(f);
            }
            int i = UiKitRegionMath.LongestNamed(words, names);
            return i >= 0 ? Of(peoples[i]) : None;
        }

        /// <summary>The town whose name stands whole in the words (the longest), by its world icon in its people's colour.</summary>
        private static Picture TownIn(string words)
        {
            names.Clear();
            towns.Clear();
            foreach (var s in Find.WorldObjects?.Settlements ?? new List<Settlement>())
            {
                if (s == null || s.Name.NullOrEmpty()) continue;
                names.Add(s.Name);
                towns.Add(s);
            }
            int i = UiKitRegionMath.LongestNamed(words, names);
            return i >= 0 ? Of(towns[i]) : None;
        }

        private static float PictureSide => Mathf.Max(12f, UiKit.PillHeight - 4f);

        /// <summary>A change's chip's width: its picture, its amount and what it is; a change with no picture as the kit's pill.</summary>
        public static float ChangeWidth(UiKit.PillSpec p)
        {
            var c = Look(p.label);
            if (c == null || !c.found) return UiKit.PillWidth(p.label, p.icon, p.color);
            if (c.width < 0f) c.width = 6f + PictureSide + 4f + UiKit.KeptWidth(c.amount, GameFont.Tiny) + 3f + UiKit.KeptWidth(c.rest, GameFont.Tiny) + 7f;
            return c.width;
        }

        /// <summary>
        /// What a step or an ending changed, as a chip: the game's picture of what it names in its own colours, the signed
        /// amount in the colour of up or down, then what it is in ink; its tip as the pill's. A change no picture is known for
        /// is the kit's own pill (its arrow and words). Returns its width.
        /// </summary>
        public static float ChangePill(float x, float y, UiKit.PillSpec p, float maxWidth = 9999f)
        {
            var c = Look(p.label);
            if (c == null || !c.found) return UiKit.Pill(x, y, p.label, p.color, p.icon, p.tip, maxWidth);
            float w = Mathf.Min(ChangeWidth(p), maxWidth);
            float h = UiKit.PillHeight;
            var r = new Rect(x, y, w, h);
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Raised, UiKit.Edge, SkinMath.RadiusCard);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.CardFill, UiKit.CardBorder, 1);
            float side = PictureSide;
            Draw(new Rect(x + 5f, y + (h - side) / 2f, side, side), c.pic);
            float tx = x + 5f + side + 3f;
            float aw = UiKit.KeptWidth(c.amount, GameFont.Tiny) + 2f;
            UiKit.LabelFit(new Rect(tx, y, Mathf.Min(aw, Mathf.Max(0f, r.xMax - tx)), h), c.amount, c.sign, GameFont.Tiny);
            tx += aw + 2f;
            if (tx < r.xMax - 6f) UiKit.LabelFit(new Rect(tx, y, r.xMax - tx - 3f, h), c.rest, UiKit.Ink, GameFont.Tiny);
            string tip = p.tip.NullOrEmpty() ? p.label : p.tip;
            TooltipHandler.TipRegion(r, tip);
            return w;
        }

        /// <summary>
        /// The changes in a row, wrapping when the width runs out, as <see cref="UiKit.Pills"/> lays pills out. Returns the
        /// height used (0 for none). With <paramref name="draw"/> off, only measures.
        /// </summary>
        public static float ChangePills(float x, float y, float width, List<UiKit.PillSpec> pills, bool draw = true)
        {
            if (pills == null || pills.Count == 0) return 0f;
            float cx = x, cy = y, h = UiKit.PillHeight;
            for (int i = 0; i < pills.Count; i++)
            {
                float w = Mathf.Min(ChangeWidth(pills[i]), width);
                if (cx > x && cx + w > x + width)
                {
                    cx = x;
                    cy += h + 4f;
                }
                if (draw) ChangePill(cx, cy, pills[i], width);
                cx += w + 4f;
            }
            return cy - y + h;
        }

        // ================= A pill with a picture =================

        /// <summary>A pill with a picture's width: the dot of its colour, the picture, its words.</summary>
        public static float PicturePillWidth(UiKit.PillSpec p, Picture pic) =>
            pic.Has ? UiKit.KeptWidth(p.label ?? "", GameFont.Tiny) + 12f + 9f + PictureSide + 3f : UiKit.PillWidth(p.label, p.icon, p.color);

        /// <summary>
        /// A pill that names something the game has a picture of (the colony's solar panels, its turbines, its crop): the dot
        /// of its colour (what it means: danger, soon, good), the game's picture in its own colours, then its words. Without a
        /// picture, the kit's own pill with its glyph. Returns its width.
        /// </summary>
        public static float PicturePill(float x, float y, UiKit.PillSpec p, Picture pic, float maxWidth = 9999f)
        {
            if (!pic.Has) return UiKit.Pill(x, y, p.label, p.color, p.icon, p.tip, maxWidth);
            float w = Mathf.Min(PicturePillWidth(p, pic), maxWidth);
            float h = UiKit.PillHeight, side = PictureSide;
            var r = new Rect(x, y, w, h);
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Raised, UiKit.Edge, SkinMath.RadiusCard);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.CardFill, UiKit.CardBorder, 1);
            UiKit.DiscFill(new Rect(x + 6f, r.center.y - 3f, 6f, 6f), p.color);
            Draw(new Rect(x + 15f, y + (h - side) / 2f, side, side), pic);
            float tx = x + 15f + side + 3f;
            UiKit.LabelFit(new Rect(tx, y, Mathf.Max(0f, r.xMax - tx - 2f), h), p.label, UiKit.Ink, GameFont.Tiny);
            if (!p.tip.NullOrEmpty()) TooltipHandler.TipRegion(r, p.tip);
            return w;
        }

        /// <summary>
        /// Pills with their pictures (one each, in order; none where it has no picture), wrapping when the width runs out.
        /// Returns the height used (0 for none); with <paramref name="draw"/> off, only measures.
        /// </summary>
        public static float PicturePills(float x, float y, float width, List<UiKit.PillSpec> pills, IList<Picture> pictures, bool draw = true)
        {
            if (pills == null || pills.Count == 0) return 0f;
            float cx = x, cy = y, h = UiKit.PillHeight;
            for (int i = 0; i < pills.Count; i++)
            {
                var pic = pictures != null && i < pictures.Count ? pictures[i] : None;
                float w = Mathf.Min(PicturePillWidth(pills[i], pic), width);
                if (cx > x && cx + w > x + width)
                {
                    cx = x;
                    cy += h + 4f;
                }
                if (draw) PicturePill(cx, cy, pills[i], pic, width);
                cx += w + 4f;
            }
            return cy - y + h;
        }

        // ================= A band of faces =================

        /// <summary>
        /// A band as small portraits in a row (Services/HiredUi.cs's band: each ringed by how they are, a tooltip naming each),
        /// as many as fit in <paramref name="width"/>, then how many more as a count. Returns the width used.
        /// </summary>
        public static float Band(float x, float y, float width, List<Pawn> pawns, float size = UiKitRegionMath.BandFace)
        {
            if (pawns == null || pawns.Count == 0) return 0f;
            float moreW = UiKit.KeptWidth(More(pawns.Count), GameFont.Tiny) + 6f;
            int fit = UiKitRegionMath.BandFits(pawns.Count, width, size, UiKitRegionMath.BandGap, moreW, out int more);
            float used = fit > 0 ? HiredUi.Band(x, y, pawns, size, fit) : 0f;
            if (more > 0)
            {
                UiKit.LabelFit(new Rect(x + used + 2f, y, moreW, size), More(more), UiKit.Faint, GameFont.Tiny);
                used += moreW;
            }
            return used;
        }

        private static readonly string[] mores = new string[100];

        /// <summary>"+3": how many more than the band shows, made once for each count.</summary>
        private static string More(int n) => n >= 100 ? "+99" : mores[n] ??= "+" + n;
    }
}
