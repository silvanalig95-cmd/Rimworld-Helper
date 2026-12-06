using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Region → World events (the player, 3 December 2026: "i really can't seem to find where in the rimworld menus i see
    /// current world events ... there should be a dedicated world event part of the ui somewhere ... Showing what the world
    /// event is about, what happened as a result of it etc", then "review and improve the world events page for just visual
    /// enhancement, clarity"). Under the view's header a strip says at a glance how many run, whether any waits on the
    /// colony and how many are over (lately), each a chip that goes to them. Then every world event running now, oldest first,
    /// a card each (UI/Region/WorldEventCards.cs: its head with its kind, people and where it stands, a question waiting,
    /// what it is about, the line of what happened and what may come, where it lies, who, the colony's part); below, those
    /// that are over, newest first, grouped by the season they ended in, a row each with the colony's part and the chips of
    /// what it changed, unfolding to how it ended. Reached from its tab, the lines above the letters (UI/WorldEventsCorner.cs:
    /// a click opens it at that event), History's strip (UI/WorldPages.cs), the search, the advisor's warnings of a world
    /// event, and its old address "Events". Shown at one event (<see cref="Show"/>), the page scrolls to its card and lights
    /// it a moment. The model is built at most once a second (World/WorldSituationsPanel.cs), and only what is in sight is drawn.
    /// </summary>
    public static class WorldEventsView
    {
        static WorldEventsView()
        {
            // The event shown is part of the way back (UI/Cards/Nav.cs).
            Nav.Filters(RegionView.Events, () => focusId > 0 ? focusId.ToString() : null, SetFocus);
        }

        private static Vector2 scroll;
        private static float height = 600f;
        /// <summary>The page's two sections, folding.</summary>
        private static readonly Folds folds = new Folds();
        /// <summary>What is unfolded for the session: a card's whole "what it is about" and its earlier steps, an ended one's row (all shut at first).</summary>
        private static readonly HashSet<string> opened = new HashSet<string>();
        /// <summary>The view's header's "?" (UI/UiKitViews.cs), made once.</summary>
        private static ViewHeadModel head;

        /// <summary>The running world event to scroll to and light (its id), and since when it is lit; or the ended ones to scroll to.</summary>
        private static int focusId = -1;
        private static float focusAt = -100f;
        private static bool scrollToFocus, scrollToOver;
        private const float LitSeconds = 4f, StripH = 26f;

        /// <summary>Opens the region window on World events at one running world event: its card scrolled to and lit a moment.</summary>
        public static void Show(int situationId)
        {
            SetFocus(situationId > 0 ? situationId.ToString() : null);
            Pages.Open(RegionView.Events);
        }

        private static void SetFocus(string text)
        {
            focusId = int.TryParse(text, out int id) ? id : -1;
            focusAt = Time.realtimeSinceStartup;
            scrollToFocus = focusId > 0;
        }

        // The strip's words, made again with the model (once a second).
        private static string sumRunning, sumWaiting, sumOver, sumRunningTip, sumWaitingTip, sumOverTip, stat, noneText;
        private static int wordsFor = -1;

        private static void StripWords(bool on)
        {
            int key = WorldSituationsPanel.running.Count * 10007 + WorldSituationsPanel.waitingCount * 101 + WorldSituationsPanel.over.Count * 7919
                      + WorldSituationsPanel.latelyCount + (on ? 1 << 30 : 0);
            if (key == wordsFor && sumRunning != null) return;
            wordsFor = key;
            int run = WorldSituationsPanel.running.Count, waits = WorldSituationsPanel.waitingCount, ended = WorldSituationsPanel.over.Count, lately = WorldSituationsPanel.latelyCount;
            stat = run > 0 ? "CC_WEv_Stat".Translate(run).Resolve() : on ? "CC_WEv_StatNone".Translate().Resolve() : null;
            sumRunning = "CC_WEv_Stat".Translate(run).Resolve();
            sumRunningTip = "CC_WEv_SumRunningTip".Translate().Resolve();
            sumWaiting = waits > 0 ? "CC_WEv_SumWaiting".Translate(waits).Resolve() : "CC_WEv_SumNoneWaiting".Translate().Resolve();
            sumWaitingTip = waits > 0 ? "CC_WEv_SumWaitingTip".Translate().Resolve() : "CC_WEv_SumNoneWaitingTip".Translate().Resolve();
            sumOver = lately > 0 ? "CC_WEv_SumOverLately".Translate(ended, lately).Resolve() : "CC_WEv_SumOver".Translate(ended).Resolve();
            sumOverTip = "CC_WEv_SumOverTip".Translate(WorldEventsMath.LatelyDays).Resolve();
            var inst = WorldSituations.Instance;
            noneText = !on ? "CC_EventsPg_Off".Translate().Resolve()
                : inst == null || inst.history.Count == 0
                    ? "CC_WS_QuietYet".Translate(Mathf.RoundToInt(ColonyCouncilMod.Settings.daysBetweenWorldSituations)).Resolve()
                    : "CC_WS_Quiet".Translate().Resolve();
        }

        public static void Draw(Rect rect)
        {
            WorldSituationsPanel.Refresh();
            var running = WorldSituationsPanel.running;
            var over = WorldSituationsPanel.over;
            bool on = ColonyCouncilMod.Settings?.worldSituations ?? false;
            StripWords(on);
            float top = UiKit.ViewHeader(rect, Icons.WorldEvent ?? Icons.World, "CC_Tab_Events".Translate(), "CC_WEv_Line".Translate(), stat, null, 0f, null,
                head ??= new ViewHeadModel { article = PagesMath.ArticleOf(RegionView.Events), settings = PagesMath.SettingsOf(RegionView.Events) });
            float sy = rect.y + top + 2f;
            // What people across the region say of the times (Story/Times/): one plain line at the strip's end, no meter.
            timesLine = Times.Line(out timesPeople);
            if (running.Count > 0 || over.Count > 0 || timesLine != null)
            {
                DrawStrip(new Rect(rect.x, sy, rect.width, StripH), running, over);
                sy += StripH + 8f;
            }
            var outRect = new Rect(rect.x, sy, rect.width, rect.yMax - sy);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float w = view.width, y = 0f;
                // Running now, oldest first.
                y += UiKit.FoldTitle(0f, y, w, WorldSituationsPanel.words.running ?? "", folds, "running", out bool openRunning, Icons.WorldEvent, UiKit.WorldColor,
                    running.Count > 0 ? running.Count.ToString() : null);
                if (openRunning)
                {
                    if (running.Count == 0) y += UiKit.EmptyState(0f, y, w, Icons.WorldEvent, noneText, 70f) + 8f;
                    else y = DrawCards(running, y + 4f, w, outRect.height);
                }
                y += 8f;
                // Over, newest first, by the season they ended in.
                if (scrollToOver)
                {
                    scroll.y = Mathf.Max(0f, y - 6f);
                    scrollToOver = false;
                }
                y += UiKit.FoldTitle(0f, y, w, WorldSituationsPanel.words.over ?? "", folds, "over", out bool openOver, Icons.History ?? Icons.Chronicle, null,
                    over.Count > 0 ? over.Count.ToString() : null);
                if (openOver)
                {
                    if (over.Count == 0) y += UiKit.EmptyState(0f, y, w, Icons.History ?? Icons.Chronicle, "CC_WEv_OverNone".Translate(), 60f);
                    else y = DrawRows(over, y + 2f, w, outRect.height);
                }
                height = Mathf.Max(y + 10f, 100f);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("region window: the world events", e);
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        /// <summary>
        /// The strip at the top: how many run, how many wait on the colony (or that none does), how many are over and how many
        /// of them lately; each a chip that goes to them (the first waiting card is lit).
        /// </summary>
        private static void DrawStrip(Rect r, List<WorldSituationsPanel.EventCard> running, List<WorldSituationsPanel.EventCard> over)
        {
            float x = r.x;
            if (StripChip(ref x, r, Icons.WorldEvent, UiKit.World, sumRunning, sumRunningTip, running.Count > 0) && running.Count > 0)
            {
                SetFocus(running[0].id.ToString());
                if (!folds.IsOpen("running")) folds.Toggle("running");
            }
            int waiting = WorldSituationsPanel.waitingCount;
            if (StripChip(ref x, r, waiting > 0 ? Icons.Inbox : WorldEventCards.TookPart ?? Icons.Week, waiting > 0 ? UiKit.Soon : UiKit.Done, sumWaiting, sumWaitingTip,
                    waiting > 0) && WorldSituationsPanel.firstWaiting > 0)
            {
                SetFocus(WorldSituationsPanel.firstWaiting.ToString());
                if (!folds.IsOpen("running")) folds.Toggle("running");
            }
            if (StripChip(ref x, r, Icons.History ?? Icons.Chronicle, UiKit.Faint, sumOver, sumOverTip, over.Count > 0) && over.Count > 0)
            {
                scrollToOver = true;
                if (!folds.IsOpen("over")) folds.Toggle("over");
            }
            // The times: the people it is about by their icon and colour, else the world's.
            if (timesLine != null)
                StripChip(ref x, r, timesPeople?.def?.FactionIcon ?? Icons.World, timesPeople?.Color ?? UiKit.World, timesLine, "CC_Times_StripTip".Translate().Resolve(), false);
        }

        private static string timesLine;
        private static Faction timesPeople;

        /// <summary>One chip of the strip: its glyph in its colour and its words in ink; lit under the mouse when it goes somewhere. Returns true when clicked.</summary>
        private static bool StripChip(ref float x, Rect strip, Texture2D icon, Color color, string label, string tip, bool goes)
        {
            float w = Mathf.Min(UiKit.KeptWidth(label, GameFont.Small) + 40f, strip.xMax - x);
            if (w < 40f) return false;
            var r = new Rect(x, strip.y, w, strip.height);
            x += w + 8f;
            bool over = goes && Mouse.IsOver(r);
            UiKit.ChipBack(r, false, over);
            UiKit.Icon(new Rect(r.x + 9f, r.center.y - 8f, 16f, 16f), icon, color);
            UiKit.LabelFit(new Rect(r.x + 30f, r.y, r.width - 36f, r.height), label, goes ? UiKit.Ink : UiKit.Faint);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            if (!goes || !Widgets.ButtonInvisible(r, false)) return false;
            Cards.Click();
            return true;
        }

        /// <summary>The running cards one under another, only those in sight drawn; the one shown scrolled to. Returns the y under them.</summary>
        private static float DrawCards(List<WorldSituationsPanel.EventCard> cards, float y, float w, float sight)
        {
            float now = Time.realtimeSinceStartup;
            foreach (var c in cards)
            {
                float h = WorldEventCards.Measure(c, w, opened);
                bool focused = c.id > 0 && c.id == focusId;
                if (focused && scrollToFocus)
                {
                    scroll.y = Mathf.Max(0f, y - 6f);
                    scrollToFocus = false;
                }
                if (y + h >= scroll.y && y <= scroll.y + sight)
                    WorldEventCards.Draw(new Rect(0f, y, w, h), c, focused && now - focusAt < LitSeconds && now >= focusAt, opened);
                y += h + 10f;
            }
            return y;
        }

        /// <summary>The ended rows under a heading for each season, only those in sight drawn; a click unfolds one. Returns the y under them.</summary>
        private static float DrawRows(List<WorldSituationsPanel.EventCard> rows, float y, float w, float sight)
        {
            int season = int.MinValue, index = 0;
            foreach (var c in rows)
            {
                if (c.season != season || index == 0)
                {
                    season = c.season;
                    if (!c.seasonLabel.NullOrEmpty())
                    {
                        if (y + 24f >= scroll.y && y <= scroll.y + sight)
                        {
                            UiKit.LabelFit(new Rect(4f, y + 6f, w - 8f, 16f), c.seasonLabel, UiKit.Heading, GameFont.Tiny);
                            UiKit.Divider(4f, y + 22f, w - 8f);
                        }
                        y += 26f;
                    }
                }
                bool open = opened.Contains(c.key);
                float h = WorldEventCards.MeasureRow(c, w, open);
                if (y + h >= scroll.y && y <= scroll.y + sight && WorldEventCards.DrawRow(new Rect(0f, y, w, h), c, open, index))
                {
                    if (!opened.Remove(c.key)) opened.Add(c.key);
                    Cards.Click();
                }
                y += h;
                index++;
            }
            return y + 4f;
        }
    }
}
