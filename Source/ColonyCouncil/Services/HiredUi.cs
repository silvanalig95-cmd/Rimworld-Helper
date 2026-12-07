using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// How the colony's hired work looks in its windows (the player's rule since 3 December 2026, "Looks matter": the game's
    /// own icons beside what they name, distinct forms for what is compared or tracked): money as a chip with the silver's
    /// own icon, goods by their own icon, the spoils by their mark; each people by its icon in its colour; a band as small
    /// portraits; where a request or contract stands as a pill; how likely an answer is as three dots; a price as a small
    /// stacked bar of what it is made of; spirits and a term as bars. Rimfolk's UiKit tokens throughout.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class HiredUi
    {
        /// <summary>The board's icon (a promise kept, a contract).</summary>
        public static Texture2D BoardIcon => Icons.Promise ?? Icons.Defenses;

        public static Texture2D GuardsIcon => Icons.Defenses ?? Icons.CatDefense;

        public static Texture2D EscortIcon => Icons.Away ?? Icons.Visitor;

        public static Texture2D BountyIcon => Icons.Raid;

        /// <summary>The colony's own people for hire (Services/Lend*.cs): the colony's people.</summary>
        public static Texture2D LendIcon => Icons.People ?? Icons.Away;

        public static Texture2D KindIcon(HiredWork k) =>
            k == HiredWork.Lend ? LendIcon : k == HiredWork.Guards ? GuardsIcon : k == HiredWork.Escort ? EscortIcon : HandsMath.IsHands(k) ? HandsUi.KindIcon(k) ?? BoardIcon
            : HiredWorldMath.IsWorld(k) ? WorldBoard.KindIcon(k) ?? BoardIcon : BountyIcon;

        // ================= Money and goods =================

        /// <summary>The icon of a thing (the silver's, a good's), or null when it has none the game can draw.</summary>
        public static Texture2D IconOf(ThingDef def)
        {
            if (def == null) return null;
            try
            {
                var t = def.uiIcon;
                return t == null || t == BaseContent.BadTex ? null : t;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static float ChipHeight => 22f;

        /// <summary>
        /// A price as a chip: the thing's own icon (silver, the goods), the amount in ink and what it is for after it in faint
        /// ink ("a day"). The spoils: their mark and words. Returns the width used.
        /// </summary>
        public static float Coin(float x, float y, ServicePay pay, int silver, string goods, int count, string per = null, string tip = null, float maxWidth = 260f)
        {
            ThingDef def = pay == ServicePay.Goods ? PlayCarry.DefOf(goods, null) : pay == ServicePay.Silver ? ThingDefOf.Silver : null;
            if (pay == ServicePay.Share) return Chip(x, y, HandsUi.HarvestIcon, Color.white, Hands.W("CC_Work_Price_Share"), per, tip, maxWidth);
            string amount = pay == ServicePay.Spoils ? Services.W("CC_Svc_Coin_Spoils") : pay == ServicePay.Goods ? count + " " + (def?.label ?? goods ?? "?") : silver.ToString();
            return Chip(x, y, pay == ServicePay.Spoils ? BountyIcon : IconOf(def), pay == ServicePay.Spoils ? UiKit.Faint : Color.white, amount, per, tip, maxWidth);
        }

        /// <summary>A silver chip: the silver's icon and the amount, with what it is for after it.</summary>
        public static float Silver(float x, float y, int silver, string per = null, string tip = null, float maxWidth = 260f) =>
            Chip(x, y, IconOf(ThingDefOf.Silver), Color.white, silver.ToString(), per, tip, maxWidth);

        public static float CoinWidth(ServicePay pay, int silver, string goods, int count, string per = null, float maxWidth = 260f)
        {
            var def = pay == ServicePay.Goods ? PlayCarry.DefOf(goods, null) : null;
            string amount = pay == ServicePay.Spoils ? Services.W("CC_Svc_Coin_Spoils") : pay == ServicePay.Goods ? count + " " + (def?.label ?? goods ?? "?") : silver.ToString();
            return ChipWidth(amount, per, maxWidth);
        }

        /// <summary>A chip's width: its icon, its main words in the small font, what follows in the tiny one (the widths kept, not measured each frame).</summary>
        private static float ChipWidth(string main, string per, float maxWidth)
        {
            float w = ChipHeight + 6f + UiKit.KeptWidth(main ?? "", GameFont.Small);
            if (!per.NullOrEmpty()) w += 4f + UiKit.KeptWidth(per, GameFont.Tiny);
            return Mathf.Min(maxWidth, w + 8f);
        }

        /// <summary>
        /// A kind of hired work's icon tint: the game's own pictures (a wall, the harvest designator, medicine) in their own
        /// colours, as on their tiles; Rimfolk's glyphs in the heading's colour. Quieter by <paramref name="alpha"/> (lately's rows).
        /// </summary>
        public static Color KindTint(HiredWork k, float alpha = 1f) => UiKit.WithAlpha(HandsMath.IsHands(k) ? Color.white : UiKit.Heading, alpha);

        /// <summary>An icon chip: a frame, the icon, the main words in ink, what follows in faint ink. Returns its width.</summary>
        public static float Chip(float x, float y, Texture2D icon, Color iconColor, string main, string per = null, string tip = null, float maxWidth = 260f)
        {
            float w = ChipWidth(main, per, maxWidth);
            var r = new Rect(x, y, w, ChipHeight);
            // The frame as the kit's other chips draw theirs: rounded and raised in Rimfolk's look, the game's box in its own.
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Raised, UiKit.Edge, SkinMath.RadiusSmall);
            else Widgets.DrawBoxSolidWithOutline(r, UiKit.CardFill, UiKit.CardBorder, 1);
            float tx = x + 4f;
            if (icon != null)
            {
                GUI.color = iconColor;
                GUI.DrawTexture(new Rect(tx, y + 2f, ChipHeight - 4f, ChipHeight - 4f), icon);
                GUI.color = Color.white;
            }
            tx += ChipHeight - 1f;
            var old = Text.Font;
            Text.Font = GameFont.Small;
            float mw = UiKit.KeptWidth(main ?? "", GameFont.Small);
            UiKit.LabelFit(new Rect(tx, y, Mathf.Min(mw + 2f, r.xMax - tx - 2f), ChipHeight), main, UiKit.Ink, GameFont.Small);
            tx += mw + 4f;
            if (!per.NullOrEmpty() && tx < r.xMax - 6f) UiKit.LabelFit(new Rect(tx, y + 1f, r.xMax - tx - 2f, ChipHeight), per, UiKit.Faint, GameFont.Tiny);
            Text.Font = old;
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return w;
        }

        // ================= Peoples and bands =================

        /// <summary>A people by its icon in its colour and its name (a link to its card). Returns the width used.</summary>
        public static float People(float x, float y, Faction f, float maxWidth = 240f) =>
            f == null ? Chip(x, y, Icons.Visitor, UiKit.Faint, Services.W("CC_Svc_Anyone"), null, null, maxWidth) : UiKit.FactionChip(x, y, f, ChipHeight, maxWidth, true);

        /// <summary>
        /// The band as small portraits in a row: each ringed by how they are (the colour of good spirits, hurt, down), the dead
        /// greyed; a tooltip names each. Returns the width used.
        /// </summary>
        public static float Band(float x, float y, IEnumerable<Pawn> pawns, float size = 26f, int most = 8)
        {
            float cx = x;
            int n = 0;
            foreach (var p in pawns ?? Enumerable.Empty<Pawn>())
            {
                if (p == null) continue;
                if (n++ >= most) break;
                var r = new Rect(cx, y, size, size);
                bool dead = p.Dead;
                bool down = !dead && p.Downed;
                bool hurt = !dead && !down && (p.health?.summaryHealth?.SummaryHealthPercent ?? 1f) < 0.75f;
                var ring = dead ? UiKit.Dim : down ? UiKit.Danger : hurt ? UiKit.Soon : UiKit.Good;
                UiKit.Portrait(r, p, ring, dead ? 0.45f : 1f);
                string state = Hired.W(dead ? "CC_Hire_Band_Dead" : down ? "CC_Hire_Band_Down" : hurt ? "CC_Hire_Band_Hurt" : "CC_Hire_Band_Well");
                TooltipHandler.TipRegion(r, p.LabelShortCap + ": " + state);
                cx += size + 3f;
            }
            return cx - x;
        }

        // ================= Where it stands =================

        /// <summary>A pill for where something stands, in its colour.</summary>
        public static float Status(float x, float y, string word, Color color, string tip = null) => UiKit.Pill(x, y, word, color, null, tip);

        /// <summary>How likely an answer is as three dots (likely three, may two, unlikely one), the word on hover. Returns the width used.</summary>
        public static float Likely(float x, float y, float chance)
        {
            string word = ServiceMath.Likely(chance);
            int lit = word == "likely" ? 3 : word == "may" ? 2 : 1;
            var color = lit == 3 ? UiKit.Good : lit == 2 ? UiKit.Soon : UiKit.Faint;
            for (int i = 0; i < 3; i++)
            {
                var d = new Rect(x + i * 11f, y + 5f, 8f, 8f);
                Widgets.DrawBoxSolid(d, i < lit ? color : UiKit.WithAlpha(UiKit.Faint, 0.3f));
            }
            var r = new Rect(x, y, 33f, 18f);
            TooltipHandler.TipRegion(r, Services.W("CC_Svc_Likely_" + word));
            return 33f;
        }

        // ================= A price's parts =================

        /// <summary>
        /// A price as a small stacked bar of what it is made of, each part in its colour with its amount under it (the danger,
        /// the fighters' road pay, half again for more answers). Returns the height used.
        /// </summary>
        public static float PriceBar(float x, float y, float w, List<(string label, float amount, Color color)> parts)
        {
            float total = parts?.Sum(p => Mathf.Max(0f, p.amount)) ?? 0f;
            if (total <= 0f) return 0f;
            var bar = new Rect(x, y, w, 10f);
            Widgets.DrawBoxSolidWithOutline(bar, UiKit.MeterBack, UiKit.MeterEdge, 1);
            float bx = x + 1f;
            foreach (var p in parts)
            {
                float pw = (w - 2f) * Mathf.Max(0f, p.amount) / total;
                if (pw <= 0f) continue;
                Widgets.DrawBoxSolid(new Rect(bx, y + 1f, pw, 8f), UiKit.WithAlpha(p.color, 0.9f));
                bx += pw;
            }
            float lx = x;
            var old = Text.Font;
            Text.Font = GameFont.Tiny;
            foreach (var p in parts)
            {
                if (p.amount <= 0f) continue;
                string s = p.label + " " + Mathf.RoundToInt(p.amount);
                float sw = Text.CalcSize(s).x + 14f;
                if (lx + sw > x + w) break;
                Widgets.DrawBoxSolid(new Rect(lx, y + 18f, 8f, 8f), p.color);
                UiKit.LabelFit(new Rect(lx + 11f, y + 13f, sw - 11f, 18f), s, UiKit.Faint, GameFont.Tiny);
                lx += sw + 6f;
            }
            Text.Font = old;
            return 32f;
        }

        // ================= Spirits and the term =================

        public static Color MoraleColor(float morale)
        {
            string w = HiredMath.MoraleWord(morale);
            return w == "good" ? UiKit.Good : w == "content" ? UiKit.Cool : w == "grumbling" ? UiKit.Soon : UiKit.Danger;
        }

        /// <summary>Their spirits as a labelled bar, in words, never a number.</summary>
        public static void Morale(Rect r, float morale) =>
            UiKit.Meter(r, morale / 100f, MoraleColor(morale), Hired.W("CC_Hire_Morale_Label"), Hired.W("CC_Hire_Morale_" + HiredMath.MoraleWord(morale)), null,
                Hired.W("CC_Hire_Morale_Tip"));

        /// <summary>A season's term as a bar of how far it has gone, in words; an open-ended watch as its seasons kept.</summary>
        public static void Term(Rect r, ServiceContract c, int now)
        {
            if (c.termEnd >= 0 && c.came >= 0)
            {
                float done = Mathf.Clamp01((now - c.came) / (float)Mathf.Max(1, c.termEnd - c.came));
                string word = Hired.W("CC_Hire_Term_" + HiredMath.TermWord(c.came, c.termEnd, now));
                UiKit.Meter(r, done, UiKit.Cool, Hired.W("CC_Hire_Term_Label"), c.renewals > 0 ? word + " " + Hired.W("CC_Hire_Term_Renewed", c.renewals.Named("COUNT")) : word);
                return;
            }
            int seasons = c.came < 0 ? 0 : (now - c.came) / (HiredMath.SeasonDays * GenDate.TicksPerDay);
            UiKit.Meter(r, c.came < 0 ? 0f : ((now - c.came) % (HiredMath.SeasonDays * GenDate.TicksPerDay)) / (float)(HiredMath.SeasonDays * GenDate.TicksPerDay), UiKit.Cool,
                Hired.W("CC_Hire_Term_Label"), Hired.W("CC_Hire_Term_OpenKept", seasons.Named("COUNT")));
        }
    }
}
