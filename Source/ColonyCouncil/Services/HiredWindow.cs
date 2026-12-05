using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Asking for guards or an escort (Services/Guards.cs, Escorts.cs): how many fighters (as many as the colony's wealth
    /// draws), for guards how long (a season, or open-ended while paid), how they live (their own camp at a spot the colony
    /// picks, feeding themselves; or the colony's beds and meals, cheaper) and how they are paid (by the day, or a season
    /// ahead for less); what the colony offers (its price as a chip and the parts it is made of, half again for more
    /// answers, goods allowed); who hears it (anyone, or one people, each by its icon with why, how likely as dots, and how
    /// many of the colony's enemies it is at war with too, the raiders its fighters would fight); how the word goes out.
    /// "Post the request" greyed with why not. In Rimfolk's frame (key "Hire"). Opened from the board.
    /// </summary>
    public class Dialog_Hire : FramedWindow
    {
        /// <summary>The choices, kept while the colony picks a spot on the map for their camp.</summary>
        public class Draft
        {
            public int fighters = 3, days = HiredMath.SeasonDays;
            public GuardLiving living = GuardLiving.Beds;
            public ServicePayWhen when = ServicePayWhen.PerDay;
            public IntVec3 spot = IntVec3.Invalid;
            public Faction to;
            public bool generous, goodsOk = true;
        }

        private readonly Map map;
        private readonly HiredWork kind;
        private readonly Draft d;
        private Vector2 scroll;
        private float viewH = 700f;

        private bool dirty = true;
        private float workedAt = -1f;
        private List<Bounties.Taker> takers = new List<Bounties.Taker>();
        private int price, free, most, beds;
        private WordWay way;
        private string wayWhy, postWhy;
        private Pawn by;
        private Faction basis;

        private static string W(string key, params NamedArgument[] args) => Hired.W(key, args);

        protected override string FrameTitle => W(kind == HiredWork.Escort ? "CC_Hire_Win_TitleEscort" : "CC_Hire_Win_TitleGuards");

        protected override Texture2D FrameIcon => HiredUi.KindIcon(kind);

        public Dialog_Hire(Map map, HiredWork kind, Draft draft = null) : base("Hire")
        {
            this.map = map;
            this.kind = kind;
            d = draft ?? new Draft();
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(640f, UI.screenWidth - 40f), Mathf.Min(760f, UI.screenHeight - 40f));

        private void Work()
        {
            dirty = false;
            workedAt = Time.realtimeSinceStartup;
            most = HiredMath.AskMost(map.wealthWatcher?.WealthTotal ?? 0f);
            d.fighters = Mathf.Clamp(d.fighters, ServiceMath.GuardsLeast, most);
            if (kind == HiredWork.Escort)
            {
                d.days = 0;
                d.when = ServicePayWhen.PerDay;
            }
            if (d.living == GuardLiving.Camp && !CampTracker.Enabled) d.living = GuardLiving.Beds;
            takers = Hired.Takers(map, kind, d.generous, kind == HiredWork.Guards && d.days == 0);
            if (d.to != null && !takers.Any(t => t.people == d.to)) d.to = null;
            basis = d.to ?? takers.FirstOrDefault()?.people;
            price = Hired.Fair(kind, d.fighters, basis, d.living, d.when, d.generous);
            free = PlayCarry.Have(map, "silver", ThingDefOf.Silver);
            var draft = new ServiceContract { home = map, pawns = new List<Pawn>(), beds = Guards.MarkedBeds(map) };
            beds = Guards.BedsFor(draft).Sum(b => b.SleepingSlotsCount);
            way = Services.Means(map, d.to, takers, out wayWhy, out by);
            postWhy = takers.Count == 0 ? Services.W("CC_Svc_Why_NobodyAtAll")
                : kind == HiredWork.Escort && !RimfolkPatches.On ? W("CC_Hire_Why_Hooks")
                : kind == HiredWork.Guards && d.living == GuardLiving.Camp && !CampTracker.Enabled ? W("CC_Hire_Why_CampsOff")
                : Services.PostWhyNot(map, price, kind) ?? wayWhy;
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
                Contents(inRect);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("hired: the request window", e);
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
            y += UiKit.Paragraph(0f, y, w, W(kind == HiredWork.Escort ? "CC_Hire_Win_IntroEscort" : "CC_Hire_Win_IntroGuards"), UiKit.Faint, GameFont.Tiny) + 10f;

            // How many: a row of numbers, as many as the colony's wealth draws.
            y = Heading(y, w, W("CC_Hire_Win_HowMany"));
            for (int n = ServiceMath.GuardsLeast; n <= ServiceMath.GuardsMost; n++)
            {
                var r = new Rect((n - ServiceMath.GuardsLeast) * 46f, y, 40f, 32f);
                bool on = d.fighters == n;
                bool can = n <= most;
                UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, can);
                UiKit.LabelFit(r, n.ToString(), can ? (on ? UiKit.Gold : UiKit.Ink) : UiKit.Dim, GameFont.Medium, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(r, can ? W("CC_Hire_Win_Count_Tip", n.Named("COUNT")) : W("CC_Hire_Win_Count_TooMany", most.Named("COUNT")));
                if (can && Widgets.ButtonInvisible(r))
                {
                    d.fighters = n;
                    dirty = true;
                }
            }
            y += 38f;
            y += UiKit.Paragraph(0f, y, w, W("CC_Hire_Win_Most", most.Named("COUNT")), UiKit.Faint, GameFont.Tiny) + 10f;

            if (kind == HiredWork.Guards)
            {
                // How long.
                y = Heading(y, w, W("CC_Hire_Win_HowLong"));
                y = Choice(y, w, HiredUi.GuardsIcon, W("CC_Hire_Win_Season"), W("CC_Hire_Win_Season_Line"), d.days > 0, () => d.days = HiredMath.SeasonDays, null);
                y = Choice(y, w, HiredUi.BoardIcon, W("CC_Hire_Win_Open"), W("CC_Hire_Win_Open_Line"), d.days == 0, () => d.days = 0, null) + 6f;

                // How they live.
                y = Heading(y, w, W("CC_Hire_Win_Living"));
                string campNote = d.spot.IsValid ? (Guards.SpotOk(map, d.spot) ? W("CC_Hire_Win_SpotPicked") : W("CC_Hire_Win_SpotBad")) : W("CC_Hire_Win_SpotTheirs");
                y = Choice(y, w, HiredUi.IconOf(ThingDefOf.Campfire), W("CC_Hire_Win_Camp"), W("CC_Hire_Win_Camp_Line") + " " + campNote, d.living == GuardLiving.Camp,
                    () => d.living = GuardLiving.Camp, CampTracker.Enabled ? null : W("CC_Hire_Why_CampsOff"));
                if (d.living == GuardLiving.Camp && UiKit.ActButton(new Rect(w - 170f, y - 38f, 160f, 26f), W("CC_Hire_Win_PickSpot"), null, W("CC_Hire_Win_PickSpot_Tip"))) PickSpot();
                string bedNote = W(beds >= d.fighters ? "CC_Hire_Win_BedsEnough" : "CC_Hire_Win_BedsShort", beds.Named("COUNT"), d.fighters.Named("NEED"));
                y = Choice(y, w, HiredUi.IconOf(ThingDefOf.Bed), W("CC_Hire_Win_Beds"), W("CC_Hire_Win_Beds_Line") + " " + bedNote, d.living == GuardLiving.Beds, () => d.living = GuardLiving.Beds,
                    null) + 6f;

                // How they are paid.
                y = Heading(y, w, W("CC_Hire_Win_Paid"));
                y = Choice(y, w, HiredUi.IconOf(ThingDefOf.Silver), W("CC_Hire_Win_ByDay"), W("CC_Hire_Win_ByDay_Line", ServiceMath.PayEveryDays.Named("DAYS")), d.when == ServicePayWhen.PerDay,
                    () => d.when = ServicePayWhen.PerDay, null);
                y = Choice(y, w, HiredUi.IconOf(ThingDefOf.Silver), W("CC_Hire_Win_BySeason"), W("CC_Hire_Win_BySeason_Line", (1f - ServiceMath.SeasonDiscount).ToStringPercent().Named("LESS")),
                    d.when == ServicePayWhen.PerSeason, () => d.when = ServicePayWhen.PerSeason, null) + 6f;
            }

            // What the colony offers: the price as a chip, and what it is made of.
            y = Heading(y, w, Services.W("CC_Svc_Window_Offer"));
            HiredUi.Silver(0f, y, price, Hired.Per(kind, d.when), W("CC_Hire_Win_Price_Tip"));
            if (basis != null) UiKit.LabelFit(new Rect(180f, y, w - 180f, 22f), W("CC_Hire_Win_PriceBasis", Services.People(basis).Named("PEOPLE")), UiKit.Faint, GameFont.Tiny);
            y += 28f;
            y += HiredUi.PriceBar(0f, y, w, Parts()) + 6f;
            bool g = d.generous;
            UiKit.Toggle(new Rect(0f, y, w, 24f), Services.W("CC_Svc_Offer_Generous"), ref g, Services.W("CC_Svc_Offer_Generous_Tip"));
            if (g != d.generous)
            {
                d.generous = g;
                dirty = true;
            }
            y += 28f;
            bool k = d.goodsOk;
            UiKit.Toggle(new Rect(0f, y, w, 24f), W("CC_Hire_Win_Goods"), ref k, W("CC_Hire_Win_Goods_Tip"));
            d.goodsOk = k;
            y += 28f;
            HiredUi.Silver(0f, y, free, W("CC_Hire_Win_Free"), W("CC_Hire_Win_Held"));
            y += 30f;

            // Who hears it.
            y = Heading(y, w, Services.W("CC_Svc_Window_Who"));
            y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Window_WhoHow"), UiKit.Faint, GameFont.Tiny) + 6f;
            if (takers.Count == 0) y += UiKit.Paragraph(0f, y, w, Services.W("CC_Svc_Why_NobodyAtAll"), UiKit.Faint) + 6f;
            else
            {
                if (Widgets.RadioButtonLabeled(new Rect(0f, y, w, 26f), Services.W("CC_Svc_To_Anyone"), d.to == null))
                {
                    d.to = null;
                    dirty = true;
                }
                y += 30f;
                foreach (var t in takers.Take(8)) y = TakerRow(t, y, w);
                y += 4f;
            }

            // How the word goes out.
            y = Heading(y, w, Services.W("CC_Svc_Window_Word"));
            string word = way == WordWay.None ? wayWhy : Services.W(way == WordWay.Comms ? "CC_Svc_Word_Comms" : "CC_Svc_Word_Fire", (by?.LabelShort ?? "?").Named("PAWN"),
                Services.WayWords(way, map).Named("MEANS"), PlayFire.Cost.Named("COUNT"));
            if (by != null) UiKit.PawnChip(0f, y, by, 24f, false);
            y += UiKit.Paragraph(by != null ? 30f : 0f, y + 2f, w - 30f, word, way == WordWay.None ? UiKit.Soon : UiKit.Ink) + 6f;
            y += UiKit.Paragraph(0f, y, w, W(kind == HiredWork.Escort ? "CC_Hire_Win_AfterEscort" : "CC_Hire_Win_AfterGuards"), UiKit.Faint, GameFont.Tiny) + 6f;
            viewH = Mathf.Max(y + 4f, 100f);
            Widgets.EndScrollView();

            var post = new Rect(foot.xMax - 220f, foot.y, 220f, 30f);
            if (UiKit.ActButton(post, W("CC_Hire_Win_Post"), postWhy, W("CC_Hire_Win_Post_Tip")))
            {
                var r = new ServiceRequest
                {
                    kind = kind, home = map, to = d.to, about = Hired.About(kind, d.fighters, d.days), silver = price, goodsOk = d.goodsOk, generous = d.generous,
                    fighters = d.fighters, days = kind == HiredWork.Guards ? d.days : 0, living = d.living, spot = d.living == GuardLiving.Camp ? d.spot : IntVec3.Invalid,
                    payWhen = kind == HiredWork.Guards ? d.when : ServicePayWhen.OnDone
                };
                if (Services.Post(r, takers)) Close();
                else dirty = true;
            }
            if (UiKit.ActButton(new Rect(foot.x, foot.y, 140f, 30f), "CancelButton".Translate(), null)) Close();
        }

        /// <summary>The price's parts: the fighters' wages, their camp's extra, a season ahead's discount, half again.</summary>
        private List<(string, float, Color)> Parts()
        {
            int age = basis != null ? Peoples.AgeOf(basis) : (int)Ages.Ours;
            bool mercs = Bounties.Mercenaries(basis);
            float each = HiredMath.DayWageEach(age) * (kind == HiredWork.Escort ? ServiceMath.EscortFactor : 1f) * (mercs ? ServiceMath.MercenaryWage : 1f);
            float days = kind == HiredWork.Guards && d.when == ServicePayWhen.PerSeason ? HiredMath.SeasonDays * ServiceMath.SeasonDiscount : 1f;
            float wages = each * d.fighters * days;
            float camp = kind == HiredWork.Guards && d.living == GuardLiving.Camp ? wages * (ServiceMath.CampExtra - 1f) : 0f;
            float extra = d.generous ? (wages + camp) * 0.5f : 0f;
            return new List<(string, float, Color)>
            {
                (W("CC_Hire_Part_Wages"), wages, UiKit.Cool),
                (W("CC_Hire_Part_Camp"), camp, UiKit.Warm),
                (W("CC_Hire_Part_Generous"), extra, UiKit.Gold)
            };
        }

        /// <summary>A people that would take it: its icon and name, why, how likely as dots, and the colony's enemies it is at war with too.</summary>
        private float TakerRow(Bounties.Taker t, float y, float w)
        {
            var r = new Rect(0f, y, w, 30f);
            if (Widgets.RadioButtonLabeled(new Rect(0f, y + 2f, 24f, 24f), "", d.to == t.people) || Widgets.ButtonInvisible(r))
            {
                d.to = t.people;
                dirty = true;
            }
            if (d.to == t.people) Widgets.DrawBoxSolid(r, UiKit.WithAlpha(UiKit.Gold, 0.08f));
            float x = 28f;
            x += HiredUi.People(x, y + 4f, t.people, 220f) + 8f;
            UiKit.LabelFit(new Rect(x, y + 4f, 150f, 22f), Services.W("CC_Svc_Reason_" + t.why), UiKit.Faint, GameFont.Tiny);
            x += 154f;
            HiredUi.Likely(x, y + 6f, t.chance);
            x += 40f;
            int shared = Hired.SharedFoes(t.people, out int foes);
            if (foes > 0 && x < w - 60f)
                UiKit.LabelFit(new Rect(x, y + 4f, w - x, 22f), W("CC_Hire_Win_Foes", shared.Named("COUNT"), foes.Named("ALL")), shared > 0 ? UiKit.Ink : UiKit.Soon, GameFont.Tiny);
            TooltipHandler.TipRegion(r, W("CC_Hire_Win_Foes_Tip"));
            return y + 32f;
        }

        /// <summary>A choice as a card: its icon, its name and what it means, lit when chosen, greyed with why not.</summary>
        private float Choice(float y, float w, Texture2D icon, string title, string line, bool on, Action pick, string why)
        {
            Text.Font = GameFont.Tiny;
            float lh = Text.CalcHeight(line, w - 60f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(48f, 28f + lh + 6f);
            var r = new Rect(0f, y, w, h);
            UiKit.Card(r, on ? UiKit.Gold : (Color?)null, on, why == null);
            if (icon != null) UiKit.Icon(new Rect(10f, y + 10f, 26f, 26f), icon, why == null ? Color.white : UiKit.Dim);
            UiKit.LabelFit(new Rect(46f, y + 4f, w - 56f, 24f), title, why == null ? (on ? UiKit.Gold : UiKit.Ink) : UiKit.Dim);
            UiKit.Paragraph(46f, y + 26f, w - 56f, line, UiKit.Faint, GameFont.Tiny);
            if (why != null) TooltipHandler.TipRegion(r, why);
            else if (!on && Widgets.ButtonInvisible(r))
            {
                pick();
                dirty = true;
            }
            return y + h + 6f;
        }

        /// <summary>The colony picks the spot for their camp on the map: the window closes and opens again once it is picked.</summary>
        private void PickSpot()
        {
            var draft = d;
            var home = map;
            var k = kind;
            Close();
            Pages.LeaveForMap();
            var parms = new TargetingParameters { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false, canTargetItems = false };
            Find.Targeter.BeginTargeting(parms, t =>
            {
                if (t.IsValid) draft.spot = t.Cell;
                Find.WindowStack.Add(new Dialog_Hire(home, k, draft));
            }, null, null, null, false);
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
}
