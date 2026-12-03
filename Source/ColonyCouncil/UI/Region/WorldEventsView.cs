using System;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Region → World events (the player, 3 December 2026: "i really can't seem to find where in the rimworld menus i see
    /// current world events ... there should be a dedicated world event part of the ui somewhere ... Showing what the world
    /// event is about, what happened as a result of it etc"): every world event running now, oldest first, each a card with
    /// what it is about, who and where (with "Show on the map"), what has happened, what is still open and how it may end;
    /// below, those that are over, newest first, each with how it ended and what came of it (World/WorldSituationsPanel.cs).
    /// Reached from its tab, the lines above the letters (UI/WorldEventsCorner.cs: a click opens it at that event), History's
    /// strip (UI/WorldPages.cs), the search, the advisor's warnings of a world event, and its old address "Events". Shown at
    /// one event (<see cref="Show"/>), the page scrolls to its card and lights it a moment. The cards are built at most once
    /// a second, and only those in sight are drawn.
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
        private static readonly Folds folds = new Folds();
        /// <summary>The view's header's "?" (UI/UiKitViews.cs), made once.</summary>
        private static ViewHeadModel head;

        /// <summary>The running world event to scroll to and light (its id), and since when it is lit.</summary>
        private static int focusId = -1;
        private static float focusAt = -100f;
        private static bool scrollToFocus;
        private const float LitSeconds = 4f;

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

        public static void Draw(Rect rect)
        {
            WorldSituationsPanel.Refresh();
            var running = WorldSituationsPanel.running;
            var over = WorldSituationsPanel.over;
            bool on = ColonyCouncilMod.Settings?.worldSituations ?? false;
            string stat = running.Count > 0 ? "CC_WEv_Stat".Translate(running.Count).Resolve() : on ? "CC_WEv_StatNone".Translate().Resolve() : null;
            float top = UiKit.ViewHeader(rect, Icons.WorldEvent ?? Icons.World, "CC_Tab_Events".Translate(), "CC_WEv_Line".Translate(), stat, null, 0f, null,
                head ??= new ViewHeadModel { article = PagesMath.ArticleOf(RegionView.Events) });
            var outRect = new Rect(rect.x, rect.y + top + 4f, rect.width, rect.height - top - 4f);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float w = view.width, y = 0f;
                // Running now, oldest first.
                y += UiKit.FoldTitle(0f, y, w, "CC_WEv_Running".Translate(), folds, "running", out bool openRunning, Icons.WorldEvent, UiKit.WorldColor,
                    running.Count > 0 ? running.Count.ToString() : null);
                if (openRunning)
                {
                    if (running.Count == 0)
                    {
                        var inst = WorldSituations.Instance;
                        string none = !on ? "CC_EventsPg_Off".Translate().Resolve()
                            : inst == null || inst.history.Count == 0
                                ? "CC_WS_QuietYet".Translate(Mathf.RoundToInt(ColonyCouncilMod.Settings.daysBetweenWorldSituations)).Resolve()
                                : "CC_WS_Quiet".Translate().Resolve();
                        y += UiKit.EmptyState(0f, y, w, Icons.WorldEvent, none, 70f) + 8f;
                    }
                    else y = DrawCards(running, y + 4f, w, outRect.height);
                }
                y += 8f;
                // Over, newest first.
                y += UiKit.FoldTitle(0f, y, w, "CC_WEv_Over".Translate(), folds, "over", out bool openOver, Icons.History ?? Icons.Chronicle, null,
                    over.Count > 0 ? over.Count.ToString() : null);
                if (openOver)
                {
                    if (over.Count == 0) y += UiKit.EmptyState(0f, y, w, Icons.History ?? Icons.Chronicle, "CC_WEv_OverNone".Translate(), 60f);
                    else y = DrawCards(over, y + 4f, w, outRect.height);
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

        /// <summary>The cards one under another, only those in sight drawn; the one shown scrolled to. Returns the y under them.</summary>
        private static float DrawCards(System.Collections.Generic.List<WorldSituationsPanel.EventCard> cards, float y, float w, float sight)
        {
            float now = Time.realtimeSinceStartup;
            foreach (var c in cards)
            {
                float h = WorldSituationsPanel.Measure(c, w);
                bool focused = c.id > 0 && c.id == focusId;
                if (focused && scrollToFocus)
                {
                    scroll.y = Mathf.Max(0f, y - 6f);
                    scrollToFocus = false;
                }
                if (y + h >= scroll.y && y <= scroll.y + sight)
                    WorldSituationsPanel.Draw(new Rect(0f, y, w, h), c, focused && now - focusAt < LitSeconds && now >= focusAt);
                y += h + 8f;
            }
            return y;
        }
    }
}
