using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Posting a bounty (Services/Bounties.cs): on whom (the selected enemies, their group, or all on the land), who hears it
    /// (anyone who will take it, or one people, each with why they would and how likely in words), what the colony offers
    /// (the fair price by the enemies' strength and the hunters' wages, or half again as much; whether goods or the spoils
    /// may be asked instead), and how the word goes out by the colony's means; "Post the bounty" greyed with why not. In
    /// Rimfolk's frame (key "Bounty"). Opened from the button on an enemy and from the Defenses page.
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

        public override Vector2 InitialSize => new Vector2(Mathf.Min(600f, UI.screenWidth - 40f), Mathf.Min(680f, UI.screenHeight - 40f));

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            scopes.Clear();
            var all = Bounties.AllOnLand(map);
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

            // On whom.
            y = Heading(y, w, Services.W("CC_Svc_Window_Whom"));
            if (scopes.Count == 0) y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Why_NoEnemies"), UiKit.Faint) + 4f;
            for (int i = 0; i < scopes.Count; i++)
            {
                var r = new Rect(0f, y, w, 26f);
                if (Widgets.RadioButtonLabeled(r, scopes[i].label, scope == i))
                {
                    scope = i;
                    dirty = true;
                }
                y += 28f;
            }
            if (targets.Count > 0)
            {
                string reach = shut == 0 ? Services.W("CC_Svc_Reach_All") : shut == targets.Count ? Services.W("CC_Svc_Reach_None") : Services.W("CC_Svc_Reach_Some", shut.Named("COUNT"));
                y += UiKit.Paragraph(0f, y, w, reach, shut == 0 ? UiKit.Faint : UiKit.Soon, GameFont.Tiny) + 10f;
            }

            // Who hears it.
            y = Heading(y, w, Services.W("CC_Svc_Window_Who"));
            if (takers.Count == 0) y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Why_NobodyAtAll"), UiKit.Faint) + 6f;
            else
            {
                if (Widgets.RadioButtonLabeled(new Rect(0f, y, w, 26f), Services.W("CC_Svc_To_Anyone"), to == null))
                {
                    to = null;
                    dirty = true;
                }
                y += 28f;
                foreach (var t in takers.Take(8))
                {
                    string label = Services.W("CC_Svc_To_One", Services.People(t.people).Named("PEOPLE"), Services.W("CC_Svc_Reason_" + t.why).Named("WHY"),
                        Services.W("CC_Svc_Likely_" + ServiceMath.Likely(t.chance)).Named("LIKELY"));
                    if (Widgets.RadioButtonLabeled(new Rect(0f, y, w, 26f), label.Truncate(w - 30f), to == t.people))
                    {
                        to = t.people;
                        dirty = true;
                    }
                    TooltipHandler.TipRegion(new Rect(0f, y, w, 26f), label);
                    y += 28f;
                }
                y += 4f;
            }

            // What the colony offers.
            y = Heading(y, w, Services.W("CC_Svc_Window_Offer"));
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Offer_Price", price.Named("COUNT")), UiKit.Ink) + 4f;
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
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Offer_Held", free.Named("FREE")), UiKit.Faint, GameFont.Tiny) + 10f;

            // How the word goes out.
            y = Heading(y, w, Services.W("CC_Svc_Window_Word"));
            string word = way == WordWay.None ? wayWhy : Services.W(way == WordWay.Comms ? "CC_Svc_Word_Comms" : "CC_Svc_Word_Fire", (by?.LabelShort ?? "?").Named("PAWN"),
                Services.WayWords(way, map).Named("MEANS"), PlayFire.Cost.Named("COUNT"));
            y += UiKit.Paragraph(0f, y, w, word, way == WordWay.None ? UiKit.Soon : UiKit.Ink) + 4f;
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
    /// A bounty posted (Services/Bounties.cs): how far the word has gone, in steps, the offers that came, each people with why
    /// they would and what they ask, each taken in one of its coins with a button greyed with why not; and taking the bounty
    /// back. In Rimfolk's frame (key "BountyOffers"). Opened from This week, the button on its enemies and the Defenses page.
    /// </summary>
    public class Dialog_BountyOffers : FramedWindow
    {
        private readonly ServiceRequest request;
        private Vector2 scroll;
        private float viewH = 300f;

        protected override string FrameTitle => Services.W("CC_Svc_Offers_Title", (request?.about ?? "?").Named("ABOUT"));

        protected override Texture2D FrameIcon => Icons.Raid;

        public Dialog_BountyOffers(ServiceRequest request) : base("BountyOffers")
        {
            this.request = request;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(560f, UI.screenWidth - 40f), Mathf.Min(520f, UI.screenHeight - 40f));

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
                foreach (var o in heard)
                {
                    var card = new Rect(0f, y, w, 74f);
                    UiKit.Card(card, null, false, false);
                    UiKit.LabelFit(new Rect(card.x + 10f, card.y + 6f, w - 20f, 24f), Services.W("CC_Svc_Offer_Line", Services.People(o.people).Named("PEOPLE"),
                        Services.W("CC_Svc_Reason_" + o.why).Named("WHY")), UiKit.Ink);
                    float bx = card.x + 10f;
                    foreach (var pay in Services.Ways(o))
                    {
                        string label = Services.W("CC_Svc_TakeFor", Services.Coin(pay, o.silver, o.goods, o.count).Named("PRICE"));
                        float bw = UiKit.ActButtonWidth(label);
                        if (bx + bw > card.xMax - 10f) break;
                        if (UiKit.ActButton(new Rect(bx, card.y + 36f, bw, 28f), label, Services.AcceptWhyNot(r, o, pay), Services.W("CC_Svc_TakeFor_Tip")))
                        {
                            Services.Accept(r, o, pay);
                            Close();
                            break;
                        }
                        bx += bw + 8f;
                    }
                    y += card.height + 8f;
                }
                viewH = Mathf.Max(y + 4f, 100f);
                Widgets.EndScrollView();
                if (UiKit.ActButton(new Rect(foot.x, foot.y, 200f, 30f), Services.W("CC_Svc_Withdraw"), null, Services.W("CC_Svc_Withdraw_Tip")))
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
    }
}
