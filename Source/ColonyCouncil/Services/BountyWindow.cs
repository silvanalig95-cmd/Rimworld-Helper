using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Posting a bounty (Services/Bounties.cs): on whom (the selected enemies, their group, or all on the land, each shown by
    /// their portraits or the thing's own icon), who hears it (anyone who will take it, or one people, each by its icon in
    /// its colour with why they would and how likely as dots), what the colony offers (the price as a silver chip and a small
    /// stacked bar of what it is made of: the enemies' danger, the fighters' pay for the road, half again for more answers;
    /// whether goods or the spoils may be asked instead), and how the word goes out by the colony's means; "Post the bounty"
    /// greyed with why not. In Rimfolk's frame (key "Bounty"). Opened from the button on an enemy, the Defenses page and the
    /// board.
    /// </summary>
    public class Dialog_Bounty : FramedWindow
    {
        private readonly Map map;
        private readonly List<Thing> picked;
        private int scope;
        private Faction to;
        private bool generous, goodsOk = true;
        private Vector2 scroll;
        private float viewH = 600f;

        // Worked out when a choice changes.
        private bool dirty = true;
        private float workedAt = -1f;
        private readonly List<(string label, List<Thing> things)> scopes = new List<(string, List<Thing>)>();
        private List<Thing> targets = new List<Thing>();
        private List<Bounties.Taker> takers = new List<Bounties.Taker>();
        private int price, free, shut;
        private WordWay way;
        private string wayWhy, postWhy;
        private Pawn by;

        protected override string FrameTitle => Services.W("CC_Svc_Window_Title");

        protected override Texture2D FrameIcon => Icons.Raid;

        public Dialog_Bounty(Map map, List<Thing> picked, int scope = 0) : base("Bounty")
        {
            this.map = map;
            this.picked = picked?.Where(Bounties.IsTarget).ToList() ?? new List<Thing>();
            this.scope = scope;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(620f, UI.screenWidth - 40f), Mathf.Min(720f, UI.screenHeight - 40f));

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            scopes.Clear();
            var all = Bounties.AllOnLand(map, true);
            if (picked.Count > 0)
            {
                scopes.Add((Services.W(picked.Count == 1 ? "CC_Svc_Scope_One" : "CC_Svc_Scope_These", Bounties.About(picked).Named("ABOUT")), picked));
                var group = Bounties.GroupOf(picked[0]);
                foreach (var t in picked) if (!group.Contains(t)) group.Add(t);
                if (group.Count > picked.Count) scopes.Add((Services.W("CC_Svc_Scope_Group", Bounties.About(group).Named("ABOUT")), group));
            }
            foreach (var t in picked) if (!all.Contains(t)) all.Add(t);
            if (all.Count > 0 && (scopes.Count == 0 || all.Count > scopes[scopes.Count - 1].things.Count))
                scopes.Add((Services.W("CC_Svc_Scope_All", Bounties.About(all).Named("ABOUT")), all));
            scope = Mathf.Clamp(scope, 0, Mathf.Max(0, scopes.Count - 1));
            targets = scopes.Count > 0 ? scopes[scope].things.Where(t => !Bounties.Done(t, map)).ToList() : new List<Thing>();
            var kind = Bounties.KindOf(targets);
            var enemy = Bounties.PeopleOf(targets);
            takers = Bounties.Takers(map, kind, enemy, generous);
            if (to != null && !takers.Any(t => t.people == to)) to = null;
            price = BountyMath.Price(Bounties.Points(targets), BountyMath.UsualTiles);
            if (generous) price = ServiceMath.Generous(price);
            free = PlayCarry.Have(map, "silver", ThingDefOf.Silver);
            shut = targets.Count(t => !Bounties.HuntersCanGetTo(t));
            way = Services.Means(map, to, takers, out wayWhy, out by);
            postWhy = targets.Count == 0 ? Services.W("CC_Svc_Why_NoEnemies")
                : shut == targets.Count ? Services.W("CC_Svc_Why_AllShut")
                : takers.Count == 0 ? Services.W("CC_Svc_Why_NobodyAtAll")
                : Services.PostWhyNot(map, price) ?? wayWhy;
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
                // Worked out again when a choice changes, and every two seconds for what changes on the map (the game is paused here).
                if (dirty || Time.realtimeSinceStartup - workedAt > 2f) Work();
                Contents(inRect);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounty window", e);
                Close();
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        private void Contents(Rect inRect)
        {
            float top = TitleTop(inRect, FrameTitle, 0f, 36f);
            var foot = new Rect(inRect.x, inRect.yMax - 32f, inRect.width, 32f);
            var outer = new Rect(inRect.x, top, inRect.width, foot.y - top - 8f);
            var view = new Rect(0f, 0f, outer.width - 16f, viewH);
            Widgets.BeginScrollView(outer, ref scroll, view);
            float w = view.width, y = 0f;
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Window_Intro"), UiKit.Faint, GameFont.Tiny) + 10f;

            // On whom: each choice with the enemies it is on, by their portraits or their own icons.
            y = Heading(y, w, Services.W("CC_Svc_Window_Whom"));
            if (scopes.Count == 0) y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Why_NoEnemies"), UiKit.Faint) + 4f;
            for (int i = 0; i < scopes.Count; i++)
            {
                var r = new Rect(0f, y, w, 34f);
                if (scope == i) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                if (Widgets.RadioButtonLabeled(new Rect(0f, y + 5f, 24f, 24f), "", scope == i) || Widgets.ButtonInvisible(r))
                {
                    scope = i;
                    dirty = true;
                }
                float ex = 30f + Enemies(30f, y + 4f, scopes[i].things, 7);
                UiKit.LabelFit(new Rect(ex + 6f, y + 4f, w - ex - 6f, 26f), scopes[i].label, UiKit.Ink, GameFont.Small);
                TooltipHandler.TipRegion(r, scopes[i].label);
                y += 36f;
            }
            if (targets.Count > 0)
            {
                string reach = shut == 0 ? Services.W("CC_Svc_Reach_All") : shut == targets.Count ? Services.W("CC_Svc_Reach_None") : Services.W("CC_Svc_Reach_Some", shut.Named("COUNT"));
                HiredUi.Status(0f, y, shut == 0 ? Services.W("CC_Svc_Reach_Pill_Open") : Services.W("CC_Svc_Reach_Pill_Shut"), shut == 0 ? UiKit.Good : UiKit.Soon);
                y += UiKit.Paragraph(110f, y, w - 110f, reach, shut == 0 ? UiKit.Faint : UiKit.Soon, GameFont.Tiny) + 10f;
            }

            // Who hears it: each people by its icon in its colour, why, and how likely as dots.
            y = Heading(y, w, Services.W("CC_Svc_Window_Who"));
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Window_WhoHow"), UiKit.Faint, GameFont.Tiny) + 6f;
            if (takers.Count == 0) y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Why_NobodyAtAll"), UiKit.Faint) + 6f;
            else
            {
                if (Widgets.RadioButtonLabeled(new Rect(0f, y, w, 26f), Services.W("CC_Svc_To_Anyone"), to == null))
                {
                    to = null;
                    dirty = true;
                }
                y += 30f;
                foreach (var t in takers.Take(8))
                {
                    var r = new Rect(0f, y, w, 30f);
                    if (to == t.people) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
                    if (Widgets.RadioButtonLabeled(new Rect(0f, y + 3f, 24f, 24f), "", to == t.people) || Widgets.ButtonInvisible(r))
                    {
                        to = t.people;
                        dirty = true;
                    }
                    float x = 28f;
                    x += HiredUi.People(x, y + 4f, t.people, 230f) + 8f;
                    UiKit.LabelFit(new Rect(x, y + 4f, Mathf.Max(60f, w - x - 44f), 22f), Services.W("CC_Svc_Reason_" + t.why), UiKit.Faint, GameFont.Tiny);
                    HiredUi.Likely(w - 38f, y + 6f, t.chance);
                    y += 32f;
                }
                y += 4f;
            }

            // What the colony offers: the price as a silver chip, and what it is made of.
            y = Heading(y, w, Services.W("CC_Svc_Window_Offer"));
            HiredUi.Silver(0f, y, price, Services.W("CC_Svc_Offer_WhenDone"), Services.W("CC_Svc_Offer_Price", price.Named("COUNT")));
            y += 28f;
            y += HiredUi.PriceBar(0f, y, w, Parts()) + 6f;
            bool g = generous;
            UiKit.Toggle(new Rect(0f, y, w, 24f), Services.W("CC_Svc_Offer_Generous"), ref g, Services.W("CC_Svc_Offer_Generous_Tip"));
            if (g != generous)
            {
                generous = g;
                dirty = true;
            }
            y += 28f;
            bool k = goodsOk;
            UiKit.Toggle(new Rect(0f, y, w, 24f), Services.W("CC_Svc_Offer_Goods"), ref k, Services.W("CC_Svc_Offer_Goods_Tip"));
            goodsOk = k;
            y += 28f;
            HiredUi.Silver(0f, y, free, Services.W("CC_Svc_Offer_FreeChip"), Services.W("CC_Svc_Offer_Held", free.Named("FREE")));
            y += 32f;

            // How the word goes out: who sends it, and how.
            y = Heading(y, w, Services.W("CC_Svc_Window_Word"));
            string word = way == WordWay.None ? wayWhy : Services.W(way == WordWay.Comms ? "CC_Svc_Word_Comms" : "CC_Svc_Word_Fire", (by?.LabelShort ?? "?").Named("PAWN"),
                Services.WayWords(way, map).Named("MEANS"), PlayFire.Cost.Named("COUNT"));
            if (by != null) UiKit.PawnChip(0f, y, by, 24f, false);
            y += UiKit.Paragraph(by != null ? 30f : 0f, y + 2f, w - 30f, word, way == WordWay.None ? UiKit.Soon : UiKit.Ink) + 4f;
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Word_After"), UiKit.Faint, GameFont.Tiny) + 6f;
            viewH = Mathf.Max(y + 4f, 100f);
            Widgets.EndScrollView();

            var post = new Rect(foot.xMax - 200f, foot.y, 200f, 30f);
            if (UiKit.ActButton(post, Services.W("CC_Svc_Post"), postWhy, Services.W("CC_Svc_Post_Tip")))
            {
                var r = new ServiceRequest
                {
                    kind = HiredWork.Bounty, home = map, to = to, targets = targets.ToList(), about = Bounties.About(targets), enemy = Bounties.KindOf(targets),
                    enemyPeople = Bounties.PeopleOf(targets), silver = price, goodsOk = goodsOk, generous = generous
                };
                if (Services.Post(r, takers)) Close();
                else dirty = true;
            }
            if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CancelButton".Translate(), null)) Close();
        }

        /// <summary>The price's parts: the enemies' danger, the fighters' pay for the road, half again for more answers.</summary>
        private List<(string, float, Color)> Parts()
        {
            float points = Bounties.Points(targets);
            float danger = points * ServiceMath.DangerPerPoint;
            float road = ServiceMath.Wages(BountyMath.Fighters(points), BountyMath.UsualTiles);
            float fair = BountyMath.Price(points, BountyMath.UsualTiles);
            // The least price lifts a small bounty: the lift goes to the danger's part, so the bar adds up to the price.
            if (danger + road < fair) danger = fair - road;
            return new List<(string, float, Color)>
            {
                (Services.W("CC_Svc_Part_Danger"), danger, UiKit.Danger),
                (Services.W("CC_Svc_Part_Road"), road, UiKit.Cool),
                (Services.W("CC_Svc_Part_Generous"), generous ? price - fair : 0f, UiKit.Gold)
            };
        }

        /// <summary>The enemies as small portraits (a pawn) or their own icons (a building), up to so many and the rest as a count. Returns the width used.</summary>
        public static float Enemies(float x, float y, List<Thing> things, int most)
        {
            float cx = x;
            int n = 0;
            foreach (var t in things)
            {
                if (n++ >= most) break;
                var r = new Rect(cx, y, 26f, 26f);
                if (t is Pawn p && p.RaceProps != null && p.RaceProps.Humanlike) UiKit.Portrait(r, p, UiKit.Danger);
                else
                    try
                    {
                        Widgets.ThingIcon(r, t, 1f, null, false, 1f, false);
                    }
                    catch (Exception)
                    {
                        UiKit.Icon(r, Icons.Raid, UiKit.Danger);
                    }
                TooltipHandler.TipRegion(r, t.LabelCap);
                cx += 28f;
            }
            if (things.Count > most)
            {
                UiKit.LabelFit(new Rect(cx, y, 34f, 26f), "+" + (things.Count - most), UiKit.Faint, GameFont.Tiny);
                cx += 34f;
            }
            return cx - x;
        }

        private static float Heading(float y, float w, string text)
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
    /// A request posted (a bounty, guards, an escort: Services/): how far the word has gone, in steps, the offers that came,
    /// each people by its icon with why they would, how many fighters they send and, for guards, how many of the colony's
    /// enemies they are at war with too; each way it may be paid as a chip with the thing's own icon and its button, greyed
    /// with why not; and taking the request back. In Rimfolk's frame (key "BountyOffers"). Opened from This week, the button
    /// on a bounty's enemies, the Defenses page and the board.
    /// </summary>
    public class Dialog_BountyOffers : FramedWindow
    {
        private readonly ServiceRequest request;
        private Vector2 scroll;
        private float viewH = 300f;

        protected override string FrameTitle => request?.kind == HiredWork.Bounty || request == null
            ? Services.W("CC_Svc_Offers_Title", (request?.about ?? "?").Named("ABOUT"))
            : Hired.W("CC_Hire_Offers_Title", request.about.Named("ABOUT"));

        protected override Texture2D FrameIcon => HiredUi.KindIcon(request?.kind ?? HiredWork.Bounty);

        public Dialog_BountyOffers(ServiceRequest request) : base("BountyOffers")
        {
            this.request = request;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(600f, UI.screenWidth - 40f), Mathf.Min(560f, UI.screenHeight - 40f));

        private static string[] steps;

        protected override void DoFramedContents(Rect inRect)
        {
            try
            {
                var r = request;
                if (r == null || !r.Live)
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
                steps ??= new[] { Services.W("CC_Svc_Step_Sending"), Services.W("CC_Svc_Step_Out"), Services.W("CC_Svc_Step_Offers") };
                var heard = r.Heard.ToList();
                int at = r.stage == RequestStage.Sending ? 0 : heard.Count == 0 ? 1 : 2;
                y += UiKit.Steps(0f, y, w, steps, at) + 6f;
                string state = r.stage == RequestStage.Sending
                    ? Services.W("CC_Svc_State_Sending", Services.WayWords(r.way, r.home).Named("MEANS"))
                    : heard.Count == 0 ? Services.W("CC_Svc_State_Waiting", Services.People(r.to).Named("PEOPLE")) : Services.W("CC_Svc_State_Offers");
                y += UiKit.Paragraph(0f, y, w, state, UiKit.Faint, GameFont.Tiny) + 10f;
                foreach (var o in heard) y = OfferCard(r, o, y, w) + 8f;
                viewH = Mathf.Max(y + 4f, 100f);
                Widgets.EndScrollView();
                if (UiKit.ActButton(new Rect(foot.x, foot.y, 220f, 30f), r.kind == HiredWork.Bounty ? Services.W("CC_Svc_Withdraw") : Hired.W("CC_Hire_Act_TakeBack"), null,
                        Services.W("CC_Svc_Withdraw_Tip")))
                {
                    Services.Withdraw(r);
                    Close();
                }
                if (UiKit.ActButton(new Rect(foot.xMax - 140f, foot.y, 140f, 30f), "CloseButton".Translate(), null)) Close();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("bounty offers window", e);
                Close();
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        /// <summary>One people's offer as a card: their icon and name, why, how many they send; each way to pay as a chip and its button.</summary>
        private float OfferCard(ServiceRequest r, ServiceOffer o, float y, float w)
        {
            var ways = Services.Ways(o).ToList();
            bool hands = HandsMath.IsHands(r.kind), world = HiredWorldMath.IsWorld(r.kind);
            // A commission's craftsman by their skill (Services/Commissions.cs).
            var skill = hands ? Hands.SkillOf(r.kind, r.work) : r.kind == HiredWork.Commission && r.work != null ? Commissions.SkillOf(r.work.piece) : null;
            float h = 44f + ways.Count * 32f + (r.kind == HiredWork.Guards ? 18f : 0f) + (skill != null ? 26f : 0f);
            var card = new Rect(0f, y, w, h);
            UiKit.Card(card, o.people?.Color, false, false);
            float x = card.x + 10f;
            x += HiredUi.People(x, card.y + 8f, o.people, 260f) + 8f;
            string sends = r.kind == HiredWork.Bounty ? ""
                : hands ? "  ·  " + Hands.W("CC_Work_Offer_Sends", Hands.Who(r.kind, Peoples.AgeOf(o.people), Mathf.Max(1, o.fighters)).Named("WHO"))
                : world ? "  ·  " + WorldHire.W("CC_Far_Offer_Sends", WorldHire.Who(r.kind, Peoples.AgeOf(o.people), Mathf.Max(1, o.fighters)).Named("WHO"))
                : "  ·  " + Hired.W("CC_Hire_Offer_Sends", o.fighters.Named("COUNT"));
            string why = hands && o.why == TakerWhy.Calling ? Hands.W("CC_Work_Reason_Fits") : world && o.why == TakerWhy.Calling ? WorldHire.W("CC_Far_Reason_Fits")
                : Services.W("CC_Svc_Reason_" + o.why);
            UiKit.LabelFit(new Rect(x, card.y + 8f, w - x - 10f, 22f), why + sends, UiKit.Faint, GameFont.Tiny);
            float cy = card.y + 36f;
            if (skill != null)
            {
                // Who they send and how skilled: the right person is not always to be found.
                float sw = HandsUi.SkillChip(card.x + 10f, cy - 4f, skill, o.skill, Hands.W("CC_Work_Offer_Skill_Tip"));
                if (r.kind == HiredWork.Commission && r.work != null)
                {
                    // The chance their piece comes out as good as hoped or better, by the game's own roll for that skill.
                    float at = HiredWorldMath.AtLeast(o.skill, r.work.quality);
                    UiKit.Pill(card.x + 18f + sw, cy - 2f, WorldHire.W("CC_Far_Offer_AtLeast", ((QualityCategory)r.work.quality).GetLabel().Named("QUALITY"),
                        Mathf.RoundToInt(at * 100f).Named("PCT")), at >= 0.5f ? UiKit.Good : UiKit.Soon, null, WorldHire.W("CC_Far_Offer_AtLeast_Tip"));
                }
                cy += 26f;
            }
            if (r.kind == HiredWork.Guards)
            {
                int shared = Hired.SharedFoes(o.people, out int foes);
                UiKit.LabelFit(new Rect(card.x + 10f, cy - 4f, w - 20f, 18f), Hired.W("CC_Hire_Win_Foes", shared.Named("COUNT"), foes.Named("ALL")), shared > 0 ? UiKit.Faint : UiKit.Soon,
                    GameFont.Tiny);
                cy += 18f;
            }
            foreach (var pay in ways)
            {
                string per = r.kind == HiredWork.Bounty ? Services.W("CC_Svc_Offer_WhenDone") : hands ? Hands.Per(r.kind, r.work) : world ? WorldHire.Per(r.kind, r.work)
                    : Hired.Per(r.kind, r.payWhen);
                float used = HiredUi.Coin(card.x + 10f, cy, pay, o.silver, o.goods, o.count, pay == ServicePay.Share ? null : per, null, w * 0.6f);
                // A crew's rate, a doctor's fee an operation, a tamer's for each skill an animal learns: beside the main price.
                string more = world ? WorldHire.OfferMore(r, o)
                    : !hands || pay == ServicePay.Share ? null
                    : r.kind == HiredWork.Builders ? Hands.W("CC_Work_Offer_Rate", Hands.Rate(o.rate).Named("RATE"))
                    : r.kind == HiredWork.Doctor ? Hands.W("CC_Work_Offer_Fee", o.fee.Named("FEE"))
                    : r.kind == HiredWork.Tamer && r.work != null && r.work.train ? Hands.W("CC_Work_Offer_TrainFee", o.fee.Named("FEE"))
                    : r.kind == HiredWork.Haulers && r.work?.errand == HaulErrand.Sell ? Hands.W("CC_Work_Offer_Cut", Hands.Share(o.rate).Named("CUT")) : null;
                if (more != null) UiKit.LabelFit(new Rect(card.x + 16f + used, cy, w * 0.9f - used - 130f, 22f), more, UiKit.Faint, GameFont.Tiny);
                string label = Services.W("CC_Svc_TakeIt");
                float bw = Mathf.Max(110f, UiKit.ActButtonWidth(label));
                if (UiKit.ActButton(new Rect(card.xMax - bw - 10f, cy - 2f, bw, 26f), label, Services.AcceptWhyNot(r, o, pay),
                        r.kind == HiredWork.Bounty ? Services.W("CC_Svc_TakeFor_Tip") : hands ? Hands.W("CC_Work_TakeFor_Tip_" + r.kind)
                        : world ? WorldHire.W("CC_Far_TakeFor_Tip_" + r.kind)
                        : Hired.W(r.kind == HiredWork.Escort ? "CC_Hire_TakeFor_TipEscort" : "CC_Hire_TakeFor_TipGuards")))
                {
                    Services.Accept(r, o, pay);
                    Close();
                    break;
                }
                cy += 32f;
            }
            return y + h;
        }
    }
}
