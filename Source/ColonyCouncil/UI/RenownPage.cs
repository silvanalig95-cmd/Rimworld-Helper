using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// People → Renown (where People → Houses was until 5 November 2026): since phase 4 of the review, part 1 (one name), each
    /// of the colony's people by their one "known as" (Epithets/KnownAs.cs): the colony's name for them and what the peoples
    /// know them by, in one line, each a link to their card, with the details under it (the colony's other names for them,
    /// what the others say of them); then those with no name yet. The colony's own name is its card on Council → Ways and on a
    /// home's card (Character/ColonyName.cs); its band stays in this page's header. Since the review of its looks (3 December
    /// 2026) each named person has their portrait, how far their name carries as three marks (the next town, the region, the
    /// peoples in reach; the infamous in the bad colour) and the people their best-known deed was with by that people's icon
    /// in its colour; those with no name yet are their small portraits with their names. Built at most once a second while it
    /// shows; what draws is only what is in sight.
    /// </summary>
    public static class RenownPage
    {
        private sealed class Named
        {
            public Pawn pawn;
            public ThingRef thing;
            public string line;
            public string details;
            public float height;
            /// <summary>How far their name carries, as lit marks of three (0: only at home), in the bad colour for the infamous.</summary>
            public int reach;
            public bool infamous;
            public string reachTip;
            /// <summary>The people their best-known deed was done with or for, when it names one.</summary>
            public Faction people;
        }

        private sealed class Model
        {
            public readonly List<Named> named = new List<Named>();
            public readonly List<Pawn> unnamed = new List<Pawn>();
            public string stat;
        }

        private static Model model;
        private static float builtAt = -1f;
        private static int builtView = -1;
        private static Vector2 scroll;
        private static float height = 400f;

        private const float Face = 34f, TextX = 8f + Face + 10f;

        public static void Draw(Rect rect, CouncilGameComponent comp)
        {
            if (model == null || Time.realtimeSinceStartup - builtAt > 1f || Time.realtimeSinceStartup < builtAt || builtView != ColonyView.Version)
            {
                builtAt = Time.realtimeSinceStartup;
                builtView = ColonyView.Version;
                try
                {
                    model = Build();
                }
                catch (System.Exception e)
                {
                    CouncilLog.ErrorOnce("renown page", e);
                    model ??= new Model();
                }
            }
            var m = model;
            float top = UiKit.PageHeader(rect, Icons.People, "CC_Name_PeopleTitle".Translate(), "CC_Name_PeopleSub".Translate(), m.stat);
            var outRect = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            var view = new Rect(0f, 0f, outRect.width - 16f, Mathf.Max(height, outRect.height - 1f));
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float w = view.width;
                float y = 0f;
                y += UiKit.SectionTitle(0f, y, w, "CC_RenownPage_Named".Translate(), m.named.Count, Icons.People);
                if (m.named.Count == 0)
                {
                    float eh = UiKit.Paragraph(8f, y, w - 16f, "CC_Name_PeopleNone".Translate(), UiKit.Faint);
                    y += eh + UiKit.CardGap;
                }
                float tw = Mathf.Max(40f, w - TextX - 8f);
                for (int i = 0; i < m.named.Count; i++)
                {
                    var n = m.named[i];
                    if (n.height <= 0f)
                    {
                        Text.Font = GameFont.Tiny;
                        n.height = Mathf.Max(Face + 10f, 26f + Mathf.Max(20f, Text.CalcHeight(n.line, tw)) + (n.details.NullOrEmpty() ? 0f : Text.CalcHeight(n.details, tw)) + 4f);
                        Text.Font = GameFont.Small;
                    }
                    float h = n.height;
                    // Only rows in sight are drawn.
                    if (y + h >= scroll.y && y <= scroll.y + outRect.height) DrawNamed(new Rect(0f, y, w, h), n, i, tw);
                    y += h;
                }
                if (m.unnamed.Count > 0)
                {
                    y += 10f;
                    UiKit.LabelFit(new Rect(8f, y, w - 16f, 20f), Unnamed, UiKit.Faint, GameFont.Tiny);
                    y += 22f;
                    y += UiKitCouncilPeople.Faces(8f, y, w - 16f, m.unnamed) + 6f;
                }
                height = y + 10f;
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
        }

        private static string unnamed;
        private static string Unnamed => unnamed ??= "CC_UiRevCP_RenownUnnamed".Translate();

        /// <summary>
        /// One named person: their portrait (a link to their card), their name with how far it carries as three marks and the
        /// people of their best-known deed by its icon in its colour, then the line and its details.
        /// </summary>
        private static void DrawNamed(Rect r, Named n, int i, float tw)
        {
            UiKit.Zebra(r, i);
            var face = new Rect(r.x + 8f, r.y + 5f, Face, Face);
            UiKit.Portrait(face, n.pawn, n.infamous ? UiKit.Sour : UiKit.TrustRing(n.pawn));
            if (Mouse.IsOver(face)) Previews.Hover(n.thing, face);
            if (Widgets.ButtonInvisible(face, false))
            {
                Cards.Click();
                Cards.Open(n.thing);
            }
            float x = r.x + TextX;
            float nameW = UiKit.NameLink(new Rect(x, r.y + 3f, Mathf.Min(200f, tw * 0.5f), 22f), n.pawn.LabelShort, n.thing);
            x += nameW + 10f;
            // How far their name carries: three marks, as many lit as it reaches; the words on hover.
            var reach = new Rect(x - 2f, r.y + 3f, (CouncilPeopleLooksMath.ReachMarks - 1) * 11f + 11f, 22f);
            UiKitCouncilPeople.Marks(x, r.y + 14f, CouncilPeopleLooksMath.ReachMarks, n.reach, n.infamous ? UiKit.Sour : UiKit.Gold);
            if (!n.reachTip.NullOrEmpty()) TooltipHandler.TipRegion(reach, n.reachTip);
            x = reach.xMax + 8f;
            if (n.people != null && r.xMax - 8f - x > 60f) UiKit.FactionChip(x, r.y + 3f, n.people, 20f, Mathf.Min(220f, r.xMax - 8f - x), true);
            Text.Font = GameFont.Tiny;
            float lh = Mathf.Max(20f, Text.CalcHeight(n.line, tw));
            GUI.color = UiKit.Ink;
            Widgets.Label(new Rect(r.x + TextX, r.y + 26f, tw, lh), n.line);
            if (!n.details.NullOrEmpty())
            {
                GUI.color = UiKit.Faint;
                Widgets.Label(new Rect(r.x + TextX, r.y + 26f + lh, tw, Mathf.Max(0f, r.height - 26f - lh)), n.details);
            }
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private static Model Build()
        {
            var m = new Model();
            var people = Renown.On ? Renown.People() : PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists.ToList();
            var ways = Ages.Ours;
            // The colony in view's own people with more than one colony (the colony's name among the peoples stays one), everyone a click away.
            foreach (var p in people.Where(p => p != null && p.RaceProps.Humanlike && !p.IsQuestLodger() && ColonyView.Shows(p)).OrderBy(p => p.LabelShort))
            {
                var k = KnownAs.Of(p);
                string line = KnownAs.Line(k);
                if (line == null)
                {
                    if (!p.DevelopmentalStage.Baby()) m.unnamed.Add(p);
                    continue;
                }
                var details = KnownAs.Details(p, k);
                var n = new Named { pawn = p, thing = ThingRefs.Of(p), line = line, details = details.Count == 0 ? null : string.Join(" ", details) };
                var band = k?.abroad?.reading?.band ?? RenownBand.Unknown;
                n.reach = CouncilPeopleLooksMath.ReachLit(band);
                n.infamous = band == RenownBand.Infamous;
                n.reachTip = "CC_UiRevCP_RenownReach".Translate(p.LabelShort.Named("PAWN"), RenownWords.Band(band, ways).Named("RENOWN")).Resolve();
                if (k?.abroad != null && !k.abroad.people.IsNone) n.people = Refs.Faction(k.abroad.people);
                m.named.Add(n);
            }
            var r = Renown.On ? Renown.Read() : null;
            m.stat = r != null ? RenownWords.Band(r.band, Ages.Ours).CapitalizeFirst() : null;
            return m;
        }
    }
}
