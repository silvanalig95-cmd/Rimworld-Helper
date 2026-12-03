using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    public partial class Camp
    {
        /// <summary>Who's there and how long they've been and will be (for the World page).</summary>
        public string StatusLine()
        {
            var here = Here;
            string who = TextUtil.JoinAnd(here.Take(4).Select(p => p.LabelShort).ToList());
            if (here.Count > 4) who += " " + "CC_Camp_AndMore".Translate(here.Count - 4).Resolve();
            switch (phase)
            {
                case CampPhase.Coming: return "CC_Camp_Status_Coming".Translate(who, place ?? "").Resolve();
                case CampPhase.Building: return "CC_Camp_Status_Building".Translate(who, place ?? "").Resolve();
                case CampPhase.Living:
                    int left = untilTick - Find.TickManager.TicksGame;
                    return (left > 0 ? "CC_Camp_Status_Living" : "CC_Camp_Status_Overstaying").Translate(who, place ?? "", TextUtil.DaysString(Mathf.Max(GenDate.TicksPerHour, Find.TickManager.TicksGame - arrivedTick)), TextUtil.DaysString(Mathf.Max(GenDate.TicksPerHour, left))).Resolve();
                case CampPhase.Fighting: return "CC_Camp_Status_Fighting".Translate(who).Resolve();
                default: return "CC_Camp_Status_Leaving".Translate(who).Resolve();
            }
        }

        public List<string> TermNames()
        {
            var list = new List<string>();
            if (termFee) list.Add("CC_Camp_Term_FeeAmount".Translate(fee).Resolve());
            if (termShare) list.Add("CC_Camp_Term_Share".Translate());
            if (termBoundary) list.Add("CC_Camp_Term_Boundary".Translate());
            if (termLimit) list.Add("CC_Camp_Term_Limit".Translate());
            return list;
        }

        public string TermsLine() => AnyTerms ? "CC_Camp_TermsNow".Translate(TextUtil.JoinAnd(TermNames())).Resolve() : "CC_Camp_NoTerms".Translate().Resolve();

        public string TakenLine() => "CC_Camp_TakenSoFar".Translate(treesFelled, animalsHunted).Resolve();
    }

    /// <summary>The camp on the World page: who, how long, terms, tension, and a way to talk to them.</summary>
    public static class CampPanel
    {
        public static float Section(float y, float w)
        {
            // The colony in view's camps (each colony has its own).
            var map = InView;
            var h = CampTracker.HoldingAt(map);
            if (h != null && h.Active && h.map != null && Find.Maps.Contains(h.map)) y = Card(h, y, w, true);
            // Every camp visiting the land, the first come first (camps side by side: CampCrowds.cs).
            var here = CampTracker.VisitorsAt(map).Where(c => c.Active && c.map != null && Find.Maps.Contains(c.map)).ToList();
            foreach (var c in here) y = Card(c, y, w, false);
            return NoCamp(y, w, here.Count);
        }

        /// <summary>The colony in view: the map on screen when it's a home, else the seat (on the ground).</summary>
        private static Map InView
        {
            get
            {
                var m = Find.CurrentMap;
                return m != null && Homes.IsHome(m) && !MapFacts.InVacuum(m) ? m : HappeningTracker.HomeMap();
            }
        }

        /// <summary>One camp's card: the visitors, or the neighbours settled for good.</summary>
        private static float Card(Camp c, float y, float w, bool neighbours)
        {
            y += UiKit.SectionTitle(0f, y, w, (neighbours ? "CC_Holding_Section" : "CC_Camp_Section").Translate(), Icons.Visitor, UiKit.StrangerColor);
            var lines = new List<string> { neighbours ? c.HoldingLine() : c.StatusLine(), c.TermsLine() };
            // The old camp's site they hold (CampGround.cs), and a band come against them (CampRaid.cs).
            string ground = c.GroundPanelLine();
            if (ground != null) lines.Add(ground);
            string band = c.BandPanelLine();
            if (band != null) lines.Add(band);
            if (c.Settled && c.treesFelled + c.animalsHunted > 0) lines.Add(c.TakenLine());
            if (c.trader != null) lines.Add("CC_Camp_TraderLine".Translate(c.trader.Named("X")).Resolve());
            // What brought them, read from the land (CampSeekers.cs).
            string came = neighbours ? null : c.SeekPanelLine();
            if (came != null) lines.Add(came);
            string animals = c.Settled ? c.AnimalsText() : null;
            if (animals != null) lines.Add("CC_Camp_AnimalsLine".Translate(animals).Resolve());
            string text = string.Join("\n", lines);
            Text.Font = GameFont.Small;
            float textW = w - 20f;
            float textH = Text.CalcHeight(text, textW);
            // Who is there, as faces (looked at once a second, not every frame).
            var here = UiCache.Get(c, 78, () => c.Here);
            float facesH = here.Count > 0 ? DialogsUi.Faces(0f, 0f, textW, here, CampFace, UiKit.StrangerColor, false) + 6f : 0f;
            // The old site they moved into: how far it has grown and what of it stands (CampSitesUI.cs).
            float siteH = CampSitesPanel.CampSiteHeight(c, textW);
            float h = 8f + 26f + facesH + textH + 6f + siteH + UiKit.MeterHeight + 8f + 30f + 8f;
            var r = new Rect(0f, y, w, h);
            UiKit.Card(r, UiKit.WithAlpha(TensionColor(c.tension), 0.7f), false, false);
            float cy = r.y + 8f;
            float chipW = 0f;
            if (c.faction != null)
            {
                float maxChip = Mathf.Min(220f, w * 0.45f);
                chipW = UiKit.FactionChipWidth(c.faction, 22f, maxChip);
                UiKit.FactionChip(r.xMax - 10f - chipW, cy, c.faction, 22f, maxChip);
            }
            UiKit.LabelFit(new Rect(r.x + 10f, cy, w - chipW - 30f, 24f), neighbours ? c.HoldingName.CapitalizeFirst() : c.kind.LabelCap.ToString(), UiKit.StrangerColor);
            cy += 26f;
            if (facesH > 0f)
            {
                DialogsUi.Faces(r.x + 10f, cy, textW, here, CampFace, UiKit.StrangerColor);
                cy += facesH;
            }
            Widgets.Label(new Rect(r.x + 10f, cy, textW, textH), text);
            cy += textH + 6f;
            if (siteH > 0f)
            {
                CampSitesPanel.CampSite(c, r.x + 10f, cy, textW);
                cy += siteH;
            }
            UiKit.Meter(new Rect(r.x + 10f, cy, Mathf.Min(textW, 360f), UiKit.MeterHeight), c.tension / 100f, TensionColor(c.tension),
                "CC_Camp_TensionLabel".Translate(), c.TensionWord, null, "CC_Camp_TensionTip".Translate());
            cy += UiKit.MeterHeight + 8f;
            float bx = r.x + 10f;
            if (c.CanTalk)
            {
                if (UiKit.Button(new Rect(bx, cy, 180f, 28f), "CC_Camp_Talk".Translate())) CampAnswers.Talk(c, false);
                bx += 188f;
            }
            if (UiKit.Button(new Rect(bx, cy, 160f, 28f), "CC_Camp_Show".Translate())) CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(c.center, c.map));
            return y + h + 14f;
        }

        /// <summary>
        /// Below the camps (or none on the land): one faint line on why no other has come or that one could any day, how many
        /// camps the land takes at the setting's level, the diary, and the old camps' sites, each a card with its stage, what
        /// stands there and who held it (CampSitesPanel.Sites).
        /// </summary>
        private static float NoCamp(float y, float w, int here)
        {
            var tracker = CampTracker.Instance;
            if (tracker == null || !CampTracker.Enabled) return y;
            var map = InView;
            if (map == null) return y;
            var home = tracker.HomeOf(map);
            string why = UiCache.Get(home, 73, () => tracker.WhyNotForPlayer(map));
            if (why.NullOrEmpty()) return CampSitesPanel.Sites(y, w, map);
            string text = (here == 0 ? "CC_Camp_NoneLine".Translate().Resolve() + " " : "") + why;
            string room = UiCache.Get(home, 76, () => CampCrowds.RoomLine(map));
            if (!room.NullOrEmpty() && (here > 0 || CampCrowds.CapAt(map) > 1)) text += " " + room;
            string known = UiCache.Get(tracker, 74, () => CampReturns.KnownLine());
            if (!known.NullOrEmpty()) text += " " + known;
            string diary = UiCache.Get(home, 75, () => home.DiaryLine());
            if (!diary.NullOrEmpty()) text += " " + diary;
            UiKit.Icon(new Rect(2f, y + 2f, 16f, 16f), Icons.Visitor, UiKit.Dim);
            float h = UiKit.Paragraph(24f, y, w - 24f, text, UiKit.Faint, GameFont.Tiny);
            TooltipHandler.TipRegion(new Rect(0f, y, w, h), "CC_Camp_NoneTip".Translate() + "\n\n" + "CC_CampCrowd_PanelTip".Translate());
            // The old camps' sites on the land, each a card: how far it has grown, what stands, who held it (CampSitesUI.cs).
            return CampSitesPanel.Sites(y + h + 10f, w, map);
        }

        /// <summary>The size of a face of the camp's people, on its card and in the talk.</summary>
        public const float CampFace = 24f;

        public static Color TensionColor(float t) => t >= 70f ? UiKit.Bad : t >= 40f ? UiKit.Warn : t >= 15f ? UiKit.Gold : UiKit.Good;
    }

    /// <summary>
    /// Talking to a camp: their trader, the terms of their stay, gifts, hiring some of them, and asking them to go (or
    /// making them). In Rimfolk's frame (key "Camp"), the camp's name in the title bar; wider, its acts take more room.
    /// </summary>
    public class Dialog_Camp : FramedWindow
    {
        private readonly Camp camp;
        private bool fee, share, boundary, limit;
        private string reply;
        private Vector2 scroll;
        private float height = 600f;

        protected override string FrameTitle => camp == null ? "" : Title;

        private string Title => camp.holding ? camp.HoldingName.CapitalizeFirst() : camp.kind.LabelCap.ToString();

        protected override Texture2D FrameIcon => Icons.Visitor;

        /// <summary>A row's acts and switches: as wide as they were, more on a wider window (DialogsMath).</summary>
        private static float actW = 360f, checkW = 460f;

        /// <summary>One of the asks as its row shows it: its words, its tooltip, and why it can't be asked now (null: it can).</summary>
        private sealed class AskRow
        {
            public CampAsk ask;
            public string label, tip, why;
        }

        /// <summary>
        /// The asks' rows and the silver at hand, worked out once a second and again after each click here, not on every GUI
        /// event: the game is paused while a camp is talked to, so nothing else changes them meanwhile, and an ask is checked
        /// again as it is made (Camp.DoAsk).
        /// </summary>
        private readonly List<AskRow> askRows = new List<AskRow>();
        private int silverNow;
        /// <summary>Who of the camp is there now, as faces under its state (looked at with the rows).</summary>
        private List<Pawn> hereNow = new List<Pawn>();
        private string atHand;
        private float lookedAt = -10f;
        private bool stale = true;

        public Dialog_Camp(Camp camp, bool terms) : base("Camp")
        {
            this.camp = camp;
            fee = camp.termFee;
            share = camp.termShare;
            boundary = camp.termBoundary;
            limit = camp.termLimit;
            doCloseX = true;
            doCloseButton = true;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
        }

        // Within the screen with Rimfolk's moving windows off too (a 1280 by 720 screen is 720 high).
        public override Vector2 InitialSize => new Vector2(640f, Mathf.Min(720f, UI.screenHeight - 40f));

        protected override void DoFramedContents(Rect inRect)
        {
            // Leaving or at war since it was opened: nothing left to talk about (and no silver to hand over).
            if (camp == null || !camp.CanTalk)
            {
                Close();
                return;
            }
            float top = UiKit.DialogHeader(inRect, TitleInBar, Icons.Visitor, Title, camp.faction?.Name ?? "", null, null, 0f, null);
            actW = FramedWindowsMath.DialogActWidth(inRect.width, 360f);
            checkW = FramedWindowsMath.DialogActWidth(inRect.width, 460f);
            var outRect = new Rect(inRect.x, inRect.y + top, inRect.width, inRect.height - top - 50f);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float w = view.width;
                float y = 0f;
                LookAgain();
                y += UiKit.Paragraph(0f, y, w, camp.StatusLine() + "\n" + camp.TermsLine(), Color.white) + 6f;
                if (hereNow.Count > 0) y += DialogsUi.Faces(0f, y, w, hereNow, CampPanel.CampFace, UiKit.StrangerColor) + 8f;
                UiKit.Meter(new Rect(0f, y, Mathf.Min(w, 360f), UiKit.MeterHeight), camp.tension / 100f, CampPanel.TensionColor(camp.tension),
                    "CC_Camp_TensionLabel".Translate(), camp.TensionWord, null, "CC_Camp_TensionTip".Translate());
                y += UiKit.MeterHeight + 8f;
                if (!reply.NullOrEmpty()) y += UiKit.Paragraph(0f, y, w, reply, UiKit.Quote) + 8f;
                bool here = camp.Settled || camp.phase == CampPhase.Coming;

                // Trade
                if (camp.trader != null)
                {
                    y += UiKit.SectionTitle(0f, y, w, "CC_Camp_Dlg_Trade".Translate(), Icons.Trader, UiKit.Gold);
                    y += UiKit.Paragraph(0f, y, w, "CC_Camp_Dlg_TradeHow".Translate(camp.trader.Named("X")).Resolve(), UiKit.Faint) + 4f;
                    if (UiKit.Button(new Rect(0f, y, 200f, 28f), "CC_Camp_Dlg_ShowTrader".Translate(camp.trader.Named("X")).Resolve()))
                    {
                        CameraJumper.TryJumpAndSelect(camp.trader);
                        Close();
                    }
                    y += 36f;
                }

                // Terms
                y += UiKit.SectionTitle(0f, y, w, "CC_Camp_Dlg_Terms".Translate(), Icons.Decree, UiKit.Info);
                y += UiKit.Paragraph(0f, y, w, "CC_Camp_Dlg_TermsHow".Translate(), UiKit.Faint) + 4f;
                Check(ref y, w, "CC_Camp_Term_Fee".Translate().CapitalizeFirst(), ref fee, "CC_Camp_Term_Fee_Tip".Translate(), camp.kind.canPay);
                Check(ref y, w, "CC_Camp_Term_Share".Translate().CapitalizeFirst(), ref share, "CC_Camp_Term_Share_Tip".Translate(), camp.kind.huntsPerDay > 0f);
                Check(ref y, w, "CC_Camp_Term_Boundary".Translate().CapitalizeFirst(), ref boundary, "CC_Camp_Term_Boundary_Tip".Translate(), true);
                Check(ref y, w, "CC_Camp_Term_Limit".Translate().CapitalizeFirst(), ref limit, "CC_Camp_Term_Limit_Tip".Translate(), !camp.holding);
                bool changed = fee != camp.termFee || share != camp.termShare || boundary != camp.termBoundary || limit != camp.termLimit;
                if (Button(ref y, "CC_Camp_Dlg_PutTerms".Translate(), changed && here, here ? null : "CC_Camp_Dlg_NotYet".Translate().ToString()))
                {
                    reply = CampAnswers.SetTerms(camp, fee, share, boundary, limit);
                    fee = camp.termFee;
                    share = camp.termShare;
                    boundary = camp.termBoundary;
                    limit = camp.termLimit;
                }
                y += 6f;

                // Gifts and hiring
                y += UiKit.SectionTitle(0f, y, w, "CC_Camp_Dlg_Goodwill".Translate(), Icons.Heart, UiKit.Good);
                int gift = CampAnswers.GiftSize(camp);
                int silver = silverNow;
                // The colony's silver at hand, as the price beside each act is: the silver's own icon and the amount.
                DialogsUi.Silver(0f, y, silver, atHand ??= "CC_UiDlg_AtHand".Translate().Resolve());
                y += DialogsUi.ChipH + 6f;
                if (Button(ref y, "CC_Camp_Opt_Gift".Translate(gift.Named("COUNT")).Resolve(), silver >= gift, silver >= gift ? null : NotEnough(gift), null, null, gift))
                    reply = CampAnswers.Gift(camp, gift);
                var willing = camp.willing.Where(p => p != null && camp.Here.Contains(p)).ToList();
                if (willing.Count == 0) y += UiKit.Paragraph(0f, y, w, "CC_Camp_Dlg_NoHire".Translate(), UiKit.Faint) + 4f;
                foreach (var p in willing)
                {
                    int price = CampAnswers.HirePrice(p);
                    if (Button(ref y, "CC_Camp_Dlg_Hire".Translate(p.Named("X"), price.Named("COUNT")).Resolve(), here && silver >= price, silver >= price ? null : NotEnough(price), p, null, price))
                    {
                        CampAnswers.Hire(camp, p, price);
                        reply = null;
                    }
                }
                y += 6f;

                // What the colony can ask of this kind of camp (CampAsks.cs): play at a feast, sit vigil, teach, sell a beast.
                if (askRows.Count > 0)
                {
                    y += UiKit.SectionTitle(0f, y, w, "CC_CampAsk_Section".Translate(), Icons.Visitor, UiKit.StrangerColor);
                    foreach (var row in askRows)
                        if (Button(ref y, row.label, row.why == null, row.why, null, row.tip)) reply = camp.DoAsk(row.ask);
                    y += 6f;
                }

                // Ending it
                y += UiKit.SectionTitle(0f, y, w, "CC_Camp_Dlg_Leave".Translate(), Icons.Warning, UiKit.Warn);
                bool canAsk = camp.phase != CampPhase.Leaving && camp.phase != CampPhase.Fighting;
                if (Button(ref y, "CC_Camp_Opt_AskGift".Translate(gift.Named("COUNT")).Resolve(), canAsk && silver >= gift, silver >= gift ? null : NotEnough(gift), null, null, gift))
                {
                    CampAnswers.AskToLeavePaid(camp, gift);
                    Close();
                }
                if (Button(ref y, "CC_Camp_Opt_AskLeave".Translate(), canAsk, null, null, "CC_Camp_Opt_AskLeave_Tip".Translate()))
                {
                    CampAnswers.AskToLeave(camp, 0);
                    Close();
                }
                if (Button(ref y, "CC_Camp_Opt_Force".Translate(), canAsk, null, null, "CC_Camp_Opt_Force_Tip".Translate()))
                {
                    var c = camp;
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("CC_Camp_Opt_Force_Confirm".Translate(c.faction?.Name ?? "?"), () =>
                    {
                        string told = CampAnswers.DriveOff(c);
                        // direct: the answer to the player's click on "drive them off", with the threat's sound.
                        if (!told.NullOrEmpty()) Messages.Message(told, c.Look, MessageTypeDefOf.ThreatSmall, false);
                    }, true));
                    Close();
                }
                y += UiKit.Paragraph(0f, y, w, "CC_Camp_Dlg_Arrest".Translate(), UiKit.Faint) + 6f;
                height = Mathf.Max(y + 10f, 100f);
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        private string NotEnough(int amount) => "CC_Dilemma_NotEnough".Translate(amount, ThingDefOf.Silver.label).ToString();

        /// <summary>The asks' rows and the silver at hand, again once a second or after a click here (<see cref="askRows"/>).</summary>
        private void LookAgain()
        {
            float now = Time.realtimeSinceStartup;
            if (!stale && now - lookedAt < 1f && now >= lookedAt) return;
            stale = false;
            lookedAt = now;
            silverNow = CampAnswers.Silver(camp.map);
            hereNow = camp.Here;
            askRows.Clear();
            if (camp.kind.asks == null) return;
            foreach (var a in camp.kind.asks)
            {
                if (a == null || a.theyAsk) continue;
                int cost = camp.AskCost(a);
                string thing = camp.AskThing(a);
                string why = camp.AskBlocked(a);
                string tip = a.tip.NullOrEmpty() ? null : camp.Format(a.tip, null, camp.AskColonist(a), cost, thing);
                askRows.Add(new AskRow { ask = a, label = camp.Format(a.label, null, camp.AskColonist(a), cost, thing), tip = tip, why = why });
            }
        }

        private static void Check(ref float y, float w, string label, ref bool value, string tip, bool possible)
        {
            var r = new Rect(0f, y, Mathf.Min(w, checkW), 26f);
            if (possible) UiKit.Toggle(r, label, ref value);
            else
            {
                bool off = false;
                UiKit.Toggle(r, label, ref off, null, true);
                tip += "\n\n" + "CC_Camp_Term_NotForThem".Translate();
            }
            TooltipHandler.TipRegion(r, tip);
            y += 28f;
        }

        /// <summary>A row's act, and what it costs as a silver chip beside it (a red foot when the colony is short); a click on it has the rows worked out again for the next frame.</summary>
        private bool Button(ref float y, string label, bool active, string why, Pawn portrait = null, string tip = null, int cost = 0)
        {
            float x = 0f;
            if (portrait != null)
            {
                UiKit.Portrait(new Rect(0f, y, 28f, 28f), portrait, UiKit.StrangerColor);
                x = 34f;
            }
            var r = new Rect(x, y, actW, 28f);
            bool clicked = UiKit.Button(r, label, ButtonKind.Normal, active);
            if (cost > 0) DialogsUi.Silver(r.xMax + 8f, y + (r.height - DialogsUi.ChipH) / 2f, cost, null, null, silverNow < cost);
            if (clicked) stale = true;
            string t = why ?? tip;
            if (!t.NullOrEmpty()) TooltipHandler.TipRegion(r, t);
            y += 34f;
            return clicked;
        }
    }
}
