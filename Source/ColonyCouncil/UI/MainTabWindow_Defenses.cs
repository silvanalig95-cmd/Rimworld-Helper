using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The "defense" button in the bottom bar: the Defenses page (UI/DefensePanel.cs) in its own window, the size and
    /// place of Rimfolk's other windows, with their icons in its top right corner. The page is only here now: a click
    /// on a raid's warning, a next step about the defenses and the Defenses page key all open this window, whether or
    /// not its button shows on the bar. Since UI 5 (docs/design/interface.md, "one look") it reads as the other windows
    /// do: its views drawn with the view header (title, one line, the stat and the "?" to its Almanac page) and the
    /// drawer, so a colonist or a people named on the page opens its card beside it. Two views since 3 December 2026: the
    /// Defenses page, and Hired help (the colony's request board: Services/HiredBoard.cs).
    /// </summary>
    public class MainTabWindow_Defenses : RimfolkTabWindow
    {
        public override RimfolkWindow Which => RimfolkWindow.Defense;

        private const string Page0 = "Defenses", HiredPage = "Hired";

        private static string page = Page0;

        /// <summary>The page the window shows (or will, opened).</summary>
        internal static string Page => page;

        /// <summary>The window is to open on this page (Pages.Open opens it).</summary>
        internal static void Select(string name)
        {
            if (name == Page0 || name == HiredPage) page = name;
        }

        private static readonly List<WindowTab> tabs = new List<WindowTab>();
        private static string label, hiredLabel;
        /// <summary>The views' header extras: no modes (one way of looking each), and the "?" to each view's Almanac page.</summary>
        private static readonly ViewHeadModel head = new ViewHeadModel { article = PagesMath.ArticleOf(Page0) };
        private static readonly ViewHeadModel hiredHead = new ViewHeadModel { article = PagesMath.ArticleOf(HiredPage) };
        private static readonly Action<Rect> drawView = DrawView;
        private static readonly Action<Rect> drawPage = r => DefensePanel.Draw(r, Find.CurrentMap);
        private static readonly Action<Rect> drawHired = DrawHired;
        private static readonly Action<Rect> drawHiredPage = r => HiredBoard.Draw(r, Find.CurrentMap);

        private static Texture2D Icon => Icons.Defenses ?? Icons.CatDefense;

        protected override void DrawContents(Rect inRect, bool cornerInTitle) => DrawDefenses(inRect, cornerInTitle);

        /// <summary>
        /// The defense window's contents, the tab's and the floating window's alike: its views as tabs (the corner beside
        /// them, or in the title bar with <paramref name="cornerInTitle"/>), the view showing with its drawer under it.
        /// </summary>
        internal static void DrawDefenses(Rect inRect, bool cornerInTitle)
        {
            Text.Font = GameFont.Small;
            GUI.color = UiKit.Ink;
            label ??= "CC_Tab_Defenses".Translate();
            hiredLabel ??= "CC_Tab_Hired".Translate();
            tabs.Clear();
            tabs.Add(new WindowTab(label, Icon, page == Page0, () => page = Page0));
            tabs.Add(new WindowTab(hiredLabel, HiredUi.BoardIcon, page == HiredPage, () => page = HiredPage, "CC_Tab_Hired_Tip".Translate()));
            var body = WindowTabs.DrawFor(inRect, tabs, RimfolkWindow.Defense, cornerInTitle);
            var content = body.ContractedBy(12f);
            if (CouncilGameComponent.Instance == null)
            {
                UiKit.EmptyState(content, Icon, "CC_NoGame".Translate());
                return;
            }
            try
            {
                if (page == HiredPage)
                {
                    Drawer.Around(RimfolkWindow.Defense, content, drawHired);
                    Nav.Observe(RimfolkWindow.Defense, HiredPage, Drawer.Current(RimfolkWindow.Defense));
                }
                else
                {
                    Drawer.Around(RimfolkWindow.Defense, content, drawView);
                    Nav.Observe(RimfolkWindow.Defense, "Defenses", Drawer.Current(RimfolkWindow.Defense));
                }
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("defense window", e);
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = UiKit.Ink;
            }
        }

        /// <summary>The page as a view: its own header takes the "?", or the window gives it one when it draws none (no home map).</summary>
        private static void DrawView(Rect rect) => ViewHead.Draw(rect, Page0, label, Icon, head, drawPage);

        private static void DrawHired(Rect rect) => ViewHead.Draw(rect, HiredPage, hiredLabel, HiredUi.BoardIcon, hiredHead, drawHiredPage);
    }
}
