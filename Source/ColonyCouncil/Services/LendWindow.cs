using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The looks the colony's people for hire share (docs/hired-work.md, "The colony's people for hire"): the work by its own
    /// icon, the danger as a coloured pill, the trip as a small bar (the road there, the days at the work, the road home), and
    /// the picker's word on how someone would do.
    /// </summary>
    public static class LendUi
    {
        /// <summary>The work as a chip: its own icon and its name. Returns the width used.</summary>
        public static float WorkChip(float x, float y, LendWork k, string per = null, float maxWidth = 240f) =>
            HiredUi.Chip(x, y, Lend.Icon(k), Color.white, Lend.Title(k), per, null, maxWidth);

        public static float DangerPill(float x, float y, LendDanger d) =>
            UiKit.Pill(x, y, Lend.DangerWord(d), Lend.DangerColor(d), null, Lend.W("CC_Lend_Danger_Tip_" + d));

        /// <summary>
        /// The trip as a bar of three parts: the road there and back faint, the days at the work in the work's colour; how far
        /// they are through it, when it runs, as a lighter fill and a mark (no days counted in words). Mending has no road.
        /// </summary>
        public static void DaysBar(Rect r, float road, int days, float done = -1f)
        {
            float total = Mathf.Max(0.5f, road * 2f + days);
            Widgets.DrawBoxSolidWithOutline(r, UiKit.MeterBack, UiKit.MeterEdge, 1);
            var inner = r.ContractedBy(1f);
            float rw = inner.width * road / total, dw = inner.width * days / total;
            var roadColor = UiKit.WithAlpha(UiKit.Faint, 0.45f);
            if (rw > 0f) Widgets.DrawBoxSolid(new Rect(inner.x, inner.y, rw, inner.height), roadColor);
            Widgets.DrawBoxSolid(new Rect(inner.x + rw, inner.y, dw, inner.height), UiKit.WithAlpha(UiKit.Cool, 0.85f));
            if (rw > 0f) Widgets.DrawBoxSolid(new Rect(inner.x + rw + dw, inner.y, inner.width - rw - dw, inner.height), roadColor);
            // A notch for each day at the work.
            for (int d = 1; d < days; d++)
                Widgets.DrawBoxSolid(new Rect(inner.x + rw + dw * d / days, inner.y + 1f, 1f, inner.height - 2f), UiKit.WithAlpha(UiKit.Ground, 0.5f));
            if (done >= 0f)
            {
                float dx = inner.x + inner.width * Mathf.Clamp01(done);
                Widgets.DrawBoxSolid(new Rect(inner.x, inner.y, dx - inner.x, inner.height), UiKit.WithAlpha(UiKit.Gold, 0.3f));
                Widgets.DrawBoxSolid(new Rect(dx - 1f, r.y - 2f, 2f, r.height + 4f), UiKit.Gold);
            }
            TooltipHandler.TipRegion(r, road > 0f
                ? Lend.W("CC_Lend_DaysBar_Tip", road.ToString("0.#").Named("ROAD"), days.Named("DAYS"))
                : Lend.W("CC_Lend_DaysBar_Tip_Here", days.Named("DAYS")));
        }

        /// <summary>The bar with its words under it: "1.5 days' road · 5 days at the work · 1.5 days' road". Returns the height used.</summary>
        public static float DaysBarWithWords(float x, float y, float w, float road, int days, float done = -1f)
        {
            DaysBar(new Rect(x, y, w, 12f), road, days, done);
            string words = road > 0f
                ? Lend.W("CC_Lend_DaysBar_Words", road.ToString("0.#").Named("ROAD"), days.Named("DAYS"))
                : Lend.W("CC_Lend_DaysBar_Words_Here", days.Named("DAYS"));
            UiKit.LabelFit(new Rect(x, y + 13f, w, 18f), words, UiKit.Faint, GameFont.Tiny);
            return 32f;
        }

        /// <summary>The picker's word for someone: likely good work, fair work, may fall short.</summary>
        public static float LikelyPill(float x, float y, int skill, int hoped)
        {
            int l = LendMath.Likely(skill, hoped);
            string word = Lend.W("CC_Lend_Likely_" + l);
            var color = l == 2 ? UiKit.Good : l == 1 ? UiKit.Cool : UiKit.Soon;
            return UiKit.Pill(x, y, word, color, null, Lend.W("CC_Lend_Likely_Tip", hoped.Named("HOPED")));
        }

        /// <summary>A colonist as a row: portrait, name, their skill at the work as chips. Returns the x after the chips.</summary>
        public static float PersonRow(float x, float y, Pawn p, LendWork k, float maxWidth)
        {
            UiKit.Portrait(new Rect(x, y, 36f, 36f), p, UiKit.Faint);
            float nx = x + 42f;
            UiKit.LabelFit(new Rect(nx, y, Mathf.Min(150f, maxWidth - 42f), 20f), p.LabelShortCap, UiKit.Ink);
            float cx = nx;
            var main = Lend.SkillOf(k);
            int lv = main != null ? p.skills?.GetSkill(main)?.Level ?? 0 : 0;
            if (main != null) cx += HandsUi.SkillChip(cx, y + 18f, main, lv, null, 150f) + 4f;
            var or = Lend.OrSkillOf(k);
            if (or != null) cx += HandsUi.SkillChip(cx, y + 18f, or, p.skills?.GetSkill(or)?.Level ?? 0, null, 130f) + 4f;
            return Mathf.Max(cx, nx + 150f);
        }

        /// <summary>A heading with its rule under it, as the hire windows have them.</summary>
        public static float Heading(float y, float w, string text)
        {
            Text.Font = GameFont.Small;
            GUI.color = UiKit.HeaderColor;
            Widgets.Label(new Rect(0f, y, w, 24f), text);
            GUI.color = Color.white;
            Widgets.DrawBoxSolid(new Rect(0f, y + 23f, w, 1f), UiKit.DividerColor);
            return y + 28f;
        }
    }

    /// <summary>
    /// Who goes (a people's ask, Services/LendLetter.cs): the ask at the top (their people by icon and colour, the work, the
    /// danger, the trip as a bar, the pay in silver or their goods by its icon), then each of the colony's grown people with
    /// their portrait, their skill at the work and a word on how they would do, greyed with why not; the hands that stay home.
    /// </summary>
    public class Dialog_LendPick : FramedWindow
    {
        private readonly ServiceRequest request;
        private readonly ChoiceLetter_LendAsk letter;
        private readonly List<Pawn> picked = new List<Pawn>();
        private ServicePay pay = ServicePay.Silver;
        private Vector2 scroll;
        private float viewH = 600f;
        private List<Pawn> all = new List<Pawn>();
        private float listedAt = -10f;

        protected override string FrameTitle => Lend.W("CC_Lend_Pick_Title", Lend.Title(request?.lend?.work ?? LendWork.Doctor).Named("WORK"));

        protected override Texture2D FrameIcon => Lend.Icon(request?.lend?.work ?? LendWork.Doctor);

        public Dialog_LendPick(ServiceRequest request, ChoiceLetter_LendAsk letter) : base("LendPick")
        {
            this.request = request;
            this.letter = letter;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(640f, UI.screenWidth - 40f), Mathf.Min(760f, UI.screenHeight - 40f));

        private ServiceOffer Offer => request?.offers.FirstOrDefault();

        private void List()
        {
            if (Time.realtimeSinceStartup - listedAt < 1f && Time.realtimeSinceStartup >= listedAt) return;
            listedAt = Time.realtimeSinceStartup;
            var k = request.lend.work;
            all = request.home?.mapPawns?.FreeColonistsSpawned.Where(p => p != null && p.IsFreeNonSlaveColonist && p.DevelopmentalStage.Adult())
                      .OrderBy(p => Lend.CantGo(p, request.home, k, request) == null ? 0 : 1).ThenByDescending(p => Lend.Level(p, k)).ToList()
                  ?? new List<Pawn>();
            picked.RemoveAll(p => Lend.CantGo(p, request.home, k, request) != null);
        }

        protected override void DoFramedContents(Rect inRect)
        {
            try
            {
                var r = request;
                var o = Offer;
                if (r == null || !r.Live || r.lend == null || o == null)
                {
                    Close();
                    return;
                }
                List();
                float top = TitleTop(inRect, FrameTitle, 0f, 36f);
                var foot = new Rect(inRect.x, inRect.yMax - 32f, inRect.width, 32f);
                var outer = new Rect(inRect.x, top, inRect.width, foot.y - top - 8f);
                var view = new Rect(0f, 0f, outer.width - 16f, viewH);
                Widgets.BeginScrollView(outer, ref scroll, view);
                float w = view.width, y = 0f;
                try
                {
                    y = Ask(r, o, y, w) + 10f;
                    y = Who(r, y, w);
                }
                finally
                {
                    viewH = Mathf.Max(y + 4f, 100f);
                    Widgets.EndScrollView();
                }
                string why = Lend.AcceptWhyNot(r, o, pay, picked);
                if (UiKit.ActButton(new Rect(foot.xMax - 220f, foot.y, 220f, 30f), Lend.W("CC_Lend_Pick_Send", picked.Count.Named("COUNT")), why, Lend.W("CC_Lend_Pick_Send_Tip")))
                    Send(r, o);
                if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CancelButton".Translate(), null)) Close();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: the picker", e);
                Close();
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        /// <summary>The ask as a card: their people and town, the work, the danger, the trip, and the pay in each coin they offer.</summary>
        private float Ask(ServiceRequest r, ServiceOffer o, float y, float w)
        {
            var t = r.lend;
            var ways = Services.Ways(o).Where(p => p == ServicePay.Silver || p == ServicePay.Goods).ToList();
            float h = 128f + ways.Count * 30f;
            var card = new Rect(0f, y, w, h);
            UiKit.Card(card, r.to?.Color, false, false);
            float x = card.x + 12f, cy = card.y + 10f;
            x += HiredUi.People(x, cy, r.to, 260f) + 8f;
            if (!t.townName.NullOrEmpty()) UiKit.LabelFit(new Rect(x, cy, w - x - 12f, 22f), Lend.W(LendMath.Here(t.work) ? "CC_Lend_Pick_AtCamp" : "CC_Lend_Pick_AtTown",
                t.townName.Named("TOWN")), UiKit.Faint, GameFont.Tiny);
            cy += 30f;
            float px = card.x + 12f;
            px += LendUi.WorkChip(px, cy, t.work, Lend.Who(t.work, t.wanted, Peoples.AgeOf(r.to))) + 8f;
            px += LendUi.DangerPill(px, cy + 2f, t.danger) + 8f;
            if (t.enemy != null) UiKit.LabelFit(new Rect(px, cy, card.xMax - px - 12f, 22f), Lend.W("CC_Lend_Ask_Enemy", Services.People(t.enemy).Named("ENEMY")), UiKit.Faint, GameFont.Tiny);
            cy += 30f;
            LendUi.DaysBarWithWords(card.x + 12f, cy, w - 24f, Lend.RoadOf(t, r.home), t.days);
            cy += 36f;
            int wanted = Mathf.Max(1, t.wanted);
            float share = Mathf.Clamp01(Mathf.Max(1, picked.Count) / (float)wanted);
            UiKit.LabelFit(new Rect(card.x + 12f, cy, w - 24f, 18f), Lend.W(wanted > 1 ? "CC_Lend_Pick_PayFor" : "CC_Lend_Pick_PayForOne", wanted.Named("COUNT")), UiKit.Faint, GameFont.Tiny);
            cy += 20f;
            foreach (var way in ways)
            {
                var row = new Rect(card.x + 12f, cy, w - 24f, 26f);
                bool on = pay == way;
                if (Widgets.RadioButtonLabeled(new Rect(row.x, row.y + 1f, 24f, 24f), "", on) || Widgets.ButtonInvisible(row)) pay = way;
                if (on) Widgets.DrawBoxSolid(row, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                int silver = Mathf.RoundToInt(o.silver * share), count = way == ServicePay.Goods ? Mathf.Max(1, Mathf.RoundToInt(o.count * share)) : 0;
                HiredUi.Coin(row.x + 30f, row.y + 2f, way, silver, o.goods, count, Lend.W(LendMath.Here(t.work) ? "CC_Lend_Per_Piece" : "CC_Lend_Per_Home"), null, row.width - 40f);
                cy += 30f;
            }
            return y + h;
        }

        private float Who(ServiceRequest r, float y, float w)
        {
            var t = r.lend;
            var skill = Lend.SkillOf(t.work);
            y = LendUi.Heading(y, w, Lend.W("CC_Lend_Pick_Who"));
            y += UiKit.Paragraph(0f, y, w, Lend.W("CC_Lend_Pick_WhoHow", Mathf.Max(1, t.wanted).Named("COUNT"), (skill?.label ?? "?").Named("SKILL"), t.hoped.Named("HOPED")), UiKit.Faint,
                GameFont.Tiny) + 6f;
            foreach (var p in all)
            {
                string why = Lend.CantGo(p, r.home, t.work, r);
                bool on = picked.Contains(p);
                var row = new Rect(0f, y, w, 44f);
                UiKit.Card(row, on ? UiKit.Gold : (Color?)null, on, why == null);
                Widgets.CheckboxDraw(row.x + 8f, row.y + 10f, on, why != null, 24f);
                float ex = LendUi.PersonRow(row.x + 40f, row.y + 4f, p, t.work, row.width * 0.55f);
                if (why == null)
                {
                    int lv = Lend.Level(p, t.work);
                    LendUi.LikelyPill(Mathf.Min(ex + 8f, row.xMax - 150f), row.y + 13f, lv, t.hoped);
                    if (Widgets.ButtonInvisible(row))
                    {
                        if (on) picked.Remove(p);
                        else
                        {
                            if (picked.Count >= Mathf.Max(1, t.wanted)) picked.RemoveAt(0);
                            picked.Add(p);
                        }
                    }
                }
                else
                {
                    UiKit.LabelFit(new Rect(ex + 8f, row.y + 4f, row.xMax - ex - 16f, 36f), why, UiKit.Dim, GameFont.Tiny);
                    TooltipHandler.TipRegion(row, why);
                }
                y += 48f;
            }
            if (all.Count == 0) y += UiKit.Paragraph(0f, y, w, Lend.W("CC_Lend_Why_NobodyAble"), UiKit.Faint) + 6f;
            // The hands that stay home: the colony keeps enough to run itself.
            int home = Lend.AbleGrown(r.home) - picked.Count;
            bool enough = home >= LendMath.KeepHome;
            y += 4f;
            UiKit.Icon(new Rect(0f, y + 2f, 18f, 18f), Icons.People ?? HiredUi.LendIcon, enough ? UiKit.Faint : UiKit.Danger);
            y += UiKit.Paragraph(24f, y + 2f, w - 24f, Lend.W(enough ? "CC_Lend_Pick_Home" : "CC_Lend_Pick_HomeShort", Mathf.Max(0, home).Named("COUNT"),
                LendMath.KeepHome.Named("LEAST")), enough ? UiKit.Faint : UiKit.Danger, GameFont.Tiny) + 6f;
            y += UiKit.Paragraph(0f, y, w, Lend.W(LendMath.Here(t.work) ? "CC_Lend_Pick_After_Mend" : "CC_Lend_Pick_After"), UiKit.Faint, GameFont.Tiny) + 6f;
            return y;
        }

        private void Send(ServiceRequest r, ServiceOffer o)
        {
            var going = picked.ToList();
            var c = Lend.Accept(r, o, pay, going);
            if (c == null) return;
            if (letter != null)
            {
                if (Find.LetterStack.LettersListForReading.Contains(letter)) Find.LetterStack.RemoveLetter(letter);
                letter.Answered(Lend.W("CC_Lend_Answer_Sent", string.Join(", ", going.Select(p => p.LabelShort)).Named("NAMES")), going.FirstOrDefault());
            }
            Close();
        }
    }

    /// <summary>
    /// The colony offers its own people for hire (the board's "Offer your people"): the work by its own icon, one to three of
    /// the colony's people with their portraits and skill, the days, and what to ask (less, fair, dear, each its price in
    /// silver); who would hear it and how likely each answers; how the word goes out. Posted, the word goes out as for a
    /// bounty and the offers come in over the hours (Dialog_LendOffers).
    /// </summary>
    public class Dialog_LendOut : FramedWindow
    {
        private static readonly LendWork[] Postable =
            { LendWork.Doctor, LendWork.Builder, LendWork.Smith, LendWork.Teacher, LendWork.Hunters, LendWork.CaravanGuard, LendWork.Harvest };

        private readonly Map map;
        private LendWork kind = LendWork.Builder;
        private readonly List<Pawn> picked = new List<Pawn>();
        private int days = LendMath.PostDays[1];
        private LendAsking asking = LendAsking.Fair;
        private Vector2 scroll;
        private float viewH = 900f;

        private bool dirty = true;
        private float workedAt = -10f;
        private List<Pawn> able = new List<Pawn>();
        private List<Bounties.Taker> takers = new List<Bounties.Taker>();
        private int age = 1;
        private WordWay way;
        private string wayWhy;
        private Pawn by;
        private readonly Dictionary<LendWork, int> best = new Dictionary<LendWork, int>();

        protected override string FrameTitle => Lend.W("CC_Lend_Out_Title");

        protected override Texture2D FrameIcon => HiredUi.LendIcon;

        public Dialog_LendOut(Map map) : base("LendOut")
        {
            this.map = map;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(680f, UI.screenWidth - 40f), Mathf.Min(840f, UI.screenHeight - 40f));

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            best.Clear();
            foreach (var k in Postable) best[k] = Lend.Best(map, k);
            able = Lend.Able(map, kind);
            picked.RemoveAll(p => !able.Contains(p));
            takers = Lend.Takers(map, kind, asking);
            age = takers.Count == 0 ? (int)Ages.Ours : Mathf.RoundToInt((float)takers.Average(t => Peoples.AgeOf(t.people)));
            way = Services.Means(map, null, takers, out wayWhy, out by);
        }

        /// <summary>What the colony asks for those picked, by the asking.</summary>
        private int Price(LendAsking a)
        {
            if (picked.Count == 0) return 0;
            int fair = LendMath.Price(age, picked.Select(p => Mathf.Max(0, Lend.Level(p, kind))).ToArray(), LendMath.Danger(kind), days);
            return Mathf.Max(10, Mathf.RoundToInt(fair * LendMath.AskingFactor(a) / 5f) * 5);
        }

        private string PostWhyNot()
        {
            var b = ServiceBook.Instance;
            if (b == null || map == null) return Services.W("CC_Svc_Why_NoHome");
            if (b.requests.Any(r => r != null && r.Live && r.home == map && r.kind == HiredWork.Lend && !r.unasked)) return Lend.W("CC_Lend_Why_OnePosted");
            if (picked.Count == 0) return Lend.W("CC_Lend_Why_NoneChosen");
            if (!LendMath.KeepsHands(Lend.AbleGrown(map), picked.Count)) return Lend.W("CC_Lend_Why_KeepHome", LendMath.KeepHome.Named("COUNT"));
            if (takers.Count == 0) return Lend.W("CC_Lend_Why_NobodyNear", LendMath.MaxRoadDays.Named("DAYS"));
            if (way == WordWay.None || by == null) return wayWhy ?? Services.W("CC_Svc_Why_NoCaller");
            return null;
        }

        protected override void DoFramedContents(Rect inRect)
        {
            try
            {
                if (map == null || !Find.Maps.Contains(map))
                {
                    Close();
                    return;
                }
                if (dirty || Time.realtimeSinceStartup - workedAt > 2f) Work();
                float top = TitleTop(inRect, FrameTitle, 0f, 36f);
                var foot = new Rect(inRect.x, inRect.yMax - 32f, inRect.width, 32f);
                var outer = new Rect(inRect.x, top, inRect.width, foot.y - top - 8f);
                var view = new Rect(0f, 0f, outer.width - 16f, viewH);
                Widgets.BeginScrollView(outer, ref scroll, view);
                float w = view.width, y = 0f;
                try
                {
                    y += UiKit.Paragraph(0f, y, w, Lend.W("CC_Lend_Out_Intro", LendMath.KeepHome.Named("COUNT")), UiKit.Faint, GameFont.Tiny) + 10f;
                    y = Kinds(y, w);
                    y = Who(y, w);
                    y = Days(y, w);
                    y = Asking(y, w);
                    y = Hearers(y, w);
                    y = Word(y, w);
                    y += UiKit.Paragraph(0f, y, w, Lend.W("CC_Lend_Out_After"), UiKit.Faint, GameFont.Tiny) + 6f;
                }
                finally
                {
                    viewH = Mathf.Max(y + 4f, 100f);
                    Widgets.EndScrollView();
                }
                if (UiKit.ActButton(new Rect(foot.xMax - 220f, foot.y, 220f, 30f), Lend.W("CC_Lend_Out_Post"), PostWhyNot(), Lend.W("CC_Lend_Out_Post_Tip"))) Post();
                if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CancelButton".Translate(), null)) Close();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: the offer window", e);
                Close();
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        /// <summary>The work as cards, three to a row: its icon, its name, the colony's best at it; greyed where nobody could go.</summary>
        private float Kinds(float y, float w)
        {
            y = LendUi.Heading(y, w, Lend.W("CC_Lend_Out_Work"));
            int per = w >= 520f ? 3 : 2;
            float cw = (w - (per - 1) * 8f) / per, ch = 56f;
            for (int i = 0; i < Postable.Length; i++)
            {
                var k = Postable[i];
                var r = new Rect(i % per * (cw + 8f), y + i / per * (ch + 8f), cw, ch);
                int top = best.TryGetValue(k, out int b) ? b : -1;
                bool can = top >= LendMath.LeastSkill;
                bool on = kind == k;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, can);
                UiKit.Icon(new Rect(r.x + 8f, r.y + 12f, 30f, 30f), Lend.Icon(k), can ? Color.white : UiKit.Dim);
                UiKit.LabelFit(new Rect(r.x + 44f, r.y + 6f, r.width - 50f, 22f), Lend.Title(k), can ? (on ? UiKit.Gold : UiKit.Ink) : UiKit.Dim);
                UiKit.LabelFit(new Rect(r.x + 44f, r.y + 28f, r.width - 50f, 20f),
                    can ? Lend.W("CC_Lend_Out_Best", top.Named("LEVEL"), (Lend.SkillOf(k)?.label ?? "?").Named("SKILL")) : Lend.W("CC_Lend_Out_NoneAble"), UiKit.Faint, GameFont.Tiny);
                if (can && !on && Widgets.ButtonInvisible(r))
                {
                    kind = k;
                    picked.Clear();
                    dirty = true;
                }
                if (!can) TooltipHandler.TipRegion(r, Lend.W("CC_Lend_Out_NoneAble_Tip", (Lend.SkillOf(k)?.label ?? "?").Named("SKILL"), LendMath.LeastSkill.Named("LEAST")));
            }
            return y + (Postable.Length + per - 1) / per * (ch + 8f) + 6f;
        }

        private float Who(float y, float w)
        {
            y = LendUi.Heading(y, w, Lend.W("CC_Lend_Out_Who", LendMath.MostSent.Named("COUNT")));
            if (able.Count == 0) return y + UiKit.Paragraph(0f, y, w, Lend.W("CC_Lend_Why_NobodyAble"), UiKit.Faint) + 8f;
            foreach (var p in able.Take(10))
            {
                bool on = picked.Contains(p);
                var row = new Rect(0f, y, w, 44f);
                UiKit.Card(row, on ? UiKit.Gold : (Color?)null, on, true);
                Widgets.CheckboxDraw(row.x + 8f, row.y + 10f, on, false, 24f);
                LendUi.PersonRow(row.x + 40f, row.y + 4f, p, kind, row.width - 60f);
                if (Widgets.ButtonInvisible(row))
                {
                    if (on) picked.Remove(p);
                    else
                    {
                        if (picked.Count >= LendMath.MostSent) picked.RemoveAt(0);
                        picked.Add(p);
                    }
                    dirty = true;
                }
                y += 48f;
            }
            return y + 4f;
        }

        private float Days(float y, float w)
        {
            y = LendUi.Heading(y, w, Lend.W("CC_Lend_Out_Days"));
            float x = 0f;
            foreach (int n in LendMath.PostDays)
            {
                string label = Hands.W("CC_Work_Win_Days", n.Named("DAYS"));
                float bw = Mathf.Max(90f, UiKit.ActButtonWidth(label));
                var r = new Rect(x, y, bw, 30f);
                bool on = days == n;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.LabelFit(r, label, on ? UiKit.Gold : UiKit.Ink, GameFont.Small, TextAnchor.MiddleCenter);
                if (Widgets.ButtonInvisible(r))
                {
                    days = n;
                    dirty = true;
                }
                x += bw + 6f;
            }
            return y + 36f;
        }

        /// <summary>The asking as three cards side by side, each with its price as a silver chip and how it moves the answers.</summary>
        private float Asking(float y, float w)
        {
            y = LendUi.Heading(y, w, Lend.W("CC_Lend_Out_Asking"));
            var all = new[] { LendAsking.Less, LendAsking.Fair, LendAsking.Dear };
            float cw = (w - 16f) / 3f, ch = 76f;
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                var r = new Rect(i * (cw + 8f), y, cw, ch);
                bool on = asking == a;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, true);
                UiKit.LabelFit(new Rect(r.x + 10f, r.y + 6f, r.width - 20f, 22f), Lend.W("CC_Lend_Asking_" + a), on ? UiKit.Gold : UiKit.Ink);
                HiredUi.Silver(r.x + 10f, r.y + 28f, Price(a), Lend.W("CC_Lend_Per_All"), null, r.width - 20f);
                UiKit.LabelFit(new Rect(r.x + 10f, r.y + 52f, r.width - 20f, 18f), Lend.W("CC_Lend_Asking_" + a + "_Line"), UiKit.Faint, GameFont.Tiny);
                if (!on && Widgets.ButtonInvisible(r))
                {
                    asking = a;
                    dirty = true;
                }
            }
            return y + ch + 8f;
        }

        /// <summary>Those the word would reach: each people by its icon and colour, its road, how likely it answers, what it says of the work.</summary>
        private float Hearers(float y, float w)
        {
            y = LendUi.Heading(y, w, Lend.W("CC_Lend_Out_Hearers"));
            if (takers.Count == 0) return y + UiKit.Paragraph(0f, y, w, Lend.W("CC_Lend_Why_NobodyNear", LendMath.MaxRoadDays.Named("DAYS")), UiKit.Faint) + 8f;
            foreach (var t in takers.Take(8))
            {
                float x = 0f;
                x += HiredUi.People(x, y + 2f, t.people, 230f) + 8f;
                float road = PeopleEvents2Math.RoadDays(t.tiles);
                UiKit.LabelFit(new Rect(x, y + 2f, 110f, 22f), Lend.W("CC_Lend_Out_Road", road.ToString("0.#").Named("DAYS")), UiKit.Faint, GameFont.Tiny);
                x += 114f;
                HiredUi.Likely(x, y + 4f, t.chance);
                x += 42f;
                string word = LendNames.Word(t.people, kind, out var color);
                if (word != null && x < w - 60f) UiKit.Pill(x, y + 4f, word, color, null, null, w - x);
                y += 28f;
            }
            return y + 4f;
        }

        private float Word(float y, float w)
        {
            y = LendUi.Heading(y, w, Services.W("CC_Svc_Window_Word"));
            string word = way == WordWay.None ? wayWhy : Services.W(way == WordWay.Comms ? "CC_Svc_Word_Comms" : "CC_Svc_Word_Fire", (by?.LabelShort ?? "?").Named("PAWN"),
                Services.WayWords(way, map).Named("MEANS"), PlayFire.Cost.Named("COUNT"));
            if (by != null) UiKit.PawnChip(0f, y, by, 24f, false);
            float said = UiKit.Paragraph(by != null ? 30f : 0f, y + 2f, w - 30f, word ?? "", way == WordWay.None ? UiKit.Soon : UiKit.Ink);
            return y + Mathf.Max(by != null ? 28f : 0f, said) + 6f;
        }

        private void Post()
        {
            if (PostWhyNot() != null) return;
            var t = new LendTerms
            {
                work = kind, danger = LendMath.Danger(kind), days = days, wanted = picked.Count, hoped = 0, who = picked.ToList(), asking = asking, asked = Price(asking)
            };
            var r = new ServiceRequest
            {
                kind = HiredWork.Lend, home = map, to = null, about = Lend.About(t, picked.Count, null), silver = 0, lend = t, days = days, fighters = picked.Count
            };
            if (Services.Post(r, takers)) Close();
            else dirty = true;
        }
    }

    /// <summary>
    /// The answers to the colony's offer of its people: its steps, those put forward by their faces, and each people's
    /// answer as a card (their people by icon and colour, their town and its road, the pay in silver and in their goods by
    /// its icon, each with its "Take it"); take the offer back.
    /// </summary>
    public class Dialog_LendOffers : FramedWindow
    {
        private readonly ServiceRequest request;
        private Vector2 scroll;
        private float viewH = 300f;
        private static string[] steps;

        protected override string FrameTitle => Lend.W("CC_Lend_Offers_Title", (request?.about ?? "?").Named("ABOUT"));

        protected override Texture2D FrameIcon => HiredUi.LendIcon;

        public Dialog_LendOffers(ServiceRequest request) : base("LendOffers")
        {
            this.request = request;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(620f, UI.screenWidth - 40f), Mathf.Min(600f, UI.screenHeight - 40f));

        public static string[] Steps => steps ??= new[] { Services.W("CC_Svc_Step_Sending"), Services.W("CC_Svc_Step_Out"), Services.W("CC_Svc_Step_Offers") };

        protected override void DoFramedContents(Rect inRect)
        {
            try
            {
                var r = request;
                if (r == null || !r.Live || r.lend == null)
                {
                    Close();
                    return;
                }
                float top = TitleTop(inRect, FrameTitle, 0f, 36f);
                var foot = new Rect(inRect.x, inRect.yMax - 32f, inRect.width, 32f);
                var outer = new Rect(inRect.x, top, inRect.width, foot.y - top - 8f);
                var view = new Rect(0f, 0f, outer.width - 16f, viewH);
                Widgets.BeginScrollView(outer, ref scroll, view);
                float w = view.width, y = 0f;
                var heard = r.Heard.ToList();
                y += UiKit.Steps(0f, y, w, Steps, r.stage == RequestStage.Sending ? 0 : heard.Count == 0 ? 1 : 2) + 6f;
                // Those put forward, and what they asked.
                float bx = HiredUi.Band(0f, y, r.lend.who, 28f) + 10f;
                bx += LendUi.WorkChip(bx, y + 3f, r.lend.work) + 8f;
                HiredUi.Silver(bx, y + 3f, r.lend.asked, Lend.W("CC_Lend_Asking_" + r.lend.asking), null, w - bx);
                y += 36f;
                string state = r.stage == RequestStage.Sending
                    ? Services.W("CC_Svc_State_Sending", Services.WayWords(r.way, r.home).Named("MEANS"))
                    : heard.Count == 0 ? Services.W("CC_Svc_State_Waiting", Services.People(r.to).Named("PEOPLE")) : Services.W("CC_Svc_State_Offers");
                y += UiKit.Paragraph(0f, y, w, state, UiKit.Faint, GameFont.Tiny) + 10f;
                foreach (var o in heard) y = OfferCard(r, o, y, w) + 8f;
                viewH = Mathf.Max(y + 4f, 100f);
                Widgets.EndScrollView();
                if (UiKit.ActButton(new Rect(foot.x, foot.y, 220f, 30f), Hired.W("CC_Hire_Act_TakeBack"), null, Services.W("CC_Svc_Withdraw_Tip")))
                {
                    Services.Withdraw(r);
                    Close();
                }
                if (UiKit.ActButton(new Rect(foot.xMax - 140f, foot.y, 140f, 30f), "CloseButton".Translate(), null)) Close();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: the offers window", e);
                Close();
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        private float OfferCard(ServiceRequest r, ServiceOffer o, float y, float w)
        {
            var ways = Services.Ways(o).Where(p => p == ServicePay.Silver || p == ServicePay.Goods).ToList();
            float h = 84f + ways.Count * 32f;
            var card = new Rect(0f, y, w, h);
            UiKit.Card(card, o.people?.Color, false, false);
            float x = card.x + 10f;
            x += HiredUi.People(x, card.y + 8f, o.people, 260f) + 8f;
            var town = Lend.TownOf(o.town);
            float road = PeopleEvents2Math.RoadDays(o.tiles);
            UiKit.LabelFit(new Rect(x, card.y + 8f, w - x - 10f, 22f), Lend.W("CC_Lend_Offer_Town", (town?.Name ?? "?").Named("TOWN"), road.ToString("0.#").Named("DAYS")),
                UiKit.Faint, GameFont.Tiny);
            LendUi.DaysBarWithWords(card.x + 10f, card.y + 38f, w - 20f, road, r.lend.days);
            float cy = card.y + 76f;
            foreach (var pay in ways)
            {
                HiredUi.Coin(card.x + 10f, cy, pay, o.silver, o.goods, o.count, Lend.W("CC_Lend_Per_Home"), null, w * 0.6f);
                string why = Lend.AcceptWhyNot(r, o, pay, null);
                string label = Services.W("CC_Svc_TakeIt");
                float bw = Mathf.Max(110f, UiKit.ActButtonWidth(label));
                if (UiKit.ActButton(new Rect(card.xMax - 10f - bw, cy - 2f, bw, 26f), label, why, Lend.W("CC_Lend_TakeIt_Tip")))
                {
                    if (Lend.Accept(r, o, pay, null) != null) Close();
                    break;
                }
                cy += 32f;
            }
            return y + h;
        }
    }
}
