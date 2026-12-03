using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The small forms the council window's People pages and This week draw what they track with (the review of their looks,
    /// docs/ui-review/council-people.md, 3 December 2026), in UiKit's tokens and either of Rimfolk's looks: a bar from the
    /// middle (trust), a bar with ticks (strain, a mood with its break lines), a row of marks (a story's stages, how far a
    /// name carries, a vendetta's debt), shares of one bar (the colony's faiths, each in its colour with its icon), a source
    /// with its little bar from the middle (where the moods come from), and people as small portraits with their names. Their
    /// arithmetic is CouncilPeopleLooksMath's; nothing here asks the game for anything but what it is handed.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class UiKitCouncilPeople
    {
        /// <summary>A track with a line at its middle, filled from <paramref name="from"/> to <paramref name="to"/> (shares of its width).</summary>
        public static void CentredBar(Rect r, float from, float to, Color color)
        {
            UiKit.Bar(r, 0f, color);
            float a = Mathf.Clamp01(Mathf.Min(from, to)), b = Mathf.Clamp01(Mathf.Max(from, to));
            float inner = r.width - 2f;
            if (b - a > 0f)
                Widgets.DrawBoxSolid(new Rect(r.x + 1f + inner * a, r.y + 1f, Mathf.Max(1f, inner * (b - a)), Mathf.Max(1f, r.height - 2f)), UiKit.WithAlpha(color, 0.9f));
            Widgets.DrawBoxSolid(new Rect(r.center.x - 0.5f, r.y - 2f, 1f, r.height + 4f), UiKit.WithAlpha(UiKit.Ink, 0.45f));
        }

        /// <summary>A bar with thin ticks across it at shares of its width (the bands' starts, the break lines).</summary>
        public static void TickedBar(Rect r, float fill, Color color, IList<float> ticks, Color tickColor)
        {
            UiKit.Bar(r, fill, color);
            if (ticks == null) return;
            for (int i = 0; i < ticks.Count; i++)
            {
                float t = ticks[i];
                if (t <= 0f || t >= 1f) continue;
                Widgets.DrawBoxSolid(new Rect(r.x + r.width * t - 0.5f, r.y - 2f, 1f, r.height + 4f), tickColor);
            }
        }

        /// <summary>A mood as a small bar with its minor and major break lines, in the colour of how near a break it is.</summary>
        public static void MoodBar(Rect r, float mood, float minor, float major, Color color)
        {
            UiKit.Bar(r, mood, color);
            if (major > 0f) BreakLine(r, major, UiKit.Sour);
            if (minor > 0f) BreakLine(r, minor, UiKit.Soon);
        }

        /// <summary>A break line across a small bar, with a dark edge either side so it still shows over a fill of its own colour.</summary>
        private static void BreakLine(Rect r, float at, Color color)
        {
            float x = r.x + r.width * at;
            Widgets.DrawBoxSolid(new Rect(x - 1.5f, r.y - 2f, 3f, r.height + 4f), UiKit.WithAlpha(UiKit.Ground, 0.85f));
            Widgets.DrawBoxSolid(new Rect(x - 0.5f, r.y - 2f, 1f, r.height + 4f), UiKit.WithAlpha(color, 0.95f));
        }

        /// <summary>A row of round marks, the first <paramref name="lit"/> filled in a colour and the rest as quiet rings, each <paramref name="step"/> apart. Returns the width used.</summary>
        public static float Marks(float x, float cy, int count, int lit, Color color, float size = 7f, float step = 11f)
        {
            if (count <= 0) return 0f;
            for (int i = 0; i < count; i++)
            {
                var d = new Rect(x + i * step, cy - size / 2f, size, size);
                if (i < lit) UiKit.DiscFill(d, color);
                else UiKit.RingDraw(d, UiKit.WithAlpha(UiKit.Dim, 0.8f));
            }
            return (count - 1) * step + size;
        }

        /// <summary>
        /// Stages as marks on a line, as UiKit.Steps draws them without their words: the ones passed filled in done's colour, the
        /// one at now in gold, the ones to come as rings. Returns the width used.
        /// </summary>
        public static float StageMarks(float x, float cy, int count, int at, float size = 7f, float step = 11f)
        {
            if (count <= 0) return 0f;
            if (count > 1) Widgets.DrawBoxSolid(new Rect(x + size / 2f, cy - 0.5f, (count - 1) * step, 1f), UiKit.DividerColor);
            for (int i = 0; i < count; i++)
            {
                var d = new Rect(x + i * step, cy - size / 2f, size, size);
                var c = i < at ? UiKit.Done : i == at ? UiKit.Gold : UiKit.Dim;
                if (i <= at) UiKit.DiscFill(d, c);
                else UiKit.RingDraw(d, c);
            }
            return (count - 1) * step + size;
        }

        /// <summary>One part of a bar of shares: its width is worked out by CouncilPeopleLooksMath.Shares, its colour, icon and tooltip are its own.</summary>
        public struct Share
        {
            public float width;
            public Color color;
            public Texture2D icon;
            public string tip;
        }

        /// <summary>Shares of one bar, side by side, each in its colour with its icon where it is wide enough and its tooltip.</summary>
        public static void ShareBar(Rect r, List<Share> parts)
        {
            if (parts == null || parts.Count == 0) return;
            UiKit.Bar(r, 0f, UiKit.Faint);
            float x = r.x + 1f;
            float h = r.height - 2f;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                float w = Mathf.Min(p.width, r.xMax - 1f - x);
                if (w <= 0f) break;
                var seg = new Rect(x, r.y + 1f, w, h);
                Widgets.DrawBoxSolid(seg, UiKit.WithAlpha(p.color, 0.55f));
                Widgets.DrawBoxSolid(new Rect(seg.x, seg.y, seg.width, 2f), UiKit.WithAlpha(p.color, 0.95f));
                // A thin gap between two faiths, so two close colours still read as two.
                if (i > 0) Widgets.DrawBoxSolid(new Rect(seg.x, seg.y, 1f, seg.height), UiKit.WithAlpha(UiKit.Ground, 0.8f));
                if (p.icon != null && w >= CouncilPeopleLooksMath.ShareIconFrom)
                {
                    float s = Mathf.Min(h - 4f, 18f);
                    UiKit.Icon(new Rect(seg.center.x - s / 2f, seg.center.y - s / 2f, s, s), p.icon, Color.Lerp(p.color, Color.white, 0.55f));
                }
                if (!p.tip.NullOrEmpty()) TooltipHandler.TipRegion(seg, p.tip);
                x += w;
            }
        }

        /// <summary>A source's chip's width: its name, its little bar and its number.</summary>
        public static float SourceWidth(string name, string number) =>
            UiKit.KeptWidth(name ?? "", GameFont.Tiny) + SourceBarWidth + UiKit.KeptWidth(number ?? "", GameFont.Tiny) + 26f;

        public const float SourceBarWidth = 40f;

        /// <summary>
        /// Where some of the moods come from (the base game, Rimfolk, a mod), as a chip: its name, a little bar from the middle
        /// (left for what weighs, right for what lifts, as long as its share of the largest source) and its number. Returns its width.
        /// </summary>
        public static float SourceChip(float x, float y, string name, string number, float value, float share, Color color, string tip = null)
        {
            float w = SourceWidth(name, number);
            var r = new Rect(x, y, w, UiKit.PillHeight);
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Raised, UiKit.Edge, SkinMath.RadiusCard);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.CardFill, UiKit.CardBorder, 1);
            float tx = r.x + 6f;
            float nw = UiKit.KeptWidth(name ?? "", GameFont.Tiny);
            UiKit.LabelFit(new Rect(tx, r.y, nw + 2f, r.height), name, UiKit.Ink, GameFont.Tiny);
            tx += nw + 6f;
            var bar = new Rect(tx, r.center.y - 3f, SourceBarWidth, 6f);
            float half = share * 0.5f;
            CentredBar(bar, value < 0f ? 0.5f - half : 0.5f, value < 0f ? 0.5f : 0.5f + half, color);
            tx += SourceBarWidth + 5f;
            UiKit.LabelFit(new Rect(tx, r.y, Mathf.Max(0f, r.xMax - tx - 3f), r.height), number, color, GameFont.Tiny);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return w;
        }

        /// <summary>
        /// People as small portraits with their names (a link to their card each), wrapping in the width. Returns the height used.
        /// With <paramref name="draw"/> off it only measures.
        /// </summary>
        public static float Faces(float x, float y, float width, IList<Pawn> pawns, float size = 22f, bool draw = true)
        {
            if (pawns == null || pawns.Count == 0) return 0f;
            float cx = x, cy = y;
            var old = Text.Font;
            Text.Font = GameFont.Small;
            for (int i = 0; i < pawns.Count; i++)
            {
                var p = pawns[i];
                if (p == null) continue;
                float cw = Mathf.Min(150f, size + 5f + UiKit.KeptWidth(p.LabelShort, size >= 22f ? GameFont.Small : GameFont.Tiny)) + 8f;
                if (cx > x && cx + cw > x + width)
                {
                    cx = x;
                    cy += size + 4f;
                }
                if (draw) UiKit.PawnChip(cx, cy, p, size, true, 150f, link: true);
                Text.Font = GameFont.Small;
                cx += cw;
            }
            Text.Font = old;
            return cy - y + size;
        }
    }
}
