using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// How the planning window and the building windows show things (the player's rule since 3 December 2026, "Looks
    /// matter"; docs/ui-review/planning.md): buildings, furniture, floors, materials and goods by the game's own icons
    /// (Widgets.DefIcon, which tints a material's icon in its colour and draws a floor's), as chips with their counts (what
    /// there is against what is needed, a red foot when short); a room count against its need as one bar; a now-and-after
    /// pair coloured by better or worse; a shelf's slots as cells. A def a mod no longer has, or one without a picture, falls
    /// back to Rimfolk's own glyph or to its words alone. Rimfolk's UiKit tokens throughout, in both looks; the layout's
    /// numbers in <see cref="PlanningLooksMath"/>.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class PlanningUi
    {
        public const float ChipH = 22f;
        private const float ChipGap = 4f;

        // ================= The game's own pictures =================

        private static readonly Dictionary<string, ThingDef> named = new Dictionary<string, ThingDef>();

        /// <summary>A thing by its defName, or null when the game and the player's mods have none (looked up once).</summary>
        public static ThingDef Named(string defName)
        {
            if (defName.NullOrEmpty()) return null;
            if (named.TryGetValue(defName, out var d)) return d;
            d = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            named[defName] = d;
            return d;
        }

        /// <summary>The first of these that the game has a picture for (a mod's or the base game's), or null.</summary>
        public static ThingDef FirstNamed(params string[] defNames)
        {
            foreach (var n in defNames)
            {
                var d = Named(n);
                if (CanDraw(d)) return d;
            }
            return null;
        }

        private static Texture2D Tex(string path)
        {
            try
            {
                return ContentFinder<Texture2D>.Get(path, false);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static readonly Texture2D HuntTex = Tex("UI/Designators/Hunt");
        private static readonly Texture2D CutTex = Tex("UI/Designators/CutPlants");
        private static readonly Texture2D MineTex = Tex("UI/Designators/Mine");
        private static readonly Texture2D HarvestTex = Tex("UI/Designators/Harvest");
        private static readonly Texture2D TameTex = Tex("UI/Designators/Tame");

        /// <summary>
        /// The thing that stands for a kind of room building ahead counts (a bed, a cooler, a seat, a hospital bed, a bench, a
        /// shelf), the first the game has of each list.
        /// </summary>
        public static ThingDef RoomKindIcon(string kind)
        {
            switch (kind)
            {
                case GrowthMath.Beds: return FirstNamed("Bed", "Bedroll", "SleepingSpot");
                case GrowthMath.Cold: return FirstNamed("PassiveCooler", "Cooler");
                case GrowthMath.Dining: return FirstNamed("DiningChair", "Stool", "Table2x2c");
                case GrowthMath.Hospital: return FirstNamed("HospitalBed", "Bed");
                case GrowthMath.Workshop: return FirstNamed("HandTailoringBench", "CraftingSpot", "TableButcher");
                case GrowthMath.Storage: return FirstNamed("Shelf", "ShelfSmall");
                default: return null;
            }
        }

        /// <summary>
        /// The thing that stands for a stock row of planning ahead: a material by itself; meals, raw food, feed, medicine and
        /// clothes by what the colony holds most of (its own, from any mod), else a plain one of the base game.
        /// </summary>
        public static ThingDef StockIcon(string kind, string key, List<AheadGood> parts)
        {
            if (kind == AheadMath.Material) return Named(key);
            ThingDef most = null;
            float count = 0f;
            if (parts != null)
                foreach (var g in parts)
                {
                    if (g == null || g.count <= count) continue;
                    var d = Named(g.key);
                    if (!CanDraw(d)) continue;
                    most = d;
                    count = g.count;
                }
            if (most != null) return most;
            switch (kind)
            {
                case AheadMath.Meal: return FirstNamed("MealSimple", "Pemmican");
                case AheadMath.Raw: return FirstNamed("RawPotatoes", "RawRice", "RawCorn");
                case AheadMath.Feed: return FirstNamed("Hay", "Kibble");
                case AheadMath.Medicine: return FirstNamed("MedicineHerbal", "MedicineIndustrial");
                case AheadMath.Clothes: return FirstNamed("Apparel_TribalA", "Apparel_BasicShirt", "Apparel_Pants");
                default: return null;
            }
        }

        /// <summary>A Colony Manager job's kind by the game's designator for its work (hunt, cut, mine, harvest, tame), or null.</summary>
        public static Texture2D ManagerJobIcon(string kind)
        {
            switch (kind)
            {
                case AheadMoreMath.Hunting: return HuntTex;
                case AheadMoreMath.Forestry: return CutTex;
                case AheadMoreMath.Mining: return MineTex;
                case AheadMoreMath.Foraging: return HarvestTex;
                case AheadMoreMath.Livestock: return TameTex;
                default: return null;
            }
        }

        /// <summary>Whether the game can draw the def's own icon (a thing, a building, a floor).</summary>
        public static bool CanDraw(Def def)
        {
            if (def == null) return false;
            try
            {
                return Widgets.CanDrawIconFor(def);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>The def's own icon in the rect (a material's in its colour; a floor's), or the fallback glyph in faint ink. Returns whether anything was drawn.</summary>
        public static bool DefIcon(Rect r, Def def, ThingDef stuff = null, Texture2D fallback = null, float alpha = 1f)
        {
            if (CanDraw(def))
            {
                try
                {
                    Widgets.DefIcon(r, def, stuff, 1f, null, false, null, null, null, alpha);
                    return true;
                }
                catch (Exception)
                {
                    // A mod's def whose graphic can't be drawn: the fallback below.
                }
            }
            if (fallback == null) return false;
            UiKit.Icon(r, fallback, UiKit.WithAlpha(UiKit.Faint, alpha));
            return true;
        }

        /// <summary>A picture in a small plate: the def's icon (or a texture), on the card's ground, its edge in a colour (a plan's, a level's).</summary>
        public static void Plate(Rect r, Def def, Texture2D tex, Color? edge = null, string tip = null)
        {
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.PortraitBack, edge ?? UiKit.Edge, SkinMath.RadiusSmall);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.WithAlpha(UiKit.Shade, 0.25f), edge ?? UiKit.CardBorder, 1);
            var inner = r.ContractedBy(Mathf.Max(2f, Mathf.Round(r.width * 0.1f)));
            if (!DefIcon(inner, def) && tex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(inner, tex, ScaleMode.ScaleToFit);
            }
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        // ================= Chips =================

        /// <summary>One chip: a thing's own icon, its main words (a count) and what follows in faint ink.</summary>
        public struct Chip
        {
            public Def def;
            public ThingDef stuff;
            public Texture2D icon;
            public string main, per, tip;
            /// <summary>Gold-edged: the one chosen.</summary>
            public bool lit;
            /// <summary>A red foot: short of it.</summary>
            public bool shortOf;
            /// <summary>Greyed: not to be had yet (research, a material the colony has none of).</summary>
            public bool dim;
            /// <summary>A foot in this colour when not short (only just enough: soon's colour).</summary>
            public Color? foot;

            public Chip(Def def, string main, string per = null, string tip = null, ThingDef stuff = null, bool shortOf = false)
            {
                this.def = def;
                this.stuff = stuff;
                icon = null;
                this.main = main;
                this.per = per;
                this.tip = tip;
                lit = false;
                this.shortOf = shortOf;
                dim = false;
                foot = null;
            }
        }

        /// <summary>A chip's width: its icon, its main words in the small font, what follows in the tiny one.</summary>
        public static float ChipWidth(string main, string per, float maxWidth = 260f, bool icon = true)
        {
            float w = (icon ? ChipH - 1f : 4f) + 4f + UiKit.KeptWidth(main ?? "", GameFont.Small);
            if (!per.NullOrEmpty()) w += 4f + UiKit.KeptWidth(per, GameFont.Tiny);
            return Mathf.Min(maxWidth, w + 6f);
        }

        public static float ChipWidth(Chip c, float maxWidth = 260f) => ChipWidth(c.main, c.per, maxWidth, c.def != null || c.icon != null);

        /// <summary>A chip: a frame, the thing's own icon, the main words in ink, what follows in faint ink. Returns its width.</summary>
        public static float DrawChip(float x, float y, Chip c, float maxWidth = 260f)
        {
            float w = ChipWidth(c, maxWidth);
            var r = new Rect(x, y, w, ChipH);
            var edge = c.lit ? UiKit.Gold : UiKit.OwnLook ? UiKit.Edge : UiKit.CardBorder;
            if (UiKit.OwnLook) UiKit.RoundBox(r, c.lit ? UiKit.RaisedHover : UiKit.Raised, edge, SkinMath.RadiusSmall);
            else Widgets.DrawBoxSolidWithOutline(r, c.lit ? UiKit.CardSelected : UiKit.CardFill, edge, 1);
            float alpha = c.dim ? 0.45f : 1f;
            float tx = x + 4f;
            bool pic = c.def != null || c.icon != null;
            if (pic)
            {
                var ir = new Rect(tx - 1f, y + 2f, ChipH - 4f, ChipH - 4f);
                if (!DefIcon(ir, c.def, c.stuff, null, alpha) && c.icon != null) UiKit.Icon(ir, c.icon, UiKit.WithAlpha(UiKit.Faint, alpha));
                tx += ChipH - 1f;
            }
            var ink = c.dim ? UiKit.Dim : c.lit ? UiKit.Gold : UiKit.Ink;
            float mw = UiKit.KeptWidth(c.main ?? "", GameFont.Small);
            UiKit.LabelFit(new Rect(tx, y, Mathf.Min(mw + 2f, r.xMax - tx - 2f), ChipH), c.main, ink, GameFont.Small);
            tx += mw + 4f;
            if (!c.per.NullOrEmpty() && tx < r.xMax - 6f) UiKit.LabelFit(new Rect(tx, y + 1f, r.xMax - tx - 2f, ChipH), c.per, c.dim ? UiKit.Dim : UiKit.Faint, GameFont.Tiny);
            var foot = c.shortOf ? UiKit.Danger : c.foot;
            if (foot != null) Widgets.DrawBoxSolid(new Rect(x + 1f, y + ChipH - 2f, w - 2f, 2f), foot.Value);
            if (!c.tip.NullOrEmpty()) TooltipHandler.TipRegion(r, c.tip);
            return w;
        }

        /// <summary>
        /// A chip to pick (a floor's design, a material): drawn as <see cref="DrawChip"/> (the one chosen gold-edged, one not to
        /// be had yet greyed), lit under the mouse, and a click when it can be picked. Returns whether it was clicked.
        /// </summary>
        public static bool ChipButton(float x, float y, Chip c, out float width, float maxWidth = 260f, bool active = true)
        {
            width = DrawChip(x, y, c, maxWidth);
            var r = new Rect(x, y, width, ChipH);
            if (!active) return false;
            if (Mouse.IsOver(r) && !c.lit) Widgets.DrawHighlight(r);
            if (!Widgets.ButtonInvisible(r)) return false;
            RimWorld.SoundDefOf.Tick_High.PlayOneShotOnCamera();
            return true;
        }

        /// <summary>A thing counted: its own icon, "have / need" (a red foot when short) and its name after it. Returns its width.</summary>
        public static float CountChip(float x, float y, ThingDef def, int have, int need, string tip = null, float maxWidth = 220f) =>
            DrawChip(x, y, Count(def, have, need, tip), maxWidth);

        /// <summary>The chip of a thing counted, to lay out with others.</summary>
        public static Chip Count(ThingDef def, int have, int need, string tip = null) =>
            new Chip(def, need >= 0 ? have + " / " + need : have.ToString(), def?.label, tip, null, need >= 0 && have < need);

        /// <summary>The height chips take in rows across a width (measured as <see cref="Chips"/> draws them).</summary>
        public static float ChipsHeight(IList<Chip> chips, float width, float maxChip = 260f)
        {
            if (chips == null || chips.Count == 0) return 0f;
            var widths = new float[chips.Count];
            for (int i = 0; i < chips.Count; i++) widths[i] = ChipWidth(chips[i], Mathf.Min(maxChip, width));
            PlanningLooksMath.ChipRows(widths, width, ChipGap, out int rows);
            return PlanningLooksMath.RowsHeight(rows, ChipH, ChipGap);
        }

        /// <summary>Chips in rows across a width, wrapping. Returns the height used (0 for none).</summary>
        public static float Chips(float x, float y, float width, IList<Chip> chips, float maxChip = 260f)
        {
            if (chips == null || chips.Count == 0) return 0f;
            var widths = new float[chips.Count];
            for (int i = 0; i < chips.Count; i++) widths[i] = ChipWidth(chips[i], Mathf.Min(maxChip, width));
            var spots = PlanningLooksMath.ChipRows(widths, width, ChipGap, out int rows);
            for (int i = 0; i < chips.Count; i++) DrawChip(x + spots[i].x, y + spots[i].row * (ChipH + ChipGap), chips[i], Mathf.Min(maxChip, width));
            return PlanningLooksMath.RowsHeight(rows, ChipH, ChipGap);
        }

        // ================= Amounts as bars =================

        /// <summary>
        /// A room count against its need as one bar (building ahead): what is built solid in its colour, what is planned
        /// after it fainter, the need marked with a line and the need soon with a fainter one.
        /// </summary>
        public static void StockBar(Rect r, int built, int planned, int need, int soon, Color color)
        {
            var (b, p, needAt, soonAt) = PlanningLooksMath.StockShares(built, planned, need, soon);
            UiKit.Bar(r, 0f, color);
            float inner = r.width - 2f;
            if (b > 0f) Widgets.DrawBoxSolid(new Rect(r.x + 1f, r.y + 1f, Mathf.Max(1f, inner * b), r.height - 2f), UiKit.WithAlpha(color, 0.9f));
            if (p > 0f) Widgets.DrawBoxSolid(new Rect(r.x + 1f + inner * b, r.y + 1f, Mathf.Max(1f, inner * p), r.height - 2f), UiKit.WithAlpha(color, 0.38f));
            if (soonAt > needAt + 0.001f) Widgets.DrawBoxSolid(new Rect(r.x + 1f + inner * soonAt - 1f, r.y - 2f, 1f, r.height + 4f), UiKit.WithAlpha(UiKit.Ink, 0.35f));
            if (needAt > 0f) Widgets.DrawBoxSolid(new Rect(r.x + 1f + inner * needAt - 1f, r.y - 3f, 2f, r.height + 6f), UiKit.WithAlpha(UiKit.Ink, 0.75f));
        }

        /// <summary>How well a stock covers a need in the kit's colours: to spare in good's, only just in soon's, short in danger's.</summary>
        public static Color CoverColor(int cover) => cover >= 2 ? UiKit.Good : cover == 1 ? UiKit.Soon : UiKit.Danger;

        /// <summary>
        /// A room stat as a meter (impressiveness, beauty, space, cleanliness): its name, its value and stage on the right, the
        /// bar as far along the stat's own stages as the room is, coloured low, middling or high. Meant for a rect
        /// <see cref="UiKit.MeterHeight"/> tall.
        /// </summary>
        public static void RoomStat(Rect r, Room room, RoomStatDef stat)
        {
            if (room == null || stat == null) return;
            float value = room.GetStat(stat);
            int stages = stat.scoreStages?.Count ?? 0;
            float fill = stages > 0 ? PlanningLooksMath.StageFill(stat.GetScoreStageIndex(value), stages) : 0f;
            int tone = PlanningLooksMath.StageTone(fill);
            var color = tone == 2 ? UiKit.Good : tone == 1 ? UiKit.Soon : UiKit.Sour;
            string stage = stages > 0 ? stat.GetScoreStage(value)?.label : null;
            UiKit.Meter(r, fill, color, stat.LabelCap, stat.ScoreToString(value), null,
                stat.LabelCap + ": " + stat.ScoreToString(value) + (stage.NullOrEmpty() ? "" : " (" + stage + ")"));
        }

        // ================= Now and after =================

        /// <summary>
        /// A number now and after (a room arranged): its label in faint ink, the two numbers with an arrow between, the
        /// after one coloured by whether it is better, worse or the same. Meant for a row 22 high.
        /// </summary>
        public const float NowAfterNumW = 44f, NowAfterArrowW = 18f;

        /// <summary>The heads over now-and-after rows: "now" and "after" over their numbers, in faint small type.</summary>
        public static void NowAfterHead(Rect r, string now, string after)
        {
            float right = r.xMax;
            UiKit.LabelFit(new Rect(right - NowAfterNumW - 10f, r.y, NowAfterNumW + 10f, r.height), after, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            UiKit.LabelFit(new Rect(right - 2f * NowAfterNumW - NowAfterArrowW - 10f, r.y, NowAfterNumW + 10f, r.height), now, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
        }

        public static void NowAfter(Rect r, string label, string now, string after, int better, string tip = null)
        {
            const float numW = NowAfterNumW, arrowW = NowAfterArrowW;
            float right = r.xMax;
            var color = better > 0 ? UiKit.Good : better < 0 ? UiKit.Danger : UiKit.Faint;
            UiKit.LabelFit(new Rect(right - numW, r.y, numW, r.height), after, color, GameFont.Small, TextAnchor.MiddleRight);
            UiKit.LabelFit(new Rect(right - numW - arrowW, r.y, arrowW, r.height), "→", UiKit.Faint, GameFont.Small, TextAnchor.MiddleCenter);
            UiKit.LabelFit(new Rect(right - 2f * numW - arrowW, r.y, numW, r.height), now, UiKit.Faint, GameFont.Small, TextAnchor.MiddleRight);
            UiKit.LabelFit(new Rect(r.x, r.y, Mathf.Max(0f, r.width - 2f * numW - arrowW - 6f), r.height), label, UiKit.Ink, GameFont.Tiny);
            if (better != 0) UiKit.DiscFill(new Rect(right + 4f, r.center.y - 3f, 6f, 6f), color);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        // ================= Slots =================

        /// <summary>
        /// A shelf's slots as cells in a row: those reserved filled, the rest empty, all in the danger's colour when more are
        /// reserved than the shelf holds. Returns the width used.
        /// </summary>
        public static float Slots(float x, float y, float width, int reserved, int capacity, float cellH = 12f)
        {
            var (cells, filled, over) = PlanningLooksMath.SlotCells(reserved, capacity, 40);
            if (cells <= 0) return 0f;
            float cw = Mathf.Clamp((width - (cells - 1) * 2f) / cells, 4f, 18f);
            var fill = over ? UiKit.Danger : UiKit.Cool;
            for (int i = 0; i < cells; i++)
            {
                var c = new Rect(x + i * (cw + 2f), y, cw, cellH);
                if (UiKit.OwnLook) UiKit.RoundBox(c, i < filled ? UiKit.WithAlpha(fill, 0.85f) : UiKit.MeterBack, UiKit.MeterEdge, SkinMath.RadiusSmall);
                else Widgets.DrawBoxSolidWithOutline(c, i < filled ? UiKit.WithAlpha(fill, 0.85f) : UiKit.MeterBack, UiKit.MeterEdge, 1);
            }
            return cells * (cw + 2f) - 2f;
        }
    }
}
