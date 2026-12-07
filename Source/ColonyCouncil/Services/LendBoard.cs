using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The colony's own people for hire on the request board (Services/HiredBoard.cs; docs/hired-work.md, "The colony's people
    /// for hire"): two tiles (offer some of the colony's people, with the day's wage from; what the peoples say of the colony's
    /// work, each people by its icon and colour with its word); the asks that came, each a card with the work, the danger, the
    /// trip as a bar and the pay by its icon; the colony's own posting with its steps and those put forward by their faces;
    /// those away as cards (their people's colour, where they stand, their faces, the trip's bar with how far along they are,
    /// the pay, the danger, "Call them home"); what ended lately with how it went. In This week: an ask waiting, offers heard
    /// (Needs you); those away in steps (Under way).
    /// </summary>
    [StaticConstructorOnStartup]
    public static class LendBoard
    {
        static LendBoard()
        {
            Inbox.Register("lend-needs", InboxSection.Needs, 36f, NeedRows, NeedCount);
            Inbox.Register("lend-under-way", InboxSection.UnderWay, 54.5f, UnderWayRows);
        }

        private static ServiceBook Book => ServiceBook.Instance;

        private static int Now => Find.TickManager?.TicksGame ?? 0;

        private static string W(string key, params NamedArgument[] args) => Lend.W(key, args);

        private static string[] postSteps, awaySteps, hereSteps;

        public static string[] PostSteps => postSteps ??= new[] { Services.W("CC_Svc_Step_Sending"), Services.W("CC_Svc_Step_Out"), Services.W("CC_Svc_Step_Offers") };

        /// <summary>A contract away: setting out, on the road, at the work, on the road home.</summary>
        public static string[] AwaySteps => awaySteps ??= new[] { W("CC_Lend_Step_SetOut"), W("CC_Lend_Step_Road"), W("CC_Lend_Step_There"), W("CC_Lend_Step_Home") };

        /// <summary>Mending on the map: taken, at the work.</summary>
        public static string[] HereSteps => hereSteps ??= new[] { Services.W("CC_Svc_Step_Taken"), W("CC_Lend_Step_Mending") };

        // ================= The section =================

        public static float Section(float x, float y, float w, Map map, int now, Folds folds)
        {
            var b = Book;
            if (b == null || map == null) return y;
            try
            {
                var asks = b.requests.Where(r => r != null && r.Live && r.home == map && r.kind == HiredWork.Lend && r.unasked && r.lend != null).OrderBy(r => r.posted).ToList();
                var posted = b.requests.Where(r => r != null && r.Live && r.home == map && r.kind == HiredWork.Lend && !r.unasked && r.lend != null).OrderBy(r => r.posted).ToList();
                var live = b.contracts.Where(c => c != null && c.Live && c.home == map && c.kind == HiredWork.Lend && c.lend != null).OrderBy(c => c.made).ToList();
                var lately = b.contracts.Where(c => c != null && !c.Live && c.home == map && c.kind == HiredWork.Lend && c.lend != null).OrderByDescending(c => c.closed).Take(4).ToList();
                y += UiKit.SectionTitle(x, y, w, W("CC_Lend_Board_Title"), HiredUi.LendIcon);
                y = Tiles(x, y, w, map) + 12f;
                if (asks.Count > 0)
                {
                    y += UiKit.SectionHeading(x, y, w, W("CC_Lend_Board_Asks"), asks.Count, folds, "lend-asks", out bool asksOpen);
                    if (asksOpen)
                        foreach (var r in asks)
                            y = AskCard(r, x, y, w) + 10f;
                    y += 6f;
                }
                if (posted.Count > 0)
                {
                    y += UiKit.SectionHeading(x, y, w, W("CC_Lend_Board_Posted"), posted.Count, folds, "lend-posted", out bool postedOpen);
                    if (postedOpen)
                        foreach (var r in posted)
                            y = PostingCard(r, x, y, w) + 10f;
                    y += 6f;
                }
                y += UiKit.SectionHeading(x, y, w, W("CC_Lend_Board_Away"), live.Count, folds, "lend-away", out bool liveOpen);
                if (liveOpen)
                {
                    if (live.Count == 0) y += UiKit.Paragraph(x + 12f, y, w - 12f, W("CC_Lend_Board_NoneAway"), UiKit.Faint, GameFont.Tiny) + 8f;
                    foreach (var c in live) y = ContractCard(c, x, y, w, now) + 10f;
                }
                if (lately.Count > 0)
                {
                    y += 6f;
                    y += UiKit.SectionHeading(x, y, w, W("CC_Lend_Board_Lately"), lately.Count, folds, "lend-lately", out bool latelyOpen);
                    if (latelyOpen)
                        foreach (var c in lately)
                            y = ClosedRow(c, x, y, w) + 4f;
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: the board", e);
            }
            return y;
        }

        // ================= The two tiles =================

        private static float tilesAt = -10f;
        private static Map tilesMap;
        private static string offerWhy;
        private static int fromWage;
        private static List<Faction> speakers = new List<Faction>();

        private static void Work(Map map)
        {
            float t = Time.realtimeSinceStartup;
            if (tilesMap == map && t - tilesAt < 1f && t >= tilesAt) return;
            tilesAt = t;
            tilesMap = map;
            var b = Book;
            offerWhy = b != null && b.requests.Any(r => r != null && r.Live && r.home == map && r.kind == HiredWork.Lend && !r.unasked) ? W("CC_Lend_Why_OnePosted")
                : LendMath.All.Where(k => !LendMath.Here(k) && k != LendWork.Fighters).All(k => Lend.Best(map, k) < LendMath.LeastSkill) ? W("CC_Lend_Why_NobodyAble")
                : Lend.AbleGrown(map) <= LendMath.KeepHome ? W("CC_Lend_Why_KeepHome", LendMath.KeepHome.Named("COUNT"))
                : null;
            fromWage = Mathf.RoundToInt(LendMath.DayWage((int)Ages.Ours, LendMath.LeastSkill, LendDanger.Little));
            speakers = LendNames.Speakers();
        }

        /// <summary>Two tiles side by side (stacked when narrow): offer the colony's people; what the peoples say of their work.</summary>
        private static float Tiles(float x, float y, float w, Map map)
        {
            Work(map);
            bool row = w >= 600f;
            float tw = row ? (w - 10f) / 2f : w, th = 140f;
            var a = new Rect(x, y, tw, th);
            var s = row ? new Rect(x + tw + 10f, y, tw, th) : new Rect(x, y + th + 8f, tw, th);
            // Offer the colony's people: what it is, the day's wage from by the silver's icon, its act.
            UiKit.Card(a, null, false, false);
            UiKit.Icon(new Rect(a.x + 10f, a.y + 10f, 28f, 28f), HiredUi.LendIcon, UiKit.Heading);
            UiKit.LabelFit(new Rect(a.x + 46f, a.y + 8f, a.width - 54f, 24f), W("CC_Lend_Tile_Offer"), UiKit.Ink);
            UiKit.Paragraph(a.x + 46f, a.y + 30f, a.width - 54f, W("CC_Lend_Tile_Offer_Line"), UiKit.Faint, GameFont.Tiny);
            float cy = a.yMax - 62f;
            UiKit.LabelFit(new Rect(a.x + 10f, cy, 40f, 22f), Hired.W("CC_Hire_Ask_From"), UiKit.Faint, GameFont.Tiny);
            HiredUi.Silver(a.x + 46f, cy, fromWage, W("CC_Lend_Per_DayEach"), W("CC_Lend_Tile_From_Tip"), a.width - 56f);
            if (UiKit.ActButton(new Rect(a.x + 10f, a.yMax - 36f, a.width - 20f, 28f), W("CC_Lend_Tile_Offer_Act"), offerWhy, W("CC_Lend_Tile_Offer_Line")))
                Find.WindowStack.Add(new Dialog_LendOut(map));
            // What the peoples say: each people by its icon and colour, with the word for the kind they speak of most.
            UiKit.Card(s, null, false, false);
            UiKit.Icon(new Rect(s.x + 10f, s.y + 10f, 28f, 28f), Icons.Visitor ?? HiredUi.LendIcon, UiKit.Heading);
            UiKit.LabelFit(new Rect(s.x + 46f, s.y + 8f, s.width - 54f, 24f), W("CC_Lend_Tile_Name"), UiKit.Ink);
            float sy = s.y + 36f;
            if (speakers.Count == 0) UiKit.Paragraph(s.x + 46f, s.y + 30f, s.width - 54f, W("CC_Lend_Tile_Name_None"), UiKit.Faint, GameFont.Tiny);
            foreach (var f in speakers.Take(4))
            {
                float fx = s.x + 12f;
                fx += UiKit.FactionChip(fx, sy, f, 22f, s.width * 0.48f, true) + 6f;
                var top = LendMath.All.OrderByDescending(k => Mathf.Abs(LendNames.Known(f, k))).First();
                string word = LendNames.Word(f, top, out var color);
                if (word != null && fx < s.xMax - 60f)
                {
                    fx += UiKit.Pill(fx, sy + 2f, word, color, null, null, s.xMax - fx - 8f) + 4f;
                    if (fx < s.xMax - 40f) UiKit.LabelFit(new Rect(fx, sy, s.xMax - fx - 8f, 22f), Lend.Kinds(top), UiKit.Faint, GameFont.Tiny);
                }
                sy += 25f;
            }
            return row ? y + th : y + th * 2f + 8f;
        }

        // ================= An ask =================

        /// <summary>An ask that came: their people and town, the work and how many, the danger, the trip, the pay by its icon; choose who goes or decline.</summary>
        private static float AskCard(ServiceRequest r, float x, float y, float w)
        {
            var t = r.lend;
            var o = r.offers.FirstOrDefault();
            float h = 128f;
            var rect = new Rect(x, y, w, h);
            UiKit.Card(rect, r.to?.Color, false, false);
            float lx = rect.x + 12f, ly = rect.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), Lend.Icon(t.work), Color.white);
            float fx = lx + 26f;
            fx += HiredUi.People(fx, ly, r.to, 240f) + 8f;
            fx += HiredUi.Status(fx, ly + 2f, W("CC_Lend_Status_Asking"), UiKit.Soon) + 8f;
            if (!t.townName.NullOrEmpty())
                UiKit.LabelFit(new Rect(fx, ly, rect.xMax - fx - 12f, 22f), W(LendMath.Here(t.work) ? "CC_Lend_Pick_AtCamp" : "CC_Lend_Pick_AtTown", t.townName.Named("TOWN")), UiKit.Faint,
                    GameFont.Tiny);
            float cy = ly + 28f, cx = lx;
            cx += LendUi.WorkChip(cx, cy, t.work, Lend.Who(t.work, t.wanted, Peoples.AgeOf(r.to)), w * 0.45f) + 8f;
            cx += LendUi.DangerPill(cx, cy + 2f, t.danger) + 8f;
            if (o != null)
            {
                cx += HiredUi.Silver(cx, cy, o.silver, W(LendMath.Here(t.work) ? "CC_Lend_Per_Piece" : "CC_Lend_Per_Home"), null, rect.xMax - cx - 12f) + 6f;
                if (!o.goods.NullOrEmpty() && o.count > 0 && cx < rect.xMax - 120f)
                    HiredUi.Coin(cx, cy, ServicePay.Goods, 0, o.goods, o.count, W("CC_Lend_Per_Or"), null, rect.xMax - cx - 12f);
            }
            LendUi.DaysBarWithWords(lx, ly + 58f, Mathf.Min(420f, w * 0.6f), Lend.RoadOf(t, r.home), t.days);
            float ax = rect.xMax - 12f, ay = rect.yMax - 34f;
            var req = r;
            Act(ref ax, ay, W("CC_Lend_Ask_Decline"), null, W("CC_Lend_Ask_Decline_Tip"), () =>
            {
                var letter = LetterOf(req);
                if (letter != null)
                {
                    Find.LetterStack.RemoveLetter(letter);
                    letter.Answered(W("CC_Lend_Ask_Decline"), null);
                }
                ChoiceLetter_LendAsk.Decline(req);
            });
            Act(ref ax, ay, W("CC_Lend_Ask_Choose"), Lend.Able(r.home, t.work, r).Count == 0 ? W("CC_Lend_Why_NobodyAble") : null, W("CC_Lend_Ask_Choose_Tip"),
                () => Find.WindowStack.Add(new Dialog_LendPick(req, LetterOf(req))));
            return y + h;
        }

        /// <summary>The ask's letter still in the stack, to be answered with the pick (null once it is gone).</summary>
        public static ChoiceLetter_LendAsk LetterOf(ServiceRequest r)
        {
            if (r == null) return null;
            foreach (var l in Find.LetterStack.LettersListForReading)
                if (l is ChoiceLetter_LendAsk a && a.request == r.id)
                    return a;
            return null;
        }

        // ================= The colony's posting =================

        private static float PostingCard(ServiceRequest r, float x, float y, float w)
        {
            var t = r.lend;
            float h = 112f;
            var rect = new Rect(x, y, w, h);
            UiKit.Card(rect, null, false, false);
            float lx = rect.x + 12f, ly = rect.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), Lend.Icon(t.work), Color.white);
            UiKit.LabelFit(new Rect(lx + 26f, ly, w * 0.5f, 24f), r.about.CapitalizeFirst(), UiKit.Ink);
            int heard = r.Heard.Count();
            if (heard > 0) HiredUi.Status(Mathf.Min(lx + 26f + w * 0.5f, rect.xMax - 140f), ly + 3f, Hired.W("CC_Hire_Req_Offers", heard.Named("COUNT")), UiKit.Good);
            float stepsW = Mathf.Min(360f, w * 0.5f);
            UiKit.Steps(lx, ly + 30f, stepsW, PostSteps, r.stage == RequestStage.Sending ? 0 : heard == 0 ? 1 : 2);
            float cy = ly + 62f, cx = lx;
            cx += HiredUi.Band(cx, cy - 2f, t.who, 26f) + 10f;
            cx += LendUi.WorkChip(cx, cy, t.work) + 8f;
            HiredUi.Silver(cx, cy, t.asked, W("CC_Lend_Asking_" + t.asking), W("CC_Lend_Asked_Tip"), rect.xMax - cx - 260f);
            float ax = rect.xMax - 12f, ay = rect.yMax - 34f;
            var req = r;
            Act(ref ax, ay, Hired.W("CC_Hire_Act_TakeBack"), null, Services.W("CC_Svc_Withdraw_Tip"), () => Services.Withdraw(req));
            Act(ref ax, ay, Hired.W("CC_Hire_Act_Offers"), r.stage == RequestStage.Sending ? Services.W("CC_Svc_Why_NotYet") : null, Services.W("CC_Svc_Gizmo_Offers_Desc"),
                () => Find.WindowStack.Add(new Dialog_LendOffers(req)));
            return y + h;
        }

        // ================= Those away =================

        private static string StatusWord(ServiceContract c, out Color color)
        {
            if (c.lend.calledBack)
            {
                color = UiKit.Soon;
                return W("CC_Lend_Status_Called");
            }
            if (LendMath.Here(c.lend.work))
            {
                color = UiKit.Good;
                return W("CC_Lend_Status_Mending");
            }
            switch (Lend.StepOf(c))
            {
                case 0:
                    color = UiKit.Cool;
                    return W("CC_Lend_Status_SetOut");
                case 1:
                    color = UiKit.Cool;
                    return W("CC_Lend_Status_Road");
                case 2:
                    color = UiKit.Good;
                    return W("CC_Lend_Status_There");
                default:
                    color = UiKit.Warm;
                    return W("CC_Lend_Status_Home");
            }
        }

        private static float ContractCard(ServiceContract c, float x, float y, float w, int now)
        {
            var t = c.lend;
            bool wide = w >= 620f;
            float h = wide ? 128f : 196f;
            var r = new Rect(x, y, w, h);
            UiKit.Card(r, c.people != null ? c.people.Color : (Color?)null, false, false);
            float lx = r.x + 12f, ly = r.y + 10f;
            UiKit.Icon(new Rect(lx, ly + 2f, 20f, 20f), Lend.Icon(t.work), Color.white);
            float fx = lx + 26f;
            fx += HiredUi.People(fx, ly, c.people, 240f) + 8f;
            string status = StatusWord(c, out var sc);
            fx += HiredUi.Status(fx, ly + 2f, status, sc) + 8f;
            LendUi.DangerPill(fx, ly + 2f, t.danger);
            UiKit.LabelFit(new Rect(lx, ly + 26f, wide ? w * 0.55f : w - 24f, 22f), c.about.CapitalizeFirst(), UiKit.Ink);
            float by = ly + 52f;
            float bandW = HiredUi.Band(lx, by, t.went, 26f);
            if (LendMath.Here(t.work) && t.mended > 0)
                HiredUi.Chip(lx + bandW + 10f, by + 2f, HiredUi.IconOf(ThingDefOf.Cloth) ?? Lend.Icon(t.work), Color.white, W("CC_Lend_Board_Mended", t.mended.Named("COUNT")), null, null, 200f);
            float py = by + 34f;
            HiredUi.Coin(lx, py, c.pay, c.silver, c.goods, c.count, W(LendMath.Here(t.work) ? "CC_Lend_Per_Piece" : "CC_Lend_Per_Home"), null, wide ? w * 0.5f : w - 24f);
            // On the right when wide, else under the rest: the trip's steps and its bar with how far along they are.
            float mx = wide ? r.x + w * 0.58f : lx, mw = wide ? w * 0.42f - 24f : w - 24f, my = wide ? ly + 2f : py + 30f;
            bool here = LendMath.Here(t.work);
            UiKit.Steps(mx, my, mw, here ? HereSteps : AwaySteps, here ? 1 : Lend.StepOf(c));
            if (!here) LendUi.DaysBarWithWords(mx, my + 34f, mw, Lend.RoadOf(t, c.home), t.days, Lend.Progress(c, now));
            float ax = r.xMax - 12f, ay = r.yMax - 34f;
            var con = c;
            Act(ref ax, ay, W("CC_Lend_Act_CallHome"), Lend.CallHomeWhyNot(c), W(here ? "CC_Lend_Act_CallHome_Tip_Here" : "CC_Lend_Act_CallHome_Tip"), () => Lend.CallHome(con));
            return y + h;
        }

        // ================= Lately =================

        private static float ClosedRow(ServiceContract c, float x, float y, float w)
        {
            const float h = 28f;
            var t = c.lend;
            var r = new Rect(x, y, w, h);
            Widgets.DrawBoxSolid(r, UiKit.ZebraFill);
            UiKit.Icon(new Rect(x + 6f, y + 5f, 18f, 18f), Lend.Icon(t.work), UiKit.WithAlpha(Color.white, 0.6f));
            float cx = x + 30f;
            cx += HiredUi.People(cx, y + 3f, c.people, 200f) + 8f;
            bool broken = c.stage == DealStage.Broken || t.calledBack;
            string word = broken ? W("CC_Lend_Outcome_Early") : t.outcome >= 0 ? Lend.OutcomeWord(t.outcome) : W("CC_Lend_Outcome_None");
            var color = broken ? UiKit.Soon : t.outcome >= 0 ? Lend.OutcomeColor(t.outcome) : UiKit.Faint;
            cx += HiredUi.Status(cx, y + 5f, word, color) + 8f;
            if (c.paid > 0) cx += HiredUi.Coin(cx, y + 3f, c.pay, c.pay == ServicePay.Silver ? c.paid : 0, c.goods, c.pay == ServicePay.Goods ? c.paid : 0, Hired.W("CC_Hire_PaidInAll")) + 8f;
            cx += HiredUi.Band(cx, y + 2f, t.went, 24f, 4) + 8f;
            UiKit.LabelFit(new Rect(cx, y, r.xMax - 6f - cx, h), c.about, UiKit.Faint, GameFont.Tiny);
            return y + h;
        }

        /// <summary>A button right to left along the card's foot.</summary>
        private static void Act(ref float right, float y, string label, string why, string tip, Action go)
        {
            float bw = UiKit.ActButtonWidth(label);
            var br = new Rect(right - bw, y, bw, 26f);
            if (UiKit.ActButton(br, label, why, tip))
                try
                {
                    go();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("lend: an act on the board", e);
                }
            right = br.x - 8f;
        }

        // ================= This week =================

        private static IEnumerable<ServiceRequest> Asks() =>
            Book?.requests.Where(r => r != null && r.Live && r.kind == HiredWork.Lend && r.unasked && r.lend != null && r.home != null) ?? Enumerable.Empty<ServiceRequest>();

        private static IEnumerable<ServiceRequest> Answered() =>
            Book?.requests.Where(r => r != null && r.Live && r.kind == HiredWork.Lend && !r.unasked && r.lend != null && r.stage == RequestStage.Open && r.Heard.Any())
            ?? Enumerable.Empty<ServiceRequest>();

        private static int NeedCount() => Asks().Count() + Answered().Count();

        private static void Open() => Pages.Open("Hired");

        private static void NeedRows(List<WeekRow> rows)
        {
            if (rows == null) return;
            try
            {
                foreach (var r in Asks())
                {
                    var req = r;
                    rows.Add(new WeekRow
                    {
                        icon = Lend.Icon(r.lend.work), color = UiKit.Soon, faction = r.to,
                        text = WeekModel.AtHome(r.home, W("CC_Lend_Week_Ask", ThingRefs.Link(Services.People(r.to), ThingRefs.Of(r.to)).Named("PEOPLE"), r.about.Named("ABOUT"))),
                        act = W("CC_Lend_Ask_Choose"), actWhy = Lend.Able(r.home, r.lend.work, r).Count == 0 ? W("CC_Lend_Why_NobodyAble") : null,
                        actRun = () => Find.WindowStack.Add(new Dialog_LendPick(req, LetterOf(req))), click = Open, order = r.posted, about = r
                    });
                }
                foreach (var r in Answered())
                {
                    var req = r;
                    rows.Add(new WeekRow
                    {
                        icon = HiredUi.LendIcon, color = UiKit.Soon,
                        text = WeekModel.AtHome(r.home, W("CC_Lend_Week_Offers", r.Heard.Count().Named("COUNT"), r.about.Named("ABOUT"))),
                        act = Services.W("CC_Svc_Week_Choose"), actRun = () => Find.WindowStack.Add(new Dialog_LendOffers(req)), click = Open, order = r.wordOut, about = r
                    });
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: this week's needs", e);
            }
        }

        private static void UnderWayRows(List<WeekRow> rows)
        {
            var b = Book;
            if (rows == null || b == null) return;
            try
            {
                foreach (var c in b.contracts)
                {
                    if (c == null || !c.Live || c.kind != HiredWork.Lend || c.lend == null) continue;
                    bool here = LendMath.Here(c.lend.work);
                    var first = c.lend.went.FirstOrDefault(p => p != null);
                    rows.Add(new WeekRow
                    {
                        icon = Lend.Icon(c.lend.work), color = UiKit.Warm, faction = c.people, pawn = first,
                        text = WeekModel.AtHome(c.home, W("CC_Lend_Week_Away", ThingRefs.Link(Services.People(c.people), ThingRefs.Of(c.people)).Named("PEOPLE"), c.about.Named("ABOUT"))),
                        steps = here ? HereSteps : AwaySteps, step = here ? 1 : Lend.StepOf(c), follow = first != null ? ThingRefs.Of(first) : ThingRefs.Of(c.people), click = Open,
                        order = c.made
                    });
                }
                foreach (var r in b.requests)
                {
                    if (r == null || !r.Live || r.unasked || r.kind != HiredWork.Lend || r.lend == null || r.Heard.Any()) continue;
                    rows.Add(new WeekRow
                    {
                        icon = HiredUi.LendIcon, color = UiKit.Cool, text = WeekModel.AtHome(r.home, W("CC_Lend_Week_Posted", r.about.Named("ABOUT"))),
                        steps = PostSteps, step = r.stage == RequestStage.Sending ? 0 : 1, click = Open, order = r.posted
                    });
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("lend: this week's under way", e);
            }
        }
    }
}
