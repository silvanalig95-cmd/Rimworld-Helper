using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How Rimfolk's dialogs show things (the player's rule since 3 December 2026, "Looks matter"; docs/ui-review/dialogs.md):
    /// money as a chip with the silver's own icon, goods and animals by their own pictures (any mod's alike) as chips with
    /// their counts, people as faces (a person by their portrait, an animal or a mech by the game's picture of it), a party's
    /// best in each skill as bars, a check as the game's own tick box, and a founder's wish as a pill. Built on the planning
    /// kit's chips (UI/UiKitPlanning.cs), so both of Rimfolk's looks hold; the numbers in <see cref="DialogsLooksMath"/>.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class DialogsUi
    {
        public const float ChipH = PlanningUi.ChipH;
        private const float ChipGap = 4f, FaceGap = 4f;

        /// <summary>The game's growing zone (a colony's fields), loaded softly.</summary>
        public static readonly Texture2D FieldIcon = ContentFinder<Texture2D>.Get("UI/Designators/ZoneCreate_Growing", false);

        // ================= Money =================

        /// <summary>A silver chip as data: the silver's own icon, the amount, what it is for after it, a red foot when short.</summary>
        public static PlanningUi.Chip SilverChip(int amount, string per = null, string tip = null, bool shortOf = false) =>
            new PlanningUi.Chip(ThingDefOf.Silver, amount.ToStringCached(), per, tip, null, shortOf);

        /// <summary>An amount of silver as a chip with the silver's own icon. Returns its width.</summary>
        public static float Silver(float x, float y, int amount, string per = null, string tip = null, bool shortOf = false, float maxWidth = 260f) =>
            PlanningUi.DrawChip(x, y, SilverChip(amount, per, tip, shortOf), maxWidth);

        /// <summary>The width a silver chip takes.</summary>
        public static float SilverWidth(int amount, string per = null, float maxWidth = 260f) => PlanningUi.ChipWidth(amount.ToStringCached(), per, maxWidth);

        // ================= Things as chips =================

        /// <summary>
        /// One thing as a chip: a thing itself (drawn by the game in its own material and look, a pawn as the game shows it),
        /// else a def by its own icon, else a texture as it is (the game's designators); its words, what follows in faint ink.
        /// </summary>
        public struct Item
        {
            public Thing thing;
            public ThingDef def, stuff;
            public Texture2D tex;
            public string main, per, tip;
            public bool shortOf;

            public Item(Thing thing, string main, string per = null, string tip = null)
            {
                this.thing = thing;
                def = null;
                stuff = null;
                tex = null;
                this.main = main;
                this.per = per;
                this.tip = tip;
                shortOf = false;
            }

            public Item(ThingDef def, string main, string per = null, string tip = null, ThingDef stuff = null)
            {
                thing = null;
                this.def = def;
                this.stuff = stuff;
                tex = null;
                this.main = main;
                this.per = per;
                this.tip = tip;
                shortOf = false;
            }
        }

        public static float ItemWidth(Item i, float maxWidth = 260f) => PlanningUi.ChipWidth(i.main, i.per, maxWidth, true);

        /// <summary>A thing's chip. Returns its width.</summary>
        public static float DrawItem(float x, float y, Item i, float maxWidth = 260f)
        {
            if (i.thing == null && i.tex == null) return PlanningUi.DrawChip(x, y, new PlanningUi.Chip(i.def, i.main, i.per, i.tip, i.stuff, i.shortOf), maxWidth);
            // The chip's frame and words with its picture's place kept clear; the picture drawn into it as the game draws it.
            var c = new PlanningUi.Chip(null, i.main, i.per, i.tip, null, i.shortOf) { icon = BaseContent.ClearTex };
            float w = PlanningUi.DrawChip(x, y, c, maxWidth);
            var ir = new Rect(x + 3f, y + 2f, ChipH - 4f, ChipH - 4f);
            if (i.thing != null) ThingPicture(ir, i.thing);
            else if (Event.current.type == EventType.Repaint) GUI.DrawTexture(ir, i.tex, ScaleMode.ScaleToFit);
            return w;
        }

        /// <summary>A thing as the game draws it in a list (its stuff's colour, a pawn's own look); nothing when it can't be drawn.</summary>
        public static void ThingPicture(Rect r, Thing thing)
        {
            if (thing == null || thing.Destroyed && !(thing is Pawn)) return;
            try
            {
                Widgets.ThingIcon(r, thing);
            }
            catch (Exception)
            {
                // A modded thing whose graphic the game can't draw small: the words say it.
            }
            finally
            {
                GUI.color = Color.white;
            }
        }

        /// <summary>
        /// Things as chips in rows across a width, wrapping, and "and N more" after them when some were left out. Returns the
        /// height used (0 for none). With <paramref name="draw"/> off it only measures.
        /// </summary>
        public static float Items(float x, float y, float width, IList<Item> items, string more = null, float maxChip = 220f, bool draw = true)
        {
            if (items == null || items.Count == 0) return 0f;
            int n = items.Count + (more.NullOrEmpty() ? 0 : 1);
            var widths = new float[n];
            for (int i = 0; i < items.Count; i++) widths[i] = ItemWidth(items[i], Mathf.Min(maxChip, width));
            if (!more.NullOrEmpty()) widths[n - 1] = Mathf.Min(width, UiKit.KeptWidth(more, GameFont.Tiny) + 6f);
            var spots = PlanningLooksMath.ChipRows(widths, width, ChipGap, out int rows);
            if (draw)
            {
                for (int i = 0; i < items.Count; i++) DrawItem(x + spots[i].x, y + spots[i].row * (ChipH + ChipGap), items[i], Mathf.Min(maxChip, width));
                if (!more.NullOrEmpty())
                    UiKit.LabelFit(new Rect(x + spots[n - 1].x, y + spots[n - 1].row * (ChipH + ChipGap), widths[n - 1], ChipH), more, UiKit.Faint, GameFont.Tiny);
            }
            return PlanningLooksMath.RowsHeight(rows, ChipH, ChipGap);
        }

        // ================= People =================

        /// <summary>
        /// Someone as a face: a person by their portrait (ringed in <paramref name="ring"/>, else by their trust), an animal or
        /// a mech by the game's picture of it on a dark disc; their name on hover.
        /// </summary>
        public static void Face(Rect r, Pawn p, Color? ring = null, string tip = null)
        {
            // A pawn the game has let go of since (a piece of news can hold one all day) draws nothing.
            if (p == null || p.Discarded) return;
            if (p.RaceProps?.Humanlike ?? false) UiKit.Portrait(r, p, ring ?? UiKit.TrustRing(p));
            else
            {
                UiKit.DiscFill(r, UiKit.PortraitBack);
                ThingPicture(r.ContractedBy(Mathf.Round(r.width * 0.12f)), p);
                UiKit.RingDraw(r, ring ?? UiKit.Edge);
            }
            TooltipHandler.TipRegion(r, tip ?? p.LabelShortCap);
        }

        /// <summary>People as faces in rows across a width, wrapping. Returns the height used (0 for none); with <paramref name="draw"/> off it only measures.</summary>
        public static float Faces(float x, float y, float width, IList<Pawn> pawns, float size = 26f, Color? ring = null, bool draw = true)
        {
            int count = pawns?.Count ?? 0;
            int rows = DialogsLooksMath.FaceRows(count, width, size, FaceGap, out int perRow);
            if (draw)
                for (int i = 0; i < count; i++)
                    Face(new Rect(x + i % perRow * (size + FaceGap), y + i / perRow * (size + FaceGap), size, size), pawns[i], ring);
            return DialogsLooksMath.FacesHeight(rows, size, FaceGap);
        }

        // ================= A party's skills =================

        /// <summary>A party's best in one skill: the level, who has it, the words on the bar and its tooltip.</summary>
        public sealed class SkillBest
        {
            public SkillDef def;
            public int level;
            public Pawn who;
            public string label, number, tip;
        }

        /// <summary>
        /// The party's best in every skill the game and the player's mods have, in the game's own order (worked out when the
        /// party changes, not every frame). A skill nobody in it can do shows as nothing.
        /// </summary>
        public static List<SkillBest> Best(IEnumerable<Pawn> party)
        {
            var list = new List<SkillBest>();
            var people = new List<Pawn>();
            if (party != null)
                foreach (var p in party)
                    if (p?.skills != null)
                        people.Add(p);
            if (people.Count == 0) return list;
            foreach (var def in DefDatabase<SkillDef>.AllDefsListForReading)
            {
                if (def == null) continue;
                var b = new SkillBest { def = def, label = def.LabelCap.ToString() };
                foreach (var p in people)
                {
                    SkillRecord s;
                    try
                    {
                        s = p.skills.GetSkill(def);
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                    if (s == null || s.TotallyDisabled) continue;
                    if (b.who == null || s.Level > b.level)
                    {
                        b.level = s.Level;
                        b.who = p;
                    }
                }
                b.number = b.who == null ? "-" : b.level.ToStringCached();
                b.tip = b.who == null
                    ? "CC_UiDlg_SkillNobody".Translate(b.label.Named("SKILL")).Resolve()
                    : "CC_UiDlg_SkillBest".Translate(b.label.Named("SKILL"), b.who.LabelShort.Named("PAWN"), b.level.Named("LEVEL")).Resolve();
                list.Add(b);
            }
            return list;
        }

        public static Color SkillColor(int level, bool anyone) =>
            !anyone ? UiKit.Dim : DialogsLooksMath.SkillTone(level) == 2 ? UiKit.Good : DialogsLooksMath.SkillTone(level) == 1 ? UiKit.Soon : UiKit.Sour;

        private const float SkillRowH = 20f;

        /// <summary>
        /// The party's best in each skill as a bar of the level against the top, in two columns where the width allows, the
        /// level beside it and who has it on hover. Returns the height used; with <paramref name="draw"/> off it only measures.
        /// </summary>
        public static float Skills(float x, float y, float width, List<SkillBest> best, bool draw = true)
        {
            if (best == null || best.Count == 0) return 0f;
            int cols = width >= 360f ? 2 : 1;
            float colW = (width - (cols - 1) * 12f) / cols;
            int rows = (best.Count + cols - 1) / cols;
            if (draw)
                for (int i = 0; i < best.Count; i++)
                {
                    var b = best[i];
                    float cx = x + i / rows * (colW + 12f), cy = y + i % rows * SkillRowH;
                    var cell = new Rect(cx, cy, colW, SkillRowH);
                    bool anyone = b.who != null;
                    float labelW = Mathf.Min(96f, colW * 0.42f);
                    UiKit.LabelFit(new Rect(cx, cy, labelW, SkillRowH), b.label, anyone ? UiKit.Ink : UiKit.Dim, GameFont.Tiny);
                    const float numW = 22f;
                    var bar = new Rect(cx + labelW + 4f, cy + 7f, Mathf.Max(10f, colW - labelW - numW - 8f), 6f);
                    UiKit.Bar(bar, DialogsLooksMath.SkillFill(b.level), SkillColor(b.level, anyone));
                    UiKit.LabelFit(new Rect(cell.xMax - numW, cy, numW, SkillRowH), b.number, anyone ? SkillColor(b.level, true) : UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleRight);
                    UiKit.RowHover(cell);
                    TooltipHandler.TipRegion(cell, b.tip);
                }
            return rows * SkillRowH;
        }

        // ================= Wishes and checks =================

        private static readonly string[] wishWords = new string[3];
        private static string againstWord;

        /// <summary>A founder's wish (to go, to stay, torn) as a pill in its colour, "against their wish" in amber when the choice goes against it; right-aligned at <paramref name="right"/>. Returns its width.</summary>
        public static float WishPill(float right, float y, FoundingWish wish, bool against, string tip = null)
        {
            int i = Mathf.Clamp((int)wish, 0, 2);
            string word = against ? againstWord ??= "CC_Found_Against".Translate().Resolve().CapitalizeFirst()
                : wishWords[i] ??= ("CC_Found_Wish_" + wish).Translate().Resolve().CapitalizeFirst();
            var color = against ? UiKit.Soon : wish == FoundingWish.Go ? UiKit.Good : wish == FoundingWish.Stay ? UiKit.Cool : UiKit.Faint;
            float w = UiKit.PillWidth(word, null, color);
            UiKit.Pill(right - w, y, word, color, null, tip);
            return w;
        }

        /// <summary>A check as the game's own tick box (ticked when met, empty when not yet) and its words, in its colour. Returns the height used.</summary>
        public static float Ticked(float x, float y, float width, bool ok, string text, string tip = null)
        {
            Text.Font = GameFont.Tiny;
            float h = Mathf.Max(18f, Text.CalcHeight(text ?? "", width - 22f));
            Text.Font = GameFont.Small;
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(x, y + 1f, 16f, 16f), ok ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
            UiKit.Paragraph(x + 22f, y + 1f, width - 22f, text, ok ? UiKit.Good : UiKit.Soon, GameFont.Tiny);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(new Rect(x, y, width, h), tip);
            return h + 2f;
        }
    }
}
