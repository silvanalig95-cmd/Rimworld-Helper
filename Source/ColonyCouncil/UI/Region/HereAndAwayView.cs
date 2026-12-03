using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// Region → Here and away (docs/design/interface.md): who comes and goes. Who is here from outside (guests, envoys and
    /// the like, Diplomacy/DiplomacyModel.cs; a camp on the colony's land with its trade, terms and asks); what is on its
    /// way to the colony (questions waiting, debts and orders due, visits and markets announced, a story's next stage);
    /// the colony's letters and calls on the road; who of the colony's is away (people away, the journey planned, the
    /// colony's caravans out on the land); the missions it took on or was offered; its houses; schemes against it found out
    /// (Diplomacy/Schemes.cs). Every row opens its card
    /// in the drawer; names are links. Built at most once a second; each section says in a sentence what would show there.
    /// Who is here and who is away by their faces (the player's rule since 3 December 2026, "Looks matter"): each row of a
    /// person with their portrait, ringed in the colour of their row; each caravan out on the land by the game's own caravan
    /// icon with its people as a band of small portraits (so a caravan's people are not listed again one line each), whether
    /// it is on the move or resting as a pill, and the town it is heading for by its people's icon (UI/UiKitRegion.cs).
    /// </summary>
    public static class HereAndAwayView
    {
        private static Vector2 scroll;
        private static float height = 600f;
        private static readonly Folds folds = new Folds();

        private sealed class Away
        {
            public Caravan c;
            public ThingRef thing;
            public string link, line;
            /// <summary>The colony its people are of (the first of them), for the colony in view.</summary>
            public int home = HomesMath.None;
            /// <summary>Its people for the band of faces, the game's own caravan icon in its colour, and whether it is on the move.</summary>
            public readonly List<Pawn> band = new List<Pawn>();
            public UiKitRegion.Picture pic;
            public bool moving;
            /// <summary>The town it is heading for, or null.</summary>
            public Settlement to;
            public ThingRef toThing;
            public string toName;
        }

        // The rows of the colony in view (all of them with one colony), made again when it or the model changes.
        private static List<DipRow> here = new List<DipRow>(), away = new List<DipRow>(), schemes = new List<DipRow>();
        private static int shownView = -1;
        private static DiplomacyModel shownFrom;

        private static List<Away> caravans = new List<Away>();
        private static List<string> others = new List<string>();
        private static float builtAt = -1f;
        private static DiplomacyModel dip;
        /// <summary>The view's header's "?" (UI/UiKitViews.cs), made once.</summary>
        private static ViewHeadModel head;

        /// <summary>
        /// The caravans of the colony in view, and its people away who are not in one of them (a caravan's people show as its
        /// band of faces), made again when the caravans, the colony in view or the model change.
        /// </summary>
        private static readonly List<Away> shownCaravans = new List<Away>();
        private static readonly List<DipRow> awayOthers = new List<DipRow>();
        private static int sortedView = -1;
        private static List<Away> sortedFrom;
        private static List<DipRow> sortedAway;

        private const float Face = 28f, FaceGap = 8f, CaravanH = 58f;

        public static void Draw(Rect rect)
        {
            if (Time.realtimeSinceStartup - builtAt > 1f || builtAt > Time.realtimeSinceStartup)
            {
                try
                {
                    dip = DiplomacyModel.Current;
                    Build();
                }
                catch (Exception e)
                {
                    CouncilLog.ErrorOnce("region window: here and away", e);
                    caravans = new List<Away>();
                    others = new List<string>();
                }
                builtAt = Time.realtimeSinceStartup;
            }
            int letters = LettersPage.UnderWay;
            string stat = letters > 0 ? "CC_Neighbours_OnTheirWay".Translate(letters).Resolve() : caravans.Count > 0 ? "CC_JourneysPg_Stat".Translate(caravans.Count).Resolve() : null;
            // Who is here and away of the colony in view with more than one colony, everyone a click away on the header (3c).
            ColonyView.Following(true);
            if (shownView != ColonyView.Version || shownFrom != dip)
            {
                shownView = ColonyView.Version;
                shownFrom = dip;
                here = dip != null ? dip.here.Where(r => ColonyView.ShowsHome(r.home)).ToList() : new List<DipRow>();
                away = dip != null ? dip.away.Where(r => ColonyView.ShowsHome(r.home)).ToList() : new List<DipRow>();
                schemes = dip != null ? dip.schemes.Where(r => ColonyView.ShowsHome(r.home)).ToList() : new List<DipRow>();
            }
            Sort();
            float top = UiKit.ViewHeader(rect, Icons.Away ?? Icons.Visitor, "CC_Tab_HereAndAway".Translate(), "CC_Away_Line".Translate(), stat, null, 0f, null,
                head ??= new ViewHeadModel { article = PagesMath.ArticleOf(RegionView.HereAndAway), settings = PagesMath.SettingsOf(RegionView.HereAndAway) });
            var outRect = new Rect(rect.x, rect.y + top + 4f, rect.width, rect.height - top - 4f);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                var comp = CouncilGameComponent.Instance;
                float y, w = view.width;
                // A window made larger shows the two halves side by side: who is here and what is coming, who is away and
                // the missions (RegionViewsMath.Columns).
                if (RegionViewsMath.Columns(w) == 1) y = AwayHalf(HereHalf(0f, w, comp), w);
                else
                {
                    float cw = RegionViewsMath.ColumnWidth(w);
                    Widgets.BeginGroup(new Rect(0f, 0f, cw, Mathf.Max(height, outRect.height)));
                    float left = HereHalf(0f, cw, comp);
                    Widgets.EndGroup();
                    Widgets.BeginGroup(new Rect(cw + RegionViewsMath.ColumnGap, 0f, cw, Mathf.Max(height, outRect.height)));
                    float right = AwayHalf(0f, cw);
                    Widgets.EndGroup();
                    y = Mathf.Max(left, right);
                }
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

        /// <summary>Who is here from outside and a camp on the colony's land, what is on its way, the letters and calls on the road.</summary>
        private static float HereHalf(float y, float w, CouncilGameComponent comp)
        {
            // Who is here from outside, each by their face, and a camp on the colony's land.
            if (dip != null) y = FacesSection(y, w, DipWords.P("CC_Dip_Here_Title"), here, DipWords.P("CC_Dip_Here_None"), "here");
            y = CampPanel.Section(y, w);
            y += 6f;
            // What is on its way to the colony.
            y = WorldPanel.ComingSection(y, w, comp, folds);
            // Letters and calls on the road.
            return LettersPage.UnderWaySection(y, w, folds);
        }

        /// <summary>Who of the colony's is away, the missions, the houses, the schemes found out.</summary>
        private static float AwayHalf(float y, float w)
        {
            // Who of the colony's is away: people away, the journey planned, the caravans out on the land.
            y = AwaySection(y, w);
            // Missions offered or under way, with their progress (Missions/MissionPanel.cs).
            y = MissionPanel.Draw(y, w);
            // Storylines running, with their parts so far (Storylines/StorylinePanel.cs).
            y = StorylinePanel.Draw(y, w);
            y += 10f;
            if (dip != null) y = DiplomacyPanels.Section(y, w, DipWords.P("CC_Dip_Married_Title"), dip.houses, DipWords.P("CC_Dip_Married_None"), folds, "houses");
            // Schemes against the colony found out (Diplomacy/Schemes.cs), while schemes can come or one is still remembered.
            if (dip != null && (Schemes.On || schemes.Count > 0))
                y = DiplomacyPanels.Section(y, w, "CC_Scheme_Found_Title".Translate(), schemes, "CC_Scheme_Found_None".Translate(), folds, "schemes");
            return y;
        }

        // ================= Faces =================

        /// <summary>
        /// A section of people (who is here from outside): its heading with the count and fold, then each row with the person's
        /// portrait beside its words; a sentence when there is nobody.
        /// </summary>
        private static float FacesSection(float y, float w, string title, List<DipRow> rows, string empty, string key)
        {
            y += UiKit.SectionHeading(0f, y, w, title, rows.Count, folds, key, out bool open);
            if (!open) return y + 4f;
            if (rows.Count == 0) return y + UiKit.Paragraph(4f, y, w - 4f, empty, UiKit.Faint) + 10f;
            foreach (var r in rows) y += FaceRow(8f, y, w - 8f, r);
            return y + 8f;
        }

        /// <summary>
        /// A row of a person: their portrait at the left, ringed in the row's colour (a stranger's, one of ours away), a pause
        /// on it showing their preview and a click opening their card; then the row as the diplomacy pages draw it (its words,
        /// its link and act). A row of no person is drawn as it was. Returns the height used.
        /// </summary>
        private static float FaceRow(float x, float y, float w, DipRow r)
        {
            if (!(r?.link is Pawn p) || p.Discarded) return DiplomacyPanels.Row(x, y, w, r);
            var face = new Rect(x, y + 1f, Face, Face);
            UiKit.Portrait(face, p, UiKit.WithAlpha(r.color, 0.9f), p.Dead ? 0.45f : 1f);
            var thing = ThingRefs.Of(p);
            if (Mouse.IsOver(face)) Previews.Hover(thing, face);
            if (Widgets.ButtonInvisible(face, false))
            {
                Cards.Click();
                Cards.Open(thing);
            }
            float h = DiplomacyPanels.Row(x + Face + FaceGap, y + 4f, w - Face - FaceGap, r) + 4f;
            return Mathf.Max(h, Face + 6f);
        }

        // ================= Away =================

        private static void Build()
        {
            caravans = new List<Away>();
            others = new List<string>();
            var here = Dialog_JourneyPlan.HomeMap();
            if (ColonyState.Several)
                foreach (var plan in JourneyBook.Plans)
                    if (plan.map != null && plan.map != here)
                        others.Add("CC_Tell_At".Translate(Homes.Name(plan.map).Named("PLACE"), JourneyPanel.Status(plan).Named("TEXT")).Resolve());
            var all = Find.WorldObjects?.Caravans;
            if (all == null) return;
            foreach (var c in all)
            {
                if (c == null || c.Destroyed || !c.IsPlayerControlled) continue;
                int people = c.PawnsListForReading.Count(p => p.RaceProps.Humanlike);
                string line = "CC_JourneysPg_People".Translate(people).Resolve();
                Settlement to = null;
                bool moving = c.pather != null && c.pather.Moving;
                if (moving)
                {
                    to = Find.WorldObjects.SettlementAt(c.pather.Destination);
                    line += " · " + (to != null ? "CC_JourneysPg_HeadingTo".Translate(ThingRefs.Link(to.LabelCap, ThingRefs.Of(to)).Named("PLACE")).Resolve()
                        : "CC_JourneysPg_OnTheMove".Translate().Resolve());
                }
                else line += " · " + "CC_JourneysPg_Resting".Translate().Resolve();
                var thing = ThingRefs.Of(c);
                var first = c.PawnsListForReading.FirstOrDefault(p => p.IsColonist && p.RaceProps.Humanlike);
                var a = new Away
                {
                    c = c, thing = thing, link = ThingRefs.Link(c.LabelCap, thing), line = LinkTextMath.Plain(line), home = first != null ? Homes.KeyOf(Homes.Of(first)) : HomesMath.None,
                    pic = UiKitRegion.Of(c), moving = moving, to = to, toThing = to != null ? ThingRefs.Of(to) : ThingRef.None, toName = to?.LabelCap
                };
                // Its people, the colony's own first, then guests and prisoners: the band of faces.
                a.band.AddRange(c.PawnsListForReading.Where(p => p != null && p.RaceProps.Humanlike).OrderBy(p => p.IsColonist ? 0 : 1));
                caravans.Add(a);
            }
        }

        /// <summary>The caravans of the colony in view, and its people away who are not in one of them shown, made again only when something changed.</summary>
        private static void Sort()
        {
            if (sortedView == ColonyView.Version && sortedFrom == caravans && sortedAway == away) return;
            sortedView = ColonyView.Version;
            sortedFrom = caravans;
            sortedAway = away;
            shownCaravans.Clear();
            awayOthers.Clear();
            foreach (var a in caravans)
                if (ColonyView.ShowsHome(a.home))
                    shownCaravans.Add(a);
            foreach (var r in away)
                if (!(r?.link is Caravan c && shownCaravans.Any(a => a.c == c)))
                    awayOthers.Add(r);
        }

        /// <summary>Who of the colony's is away: people away (by their faces), the journey planned, the caravans out on the land, each opening its card.</summary>
        private static float AwaySection(float y, float w)
        {
            var shown = shownCaravans;
            // The heading counts the colony's people away, each once: a caravan's people are its band, not rows of their own.
            int count = away.Count;
            y += UiKit.SectionHeading(0f, y, w, "CC_Away_Ours".Translate(), count, folds, "away", out bool open);
            if (!open) return y + 4f;
            if (awayOthers.Count > 0)
            {
                foreach (var r in awayOthers) y += FaceRow(8f, y, w - 8f, r);
                y += 4f;
            }
            // The journey planned ahead from the colony in view (UI/JourneyDialog.cs), and the other colonies' plans.
            if (!JourneyBook.On) y += UiKit.Paragraph(4f, y, w - 4f, "CC_JourneysPg_Off".Translate(), UiKit.Faint) + 8f;
            else
            {
                y += JourneyPanel.Section(0f, y, w);
                foreach (var o in others) y += UiKit.Paragraph(4f, y, w - 8f, o, UiKit.Faint) + 4f;
            }
            if (shown.Count == 0 && away.Count == 0)
                return y + UiKit.Paragraph(4f, y, w - 4f, "CC_JourneysPg_NoneAway".Translate(), UiKit.Faint) + 10f;
            for (int i = 0; i < shown.Count; i++)
            {
                CaravanRow(new Rect(0f, y, w, CaravanH), shown[i], i);
                y += CaravanH + 2f;
            }
            return y + 8f;
        }

        /// <summary>
        /// A caravan out on the land: the game's own caravan icon in its colour, its name as a link, a pill for whether it is
        /// on the move or resting and the town it is heading for by its people's icon; under them its people as a band of small
        /// portraits (each ringed by how they are, named on hover). "Show" puts it on the region map; a click opens its card.
        /// </summary>
        private static void CaravanRow(Rect r, Away a, int i)
        {
            UiKit.Zebra(r, i);
            UiKit.RowHover(r);
            var pic = new Rect(r.x + 7f, r.y + 9f, 26f, 26f);
            if (a.pic.Has) UiKitRegion.Draw(pic, a.pic);
            else UiKit.Icon(pic, Icons.Trader, UiKit.Gold);
            // On the region map with its card (the card's head keeps a button for the game's world view).
            var show = new Rect(r.xMax - 32f, r.y + 15f, 26f, 26f);
            if (UiKit.IconButton(show, Icons.ModeMap, Words.ShowTip) && a.c != null && !a.c.Destroyed) Cards.ShowOnMap(a.c);
            float x = r.x + 42f, right = show.x - 8f;
            float nw = Mathf.Min(LinkText.Width(a.link) + 4f, (right - x) * 0.5f);
            LinkText.Line(new Rect(x, r.y + 4f, nw, 22f), a.link, UiKit.HeaderColor);
            float cx = x + nw + 6f;
            string state = a.moving ? Words.OnTheMove : Words.Resting;
            if (cx < right - 40f) cx += UiKit.Pill(cx, r.y + 6f, state, a.moving ? UiKit.Cool : UiKit.Faint, null, a.line, right - cx) + 6f;
            if (a.to != null && cx < right - 60f)
            {
                float tw = UiKit.KeptWidth(Words.To, GameFont.Tiny) + 4f;
                UiKit.LabelFit(new Rect(cx, r.y + 4f, tw, 22f), Words.To, UiKit.Faint, GameFont.Tiny);
                cx += tw + 2f;
                UiKit.ThingChip(cx, r.y + 5f, a.toThing, a.toName, null, a.to.Faction, null, Mathf.Max(0f, right - cx));
            }
            // Its people, by their faces.
            UiKitRegion.Band(x, r.y + 30f, Mathf.Max(0f, right - x), a.band);
            TooltipHandler.TipRegion(new Rect(r.x, r.y, 36f, r.height), a.line);
            // Last, so the name, the town's chip, the faces and "Show" keep their own clicks.
            if (Widgets.ButtonInvisible(r, false))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Drawer.Open(RimfolkWindow.World, a.thing, true);
            }
        }

        // ================= Words, made once =================

        private static class Words
        {
            private static string showTip, onTheMove, resting, to;
            public static string ShowTip => showTip ??= "CC_Lens_ShowTip".Translate();
            public static string OnTheMove => onTheMove ??= "CC_JourneysPg_OnTheMove".Translate();
            public static string Resting => resting ??= "CC_JourneysPg_Resting".Translate();
            public static string To => to ??= "CC_UiRegion_HeadingTo".Translate();
        }
    }
}
