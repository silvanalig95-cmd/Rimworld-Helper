using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How the World events page (UI/Region/WorldEventsView.cs) draws its cards from their model (World/WorldSituationsPanel.cs),
    /// in the kit's tokens and the world events' accent:
    /// <para>A running one's card. Its head: the kind's glyph, its name, a pill of where it stands (waiting on you, under way,
    /// drawing to its end) and its people's chip, then what it is and when it began, and how far along it is as dots with
    /// words (never a time left). A question waiting: a band in the colour of what needs the player soon, with the letter a
    /// click away. Then, beside each other where the card is wide enough: on the left what it is about (its start, the rest
    /// a click away), what it means for the colony and what it makes likelier or rarer as chips, and the line of what
    /// happened: a dot a step, the colony's answers in gold under their questions with what they changed as chips (up in the
    /// colour of good, down in the colour of bad, each by the game's own picture of what it names: the silver's, the wood's, the
    /// people's icon in its colour, the town's; UI/UiKitRegion.cs), the line going on dashed into what may come
    /// and how it may end; on the right where it lies (a small sketch of the region map's square, home in the middle and north
    /// up, the place on it or an arrow at its edge toward it, its words and "Show on the map"), who it concerns, and the
    /// colony's part.</para>
    /// <para>An ended one's row: the colony's part as a glyph (helped, took part, kept out), its kind's glyph, its name, the
    /// chips of what it changed and its days; a click unfolds how it ended, what came of it and where.</para>
    /// Colour says something only beside a word or a glyph; the words are in the kit's inks. Cards are measured once per
    /// width and folds; drawing makes nothing new.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class WorldEventCards
    {
        /// <summary>What goes on in the world: the world's colour (UI/UiKit.cs's tokens), for the card's edge, its glyphs, its line and its dots.</summary>
        private static Color Accent => UiKit.World;

        // ---------------- The glyphs ----------------

        private static readonly Texture2D Strife = Load("WevStrife"), Hardship = Load("WevHardship"), Trade = Load("WevTrade"), Roads = Load("WevRoads"),
            Affairs = Load("WevAffairs"), Faith = Load("WevFaith"), Land = Load("WevLand");

        internal static readonly Texture2D Helped = Load("Heart"), TookPart = Load("WevTookPart"), KeptOut = Load("WevKeptOut");

        private static Texture2D Load(string name) => ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/" + name, false);

        /// <summary>A kind of world event's glyph; the world events' own for any other.</summary>
        public static Texture2D Glyph(EventGroup g)
        {
            Texture2D t = null;
            switch (g)
            {
                case EventGroup.Strife: t = Strife; break;
                case EventGroup.Hardship: t = Hardship; break;
                case EventGroup.Trade: t = Trade; break;
                case EventGroup.Roads: t = Roads; break;
                case EventGroup.Affairs: t = Affairs; break;
                case EventGroup.Faith: t = Faith; break;
                case EventGroup.Land: t = Land; break;
            }
            return t ?? Icons.WorldEvent ?? Icons.World;
        }

        internal static Texture2D PartGlyph(EndedPart p) => p == EndedPart.Helped ? Helped ?? Icons.Heart : p == EndedPart.TookPart ? TookPart ?? Icons.Week : KeptOut;

        internal static Color PartColor(EndedPart p) => p == EndedPart.KeptOut ? UiKit.Dim : UiKit.Gold;

        internal static Texture2D StatusGlyph(EventStatus s) =>
            s == EventStatus.Waiting ? Icons.Inbox : s == EventStatus.NearEnd ? Icons.History : s == EventStatus.Away ? Icons.Away : Icons.WorldEvent;

        internal static Color StatusColor(EventStatus s) => s == EventStatus.Waiting ? UiKit.Soon : s == EventStatus.UnderWay ? UiKit.World : UiKit.Cool;

        // ---------------- Measures ----------------

        private const float Pad = 12f, Glyph0 = 36f, TitleX = Pad + Glyph0 + 12f, HeadingH = 18f, Gap = 10f, ColumnGap = 20f, ButtonH = 26f;
        /// <summary>The line: the days' column, the line itself, the words after it.</summary>
        private const float DayW = 48f, LineX = 58f, MarkX = 72f;
        private const float SketchSize = 84f, SketchInset = 8f;
        internal const float RowH = 32f, RowLabelW = 120f;

        private static readonly string[] moreWords = new string[10];

        /// <summary>"+3": how many more chips a row has than it shows (made once each).</summary>
        private static string MoreWord(int n) => n < moreWords.Length ? moreWords[n] ??= "+" + n : "+" + n;

        /// <summary>The words' width in an unfolded row: after the glyphs and the column of their small headings.</summary>
        private static float RowTextW(float w) => Mathf.Max(80f, w - 54f - RowLabelW - 12f);

        private static WorldSituationsPanel.Words W => WorldSituationsPanel.words;

        private static float H(string text, float width, GameFont font = GameFont.Small) => text.NullOrEmpty() ? 0f : LinkText.Height(text, Mathf.Max(20f, width), font);

        /// <summary>What it is about read whole (shut at first: its start shows).</summary>
        private static bool AboutOpen(WorldSituationsPanel.EventCard c, HashSet<string> opened) => opened.Contains(c.key + ":about");

        /// <summary>All of its line shown (shut at first: the newest steps show).</summary>
        private static bool AllShown(WorldSituationsPanel.EventCard c, HashSet<string> opened) => opened.Contains(c.key + ":all");

        private static void Flip(HashSet<string> opened, string key)
        {
            if (!opened.Remove(key)) opened.Add(key);
        }

        /// <summary>The fold bits a card is laid out for: what it is about opened, all of its line shown.</summary>
        private static int FoldBits(WorldSituationsPanel.EventCard c, HashSet<string> opened) => (AboutOpen(c, opened) ? 1 : 0) | (AllShown(c, opened) ? 2 : 0);

        /// <summary>A running card's height at this width, laid out again only when the width or its folds change.</summary>
        internal static float Measure(WorldSituationsPanel.EventCard c, float w, HashSet<string> opened)
        {
            int bits = FoldBits(c, opened);
            if (Mathf.Abs(c.width - w) < 0.5f && bits == c.foldsAt) return c.height;
            c.width = w;
            c.foldsAt = bits;
            WorldSituationsPanel.Fold(c, (bits & 2) != 0);
            float inner = w - 2f * Pad;
            c.twoColumns = inner >= 660f;
            float side = c.twoColumns ? Mathf.Clamp(inner * 0.34f, 250f, 330f) : inner;
            float main = c.twoColumns ? inner - side - ColumnGap : inner;

            // The head: the name's row, what it is and when, how far along; the pill and the chip under it where the card is narrow.
            c.headH = Pad + 28f + 18f + 18f + (HeadNarrow(c, w) ? 26f : 0f) + 6f;
            // A question waiting.
            c.waitingH = 0f;
            if (c.waiting != null)
            {
                float tw = inner - 40f - OpenLetterW() - 12f;
                c.waitingTextH = H(c.waitingLine, tw);
                c.waitingH = Mathf.Max(40f, c.waitingTextH + 16f) + Gap;
            }
            // What it is about, and what it means for the colony.
            bool aboutOpen = (bits & 1) != 0;
            string about = c.lead != null && !aboutOpen ? c.lead : c.about;
            c.aboutTextH = H(about, main);
            c.aboutH = c.about.NullOrEmpty() ? 0f : HeadingH + c.aboutTextH + (c.lead != null ? 20f : 0f) + Gap;
            c.forTextH = H(c.forColony, main);
            c.whileH = c.whileLasts.Count > 0 ? 16f + UiKit.Pills(0f, 0f, main, c.whileLasts, false) + 2f : 0f;
            c.forH = c.forTextH + c.whileH > 0f ? HeadingH + c.forTextH + (c.forTextH > 0f && c.whileH > 0f ? 4f : 0f) + c.whileH + Gap : 0f;
            // The line.
            float cw = main - MarkX;
            float line = HeadingH + (c.earlier > 0 || (bits & 2) != 0 && c.allMarks.Count - 1 > WorldEventsMath.LineShown ? 20f : 0f);
            foreach (var m in c.marks) line += MeasureMark(m, cw);
            if (c.coming.Count > 0)
            {
                line += 18f;
                foreach (var m in c.coming) line += MeasureMark(m, cw);
            }
            c.lineH = line + Gap;
            // Where, who, the colony's part.
            c.whereH = MeasureWhere(c, side);
            c.whoTextH = H(c.who, side);
            c.whoH = c.who.NullOrEmpty() ? 0f : HeadingH + c.whoTextH + Gap;
            c.partTextH = H(c.part, side);
            c.partH = c.part.NullOrEmpty() ? 0f : HeadingH + c.partTextH + Gap;
            c.sideH = c.whereH + c.whoH + c.partH;
            c.mainH = c.aboutH + c.forH + c.lineH;
            float body = c.twoColumns ? Mathf.Max(c.mainH, c.sideH) : c.mainH + c.sideH;
            c.height = c.headH + 8f + c.waitingH + body + Pad - Gap + 4f;
            return c.height;
        }

        private static float MeasureMark(WorldSituationsPanel.Mark m, float cw)
        {
            m.titleH = m.title.NullOrEmpty() ? 0f : H(m.title, cw);
            m.answerH = m.answer.NullOrEmpty() ? 0f : AnswerFits(m, cw) ? UiKit.PillHeight + 4f : 16f + UiKit.PillHeight + 4f;
            bool quiet = m.kind == WorldSituationsPanel.MarkKind.Note;
            m.textH = m.text.NullOrEmpty() ? 0f : H(m.text, cw, quiet ? GameFont.Tiny : GameFont.Small);
            m.noteH = m.note.NullOrEmpty() ? 0f : UiKit.PillHeight + 4f;
            m.chipsH = m.chips.Count > 0 ? UiKitRegion.ChangePills(0f, 0f, cw, m.chips, false) + 4f : 0f;
            m.h = Mathf.Max(20f, m.titleH + m.answerH + m.textH + m.noteH + m.chipsH) + (m.under ? 6f : 10f);
            return m.h;
        }

        private static bool AnswerFits(WorldSituationsPanel.Mark m, float cw) =>
            UiKit.KeptWidth(m.answerLead, GameFont.Tiny) + 6f + UiKit.PillWidth(m.answer, null, UiKit.Gold) <= cw;

        private static float MeasureWhere(WorldSituationsPanel.EventCard c, float side)
        {
            float tx = c.sketch ? SketchSize + 10f : 0f, tw = side - tx;
            c.whereTextH = H(c.whereText, tw);
            c.farTextH = H(c.farText, tw, GameFont.Tiny);
            c.mapTextH = H(c.mapText, tw, GameFont.Tiny);
            float words = c.whereTextH + (c.farTextH > 0f ? c.farTextH + 2f : 0f) + (c.mapTextH > 0f ? c.mapTextH + 2f : 0f);
            float body = Mathf.Max(c.sketch ? SketchSize : 0f, words);
            return HeadingH + body + (c.CanShow ? 6f + ButtonH : 0f) + Gap;
        }

        private static bool HeadNarrow(WorldSituationsPanel.EventCard c, float w) => w - TitleX - Pad - HeadRightW(c, w) < 200f;

        private static float HeadRightW(WorldSituationsPanel.EventCard c, float w)
        {
            float pill = UiKit.PillWidth(c.statusWord, StatusGlyph(c.status), StatusColor(c.status));
            float chip = c.people != null ? UiKit.FactionChipWidth(c.people, 22f, ChipMax(w)) + 8f : 0f;
            return pill + chip;
        }

        private static float ChipMax(float w) => Mathf.Min(220f, w * 0.3f);

        private static float OpenLetterW() => Mathf.Max(120f, UiKit.KeptWidth(W.openLetter, GameFont.Small) + 28f);

        // ---------------- A running one's card ----------------

        /// <summary>A running card, laid out by <see cref="Measure"/>; <paramref name="lit"/> as it is shown from elsewhere.</summary>
        internal static void Draw(Rect r, WorldSituationsPanel.EventCard c, bool lit, HashSet<string> opened)
        {
            UiKit.Card(r, UiKit.WithAlpha(Accent, 0.85f), lit, false);
            float x = r.x + Pad, w = r.width - 2f * Pad;
            DrawHead(r, c);
            float y = r.y + c.headH;
            UiKit.Divider(x, y, w);
            y += 8f;
            if (c.waiting != null)
            {
                DrawWaiting(new Rect(x, y, w, c.waitingH - Gap), c);
                y += c.waitingH;
            }
            float side = c.twoColumns ? Mathf.Clamp(w * 0.34f, 250f, 330f) : w;
            float main = c.twoColumns ? w - side - ColumnGap : w;
            float my = y;
            if (c.aboutH > 0f) my += DrawAbout(x, my, main, c, opened);
            if (c.forH > 0f) my += DrawFor(x, my, main, c);
            float sx = c.twoColumns ? x + main + ColumnGap : x;
            float sy = c.twoColumns ? y : my;
            if (c.twoColumns && c.sideH > 0f)
            {
                // The facts' column, on a quieter ground beside the story.
                var ground = new Rect(sx - 10f, y - 4f, side + 10f, Mathf.Max(c.sideH, 40f));
                Widgets.DrawBoxSolid(ground, UiKit.WithAlpha(UiKit.Ink, 0.025f));
                Widgets.DrawBoxSolid(new Rect(ground.x, ground.y, 1f, ground.height), UiKit.DividerColor);
            }
            if (c.whereH > 0f) sy += DrawWhere(sx, sy, side, c);
            if (c.whoH > 0f) sy += DrawText(sx, sy, side, W.who, c.who, c.whoTextH);
            if (c.partH > 0f) sy += DrawText(sx, sy, side, W.part, c.part, c.partTextH);
            if (!c.twoColumns) my = sy;
            DrawLine(x, my, main, c, opened);
        }

        private static void DrawHead(Rect r, WorldSituationsPanel.EventCard c)
        {
            float w = r.width;
            var badge = new Rect(r.x + Pad, r.y + Pad, Glyph0, Glyph0);
            UiKit.Badge(badge, c.glyph, Accent);
            TooltipHandler.TipRegion(badge, c.kindTip);
            bool narrow = HeadNarrow(c, w);
            float right = r.xMax - Pad, top = r.y + Pad + 3f;
            float ry = narrow ? r.y + Pad + 28f + 18f + 18f + 2f : top;
            float rx = narrow ? r.x + TitleX : 0f;
            // Its people's chip and the pill of where it stands: on the name's row, or on a row of their own where the card is narrow.
            float chipW = 0f;
            if (c.people != null)
            {
                float max = ChipMax(w);
                chipW = UiKit.FactionChipWidth(c.people, 22f, max);
                UiKit.FactionChip(narrow ? rx : right - chipW, ry, c.people, 22f, max, true);
                chipW += 8f;
            }
            var color = StatusColor(c.status);
            var glyph = StatusGlyph(c.status);
            float pillW = UiKit.PillWidth(c.statusWord, glyph, color);
            float px = narrow ? rx + chipW : right - chipW - pillW;
            UiKit.Pill(px, ry + (22f - UiKit.PillHeight) / 2f, c.statusWord, color, glyph, c.statusTip);
            float titleW = narrow ? r.xMax - Pad - (r.x + TitleX) : px - 10f - (r.x + TitleX);
            UiKit.LabelFit(new Rect(r.x + TitleX, r.y + Pad - 2f, Mathf.Max(40f, titleW), 30f), c.title, UiKit.Heading, GameFont.Medium);
            UiKit.LabelFit(new Rect(r.x + TitleX, r.y + Pad + 28f, w - TitleX - Pad, 18f), c.sub, UiKit.Faint, GameFont.Tiny);
            // How far along it is, in words.
            var steps = new Rect(r.x + TitleX, r.y + Pad + 46f, Mathf.Min(w - TitleX - Pad, 460f), 18f);
            UiKit.StepsLine(steps, W.phases, c.phase);
            TooltipHandler.TipRegion(steps, c.phaseTip);
        }

        private static void DrawWaiting(Rect r, WorldSituationsPanel.EventCard c)
        {
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.WithAlpha(UiKit.Soon, 0.09f), UiKit.WithAlpha(UiKit.Soon, 0.45f), SkinMath.RadiusMedium);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.WithAlpha(UiKit.Soon, 0.09f), UiKit.WithAlpha(UiKit.Soon, 0.45f), 1);
            UiKit.Icon(new Rect(r.x + 10f, r.center.y - 9f, 18f, 18f), Icons.Inbox, UiKit.Soon);
            float bw = OpenLetterW();
            float tw = r.width - 40f - bw - 12f;
            float th = c.waitingTextH;
            Words(new Rect(r.x + 36f, r.center.y - th / 2f, tw, th), c.waitingLine, UiKit.Ink);
            if (c.waiting.resolved) return;
            if (UiKit.Button(new Rect(r.xMax - bw - 8f, r.center.y - ButtonH / 2f, bw, ButtonH), W.openLetter, ButtonKind.Primary, true, W.openLetterTip))
                c.waiting.OpenLetter();
        }

        private static float Heading(float x, float y, float w, string text)
        {
            UiKit.LabelFit(new Rect(x, y, w, HeadingH), text, UiKit.Heading, GameFont.Tiny);
            return HeadingH;
        }

        private static float DrawAbout(float x, float y, float w, WorldSituationsPanel.EventCard c, HashSet<string> opened)
        {
            y += Heading(x, y, w, W.about);
            bool open = AboutOpen(c, opened);
            string about = c.lead != null && !open ? c.lead : c.about;
            Words(new Rect(x, y, w, c.aboutTextH), about, UiKit.Ink);
            y += c.aboutTextH;
            if (c.lead != null)
            {
                string label = open ? W.readLess : W.readAll;
                if (QuietLink(new Rect(x, y + 2f, UiKit.KeptWidth(label, GameFont.Tiny) + 8f, 18f), label)) Flip(opened, c.key + ":about");
            }
            return c.aboutH;
        }

        private static float DrawFor(float x, float y, float w, WorldSituationsPanel.EventCard c)
        {
            y += Heading(x, y, w, W.forColony);
            if (c.forTextH > 0f)
            {
                Words(new Rect(x, y, w, c.forTextH), c.forColony, UiKit.Ink);
                y += c.forTextH + (c.whileH > 0f ? 4f : 0f);
            }
            if (c.whileH > 0f)
            {
                var label = new Rect(x, y, w, 16f);
                UiKit.LabelFit(label, W.whileLasts, UiKit.Faint, GameFont.Tiny);
                if (!c.whileTip.NullOrEmpty()) TooltipHandler.TipRegion(label, c.whileTip);
                UiKit.Pills(x, y + 16f, w, c.whileLasts);
            }
            return c.forH;
        }

        private static float DrawText(float x, float y, float w, string head, string text, float textH)
        {
            y += Heading(x, y, w, head);
            Words(new Rect(x, y, w, textH), text, UiKit.Ink);
            return HeadingH + textH + Gap;
        }

        /// <summary>A small word that does something (read all, earlier steps): link ink, its line solid under the mouse.</summary>
        private static bool QuietLink(Rect r, string label)
        {
            bool over = Mouse.IsOver(r);
            UiKit.LabelFit(r, label, over ? UiKit.LinkHot : UiKit.Link, GameFont.Tiny);
            LinkText.Underline(r.x, r.y + r.height - 3f, Mathf.Max(0f, r.width - 8f), over);
            if (!Widgets.ButtonInvisible(r, false)) return false;
            Cards.Click();
            return true;
        }

        // ---------------- Where ----------------

        private static float DrawWhere(float x, float y, float w, WorldSituationsPanel.EventCard c)
        {
            float top = y;
            y += Heading(x, y, w, W.where);
            float tx = x, tw = w;
            if (c.sketch)
            {
                DrawSketch(new Rect(x, y, SketchSize, SketchSize), c);
                tx += SketchSize + 10f;
                tw -= SketchSize + 10f;
            }
            float ty = y;
            Words(new Rect(tx, ty, tw, c.whereTextH), c.whereText, UiKit.Ink);
            ty += c.whereTextH;
            if (c.farTextH > 0f)
            {
                Words(new Rect(tx, ty + 2f, tw, c.farTextH), c.farText, UiKit.Faint, GameFont.Tiny);
                ty += c.farTextH + 2f;
            }
            if (c.mapTextH > 0f) Words(new Rect(tx, ty + 2f, tw, c.mapTextH), c.mapText, UiKit.Dim, GameFont.Tiny);
            if (c.CanShow)
            {
                float by = top + c.whereH - Gap - ButtonH;
                float bw = Mathf.Min(w, UiKit.KeptWidth(W.showOnMap, GameFont.Small) + 28f);
                if (UiKit.Button(new Rect(x, by, bw, ButtonH), W.showOnMap, ButtonKind.Normal, true, c.tip))
                    Cards.ShowOnMap(c.place, UiKit.WorldColor);
            }
            return c.whereH;
        }

        /// <summary>
        /// The small sketch of the region map's square: its edge, the cross through home and north marked; home a gold dot
        /// in the middle; the place a dot in the world's colour where the map has it, or, past the map, an arrow at the
        /// square's edge toward it with a dotted line from home.
        /// </summary>
        private static void DrawSketch(Rect r, WorldSituationsPanel.EventCard c)
        {
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Ground, UiKit.Edge, SkinMath.RadiusMedium);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.Ground, UiKit.CardBorder, 1);
            var mid = r.center;
            var faint = UiKit.WithAlpha(UiKit.Ink, 0.08f);
            Widgets.DrawBoxSolid(new Rect(r.x + SketchInset, mid.y, r.width - 2f * SketchInset, 1f), faint);
            Widgets.DrawBoxSolid(new Rect(mid.x, r.y + SketchInset, 1f, r.height - 2f * SketchInset), faint);
            UiKit.LabelFit(new Rect(mid.x - 6f, r.y - 1f, 12f, 12f), "N", UiKit.Dim, GameFont.Tiny, TextAnchor.MiddleCenter);
            bool inside = WorldEventsMath.SketchPoint(c.px, c.py, c.half, r.width, SketchInset, out double sx, out double sy);
            var at = new Vector2(r.x + (float)sx, r.y + (float)sy);
            if (!inside)
            {
                // Dotted from home to the edge, then the arrow there.
                var d = at - mid;
                float len = d.magnitude;
                if (len > 1f)
                {
                    var dir = d / len;
                    for (float s = 8f; s < len - 10f; s += 6f)
                    {
                        var p = mid + dir * s;
                        Widgets.DrawBoxSolid(new Rect(p.x - 1f, p.y - 1f, 2f, 2f), UiKit.WithAlpha(Accent, 0.7f));
                    }
                }
                var disc = new Rect(at.x - 9f, at.y - 9f, 18f, 18f);
                UiKit.DiscFill(disc, UiKit.Ground);
                UiKit.RingDraw(disc, Accent);
                if (Event.current.type == EventType.Repaint && Icons.Forward != null)
                {
                    var old = GUI.matrix;
                    UI.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, at);
                    UiKit.Icon(disc.ContractedBy(4f), Icons.Forward, Accent);
                    GUI.matrix = old;
                }
            }
            else
            {
                var dot = new Rect(at.x - 5f, at.y - 5f, 10f, 10f);
                UiKit.DiscFill(dot.ExpandedBy(2f), UiKit.Ground);
                UiKit.DiscFill(dot, Accent);
            }
            var home = new Rect(mid.x - 4f, mid.y - 4f, 8f, 8f);
            UiKit.DiscFill(home.ExpandedBy(2f), UiKit.Ground);
            UiKit.DiscFill(home, UiKit.Gold);
            TooltipHandler.TipRegion(r, W.sketchTip);
        }

        /// <summary>Words already measured, drawn in their rect: with links through LinkText, else as a plain label (nothing measured again).</summary>
        private static void Words(Rect r, string text, Color color, GameFont font = GameFont.Small)
        {
            if (text.NullOrEmpty()) return;
            if (LinkTextMath.HasMarks(text))
            {
                LinkText.Draw(r, text, color, font);
                return;
            }
            var old = Text.Font;
            Text.Font = font;
            GUI.color = color;
            Widgets.Label(r, text);
            GUI.color = Color.white;
            Text.Font = old;
        }

        // ---------------- The line ----------------

        private static void DrawLine(float x, float y, float w, WorldSituationsPanel.EventCard c, HashSet<string> opened)
        {
            y += Heading(x, y, w, W.happened);
            bool all = AllShown(c, opened);
            if (c.earlier > 0 || all && c.allMarks.Count - 1 > WorldEventsMath.LineShown)
            {
                string label = all ? W.fewer : c.earlierLabel;
                if (QuietLink(new Rect(x + MarkX, y, UiKit.KeptWidth(label, GameFont.Tiny) + 8f, 18f), label)) Flip(opened, c.key + ":all");
                if (!all) TooltipHandler.TipRegion(new Rect(x + MarkX, y, 160f, 18f), W.earlierTip);
                y += 20f;
            }
            float lx = x + LineX, cx = x + MarkX, cw = w - MarkX;
            // The line through the dots of what happened, solid; on into what may come, dashed.
            float first = y + 8f, last = first;
            float my = y;
            for (int i = 0; i < c.marks.Count; i++)
            {
                if (i == c.marks.Count - 1) last = my + 8f;
                my += c.marks[i].h;
            }
            Widgets.DrawBoxSolid(new Rect(lx - 1f, first, 2f, Mathf.Max(0f, last - first)), UiKit.WithAlpha(Accent, 0.45f));
            if (c.coming.Count > 0)
            {
                float end = my + 18f;
                foreach (var m in c.coming) end += m.h;
                end -= c.coming[c.coming.Count - 1].h - 8f;
                for (float s = last + 6f; s < end - 4f; s += 7f)
                    Widgets.DrawBoxSolid(new Rect(lx - 1f, s, 2f, Mathf.Min(4f, end - s)), UiKit.WithAlpha(Accent, 0.35f));
            }
            foreach (var m in c.marks)
            {
                DrawMark(x, lx, cx, y, cw, m);
                y += m.h;
            }
            if (c.coming.Count == 0) return;
            UiKit.LabelFit(new Rect(cx, y, cw, 18f), W.mayEnd, UiKit.Heading, GameFont.Tiny);
            y += 18f;
            foreach (var m in c.coming)
            {
                DrawMark(x, lx, cx, y, cw, m);
                y += m.h;
            }
        }

        private static void DrawMark(float x, float lx, float cx, float y, float cw, WorldSituationsPanel.Mark m)
        {
            // Its day in the column before the line.
            if (m.dayShown) UiKit.LabelFit(new Rect(x, y, DayW, 18f), m.day, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            DrawDot(new Vector2(lx, y + 8f), m);
            float my = y;
            if (m.titleH > 0f)
            {
                Words(new Rect(cx, my, cw, m.titleH), m.title, m.kind == WorldSituationsPanel.MarkKind.Began ? UiKit.Heading : UiKit.Ink);
                my += m.titleH;
            }
            if (m.answerH > 0f)
            {
                bool fits = m.answerH <= UiKit.PillHeight + 4.5f;
                float lw = UiKit.KeptWidth(m.answerLead, GameFont.Tiny);
                UiKit.LabelFit(new Rect(cx, my, Mathf.Min(cw, lw + 4f), fits ? UiKit.PillHeight : 16f), m.answerLead, UiKit.Faint, GameFont.Tiny);
                float ax = fits ? cx + lw + 6f : cx, ay = fits ? my : my + 16f;
                UiKit.Pill(ax, ay, m.answer, m.byDefault ? UiKit.Dim : UiKit.Gold, null, null, cx + cw - ax);
                my += m.answerH;
            }
            if (m.textH > 0f)
            {
                bool quiet = m.kind == WorldSituationsPanel.MarkKind.Note;
                var ink = m.kind == WorldSituationsPanel.MarkKind.Ending ? UiKit.Ink : quiet ? UiKit.Dim : UiKit.Faint;
                Words(new Rect(cx, my, cw, m.textH), m.text, ink, quiet ? GameFont.Tiny : GameFont.Small);
                my += m.textH;
            }
            if (m.noteH > 0f)
            {
                UiKit.Pill(cx, my + 2f, m.note, UiKit.Danger, Icons.Warning);
                my += m.noteH;
            }
            // What it changed: each by the game's own picture of it (the silver's, the wood's, the people's icon, the town's), its amount up or down.
            if (m.chipsH > 0f) UiKitRegion.ChangePills(cx, my + 2f, cw, m.chips);
        }

        /// <summary>
        /// A step's dot: when it began, filled in the world's colour; a letter, a ring; a message, a small dot; a question, a
        /// ring in the colour of what needs the player soon while it waits; the colony's answer, gold (quiet when nobody
        /// answered, the colour of danger when its gamble went wrong); what may come, quiet rings.
        /// </summary>
        private static void DrawDot(Vector2 at, WorldSituationsPanel.Mark m)
        {
            var big = new Rect(at.x - 5f, at.y - 5f, 10f, 10f);
            var ground = UiKit.OwnLook ? UiKit.Raised : UiKit.CardFill;
            switch (m.kind)
            {
                case WorldSituationsPanel.MarkKind.Began:
                    UiKit.DiscFill(big.ExpandedBy(3f), ground);
                    UiKit.DiscFill(big.ExpandedBy(1f), Accent);
                    break;
                case WorldSituationsPanel.MarkKind.Message:
                    UiKit.DiscFill(big.ContractedBy(1f), ground);
                    UiKit.DiscFill(big.ContractedBy(2f), UiKit.WithAlpha(Accent, 0.8f));
                    break;
                case WorldSituationsPanel.MarkKind.Answer:
                    UiKit.DiscFill(big.ExpandedBy(2f), ground);
                    UiKit.DiscFill(big, m.wrong ? UiKit.Danger : m.byDefault ? UiKit.Dim : UiKit.Gold);
                    break;
                case WorldSituationsPanel.MarkKind.Note:
                case WorldSituationsPanel.MarkKind.Coming:
                case WorldSituationsPanel.MarkKind.Ending:
                    UiKit.DiscFill(big.ExpandedBy(2f), ground);
                    UiKit.RingDraw(big, m.kind == WorldSituationsPanel.MarkKind.Ending ? UiKit.Faint : UiKit.Dim);
                    break;
                default:
                    UiKit.DiscFill(big.ExpandedBy(2f), ground);
                    UiKit.RingDraw(big, m.open ? UiKit.Soon : Accent);
                    if (m.open) UiKit.RingDraw(big.ExpandedBy(3f), UiKit.WithAlpha(UiKit.Soon, 0.5f));
                    break;
            }
        }

        // ---------------- An ended one's row ----------------

        /// <summary>An ended one's row: its height, folded or open, measured again only when the width or its fold changes.</summary>
        internal static float MeasureRow(WorldSituationsPanel.EventCard c, float w, bool open)
        {
            int bits = open ? 1 : 0;
            if (Mathf.Abs(c.width - w) < 0.5f && bits == c.foldsAt) return c.height;
            c.width = w;
            c.foldsAt = bits;
            if (!open)
            {
                c.height = RowH;
                return c.height;
            }
            float tw = RowTextW(w);
            c.howH = Mathf.Max(18f, H(c.how, tw));
            c.cameH = Mathf.Max(18f, H(c.cameOf, tw));
            c.whereTextH = Mathf.Max(18f, H(c.whereText, tw));
            c.openH = 4f + c.howH + 6f + c.cameH + 6f + c.whereTextH + (c.CanShow ? 6f + ButtonH : 0f) + 10f;
            c.height = RowH + c.openH;
            return c.height;
        }

        /// <summary>An ended one's row; returns true when its fold was clicked.</summary>
        internal static bool DrawRow(Rect r, WorldSituationsPanel.EventCard c, bool open, int index)
        {
            var head = new Rect(r.x, r.y, r.width, RowH);
            if (open) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Ink, 0.03f));
            UiKit.Zebra(head, index);
            UiKit.RowHover(head);
            // The colony's part, then the kind, then its name.
            var part = new Rect(r.x + 8f, head.center.y - 8f, 16f, 16f);
            UiKit.Icon(part, PartGlyph(c.ended), PartColor(c.ended));
            TooltipHandler.TipRegion(part, c.partWord);
            var kind = new Rect(r.x + 30f, head.center.y - 8f, 16f, 16f);
            UiKit.Icon(kind, c.glyph, UiKit.WithAlpha(Accent, 0.85f));
            TooltipHandler.TipRegion(kind, c.kindTip);
            // On the right: the caret, its days, the chips of what it changed (as many as fit).
            float right = r.xMax - 6f;
            var caret = new Rect(right - 12f, head.center.y - 5f, 10f, 10f);
            UiKit.Icon(caret, open ? TexButton.Collapse : TexButton.Reveal, UiKit.Dim);
            right -= 20f;
            float dw = UiKit.KeptWidth(c.sub, GameFont.Tiny) + 4f;
            var days = new Rect(right - dw, head.y, dw, RowH);
            UiKit.LabelFit(days, c.sub, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
            TooltipHandler.TipRegion(days, c.statusTip);
            right -= dw + 10f;
            float nameX = r.x + 54f;
            float minName = Mathf.Min(220f, UiKit.KeptWidth(c.title, GameFont.Small) + 8f);
            // As many chips as fit before the name's least room, in their order, then how many more there are.
            float room = right - (nameX + minName), used = 0f;
            int shown = 0;
            for (int i = 0; i < c.chips.Count; i++)
            {
                var p = c.chips[i];
                float pw = UiKitRegion.ChangeWidth(p) + 4f;
                if (used + pw > room) break;
                used += pw;
                shown++;
            }
            string more = shown < c.chips.Count ? MoreWord(c.chips.Count - shown) : null;
            if (more != null && used + UiKit.PillWidth(more) + 4f > room) more = null;
            if (more != null) used += UiKit.PillWidth(more) + 4f;
            float cx = right - used;
            float px = cx;
            for (int i = 0; i < shown; i++)
            {
                var p = c.chips[i];
                px += UiKitRegion.ChangePill(px, head.center.y - UiKit.PillHeight / 2f, p) + 4f;
            }
            if (more != null) UiKit.Pill(px, head.center.y - UiKit.PillHeight / 2f, more, UiKit.Faint, null, W.moreChipsTip);
            UiKit.LabelFit(new Rect(nameX, head.y, Mathf.Max(20f, cx - 6f - nameX), RowH), c.title, UiKit.Ink);
            bool clicked = Widgets.ButtonInvisible(new Rect(r.x, head.y, cx - r.x, RowH), false) || Widgets.ButtonInvisible(new Rect(days.x, head.y, r.xMax - days.x, RowH), false);
            if (!open) return clicked;
            // Unfolded: how it ended, what came of it, where; each under its word on the left.
            float lx = nameX, x = nameX + RowLabelW, w = RowTextW(r.width), y = r.y + RowH + 4f;
            UiKit.LabelFit(new Rect(lx, y, RowLabelW - 8f, 18f), W.ended, UiKit.Heading, GameFont.Tiny);
            Words(new Rect(x, y, w, c.howH), c.how, UiKit.Ink);
            y += c.howH + 6f;
            UiKit.LabelFit(new Rect(lx, y, RowLabelW - 8f, 18f), W.cameOf, UiKit.Heading, GameFont.Tiny);
            Words(new Rect(x, y, w, c.cameH), c.cameOf, UiKit.Ink);
            y += c.cameH + 6f;
            UiKit.LabelFit(new Rect(lx, y, RowLabelW - 8f, 18f), W.where, UiKit.Heading, GameFont.Tiny);
            Words(new Rect(x, y, w, c.whereTextH), c.whereText, UiKit.Faint);
            y += c.whereTextH;
            if (c.CanShow)
            {
                float bw = Mathf.Min(w, UiKit.KeptWidth(W.showOnMap, GameFont.Small) + 28f);
                if (UiKit.Button(new Rect(x, y + 6f, bw, ButtonH), W.showOnMap, ButtonKind.Normal, true, c.tip))
                    Cards.ShowOnMap(c.place, UiKit.WorldColor);
            }
            return clicked;
        }
    }
}
