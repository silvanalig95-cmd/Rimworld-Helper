using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Following, on the screen beside the other panels (docs/design/interface.md, "Following"): each thing the player
    /// follows with its newest change in one line (UI/FollowWords.cs, the same lines as the top of This week), then the
    /// wishes pinned. A click opens the thing's card (the floating card while Rimfolk's windows are shut). Off at first;
    /// the play settings' panel button, the corner's following list and Rimfolk's settings switch it on. Each line leads
    /// with what it follows as the player knows it: a person by their face, a people by its icon in its colour, a place
    /// by its world icon (docs/ui-review/hud-tabs.md).
    /// </summary>
    public class HudFollowing : HudLinesPanel
    {
        public const string PartFollowed = "followed", PartWishes = "pinnedwishes";
        public static readonly string[] Parts = { PartFollowed, PartWishes };

        public HudFollowing() : base(HudLayout.Following)
        {
        }

        public override string[] PartNames => Parts;

        protected override float FullWidth => 260f;

        protected override string Empty => HudKit.T("CC_Pnl_FollowNone");

        protected override void Gather()
        {
            foreach (var l in FollowWords.Lines())
            {
                var thing = l.thing;
                string name = LinkTextMath.Plain(l.name);
                string text = l.plainNews.NullOrEmpty() ? name : "CC_Pnl_FollowLine".Translate(name.Named("NAME"), l.plainNews.Named("NEWS")).Resolve();
                var line = Add(PartFollowed, l.icon ?? (l.faction != null ? Icons.People : Icons.Pin), text, null, 0f,
                    Tip(name + (l.plainNews.NullOrEmpty() ? "" : "\n" + l.plainNews), HudKit.T("CC_Pnl_FollowClick")), () => Cards.Open(thing));
                line.quiet = l.gone ? UiKit.Dim : UiKit.HeaderColor;
                // Its click opens the thing's card: the line is a link (a preview after a pause), unless the thing is gone.
                if (!l.gone) line.thing = thing;
                Picture(line, l);
            }
            var comp = CouncilGameComponent.Instance;
            var memory = WeekMemory.Instance;
            if (comp == null || memory == null) return;
            foreach (int id in memory.pinnedWishes)
            {
                var w = comp.wishes.FirstOrDefault(x => x.id == id && x.state == WishState.Open);
                if (w?.pawn == null) continue;
                var line = Add(PartWishes, Icons.Wishes, "CC_Week_Wish".Translate(w.pawn.LabelShort, w.Label).Resolve(), null, 0f,
                    Tip("\"" + w.quote + "\"", "CC_Week_ClickPage".Translate(MainTabWindow_Council.TabName("Wishes")).Resolve()), () => MainTabWindow_Council.OpenTab("Wishes"));
                line.quiet = UiKit.Gold;
            }
        }

        /// <summary>
        /// What a followed thing is shown by (UiKitHudTabsMath.FollowOf): a colonist or a person by their face, a people (a
        /// person's whose face the game no longer has) by its icon in its colour, a place by its world icon in its colour on
        /// the world map; the rest keep Rimfolk's glyph.
        /// </summary>
        private static void Picture(HudLine line, FollowLine l)
        {
            try
            {
                var kind = ThingRefs.CardOf(l.thing);
                var place = kind == CardKind.Place && !l.gone ? ThingRefs.WorldObject(l.thing) : null;
                switch (UiKitHudTabsMath.FollowOf(kind, l.gone, l.pawn != null, l.faction != null, place != null))
                {
                    case UiKitHudTabsMath.FollowPicture.Face:
                        line.face = l.pawn;
                        break;
                    case UiKitHudTabsMath.FollowPicture.People:
                        line.picture = UiKitRegion.Of(l.faction);
                        break;
                    case UiKitHudTabsMath.FollowPicture.Place:
                        line.picture = UiKitRegion.Of(place);
                        break;
                }
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("following panel: a thing's picture", e);
            }
        }

        protected override void MenuOptions(List<FloatMenuOption> options)
        {
            options.Add(new FloatMenuOption(HudKit.T("CC_Pnl_OpenWeek"), () => MainTabWindow_Council.OpenTab("Week")));
        }
    }
}
