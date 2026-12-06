using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>The game's own pictures the group's page uses: the fell and hunt orders, the harvest order, a tick.</summary>
    [StaticConstructorOnStartup]
    public static class GroupPageIcons
    {
        public static readonly Texture2D Chop = ContentFinder<Texture2D>.Get("UI/Designators/HarvestWood", false) ?? Icons.LensLand;
        public static readonly Texture2D Hunt = ContentFinder<Texture2D>.Get("UI/Designators/Hunt", false) ?? Icons.LensLand;
        public static readonly Texture2D Harvest = ContentFinder<Texture2D>.Get("UI/Designators/Harvest", false) ?? Icons.CatFood;
        public static readonly Texture2D Check = ContentFinder<Texture2D>.Get("UI/Widgets/CheckOn", false);
    }

    /// <summary>
    /// "Camp" or "Group" in the inspect pane of one of the people staying on the colony's land (NPC mind 7, the player's go of
    /// 5 December 2026: "A camp's (and a caravan's) page in the inspect window: their stock of food, room and wood as bars
    /// with the game's icons, each person's portrait with what they do and want, a pill for their mood"). Its head: who they
    /// are (their people by their icon and colour), how they stand toward the colony and how their stay goes, when they came
    /// and how long they mean to stay, in words. Then, as folding sections, only where there is something: a camp's stocks
    /// and needs, their people, a caravan's night, their goods, a camp's mark on the land round it, and the moments of the
    /// stay the colony was told. The same page for every one of them; it follows the group as the player clicks through it.
    /// </summary>
    public class ITab_Pawn_Group : RimfolkTab
    {
        private Vector2 scroll;
        private float height = 400f;
        private int shownKey = int.MinValue;
        private static readonly Folds folds = new Folds();

        public ITab_Pawn_Group()
        {
            size = new Vector2(GroupPageMath.TabWidth, GroupPageMath.TabHeight);
            labelKey = "CC_Tab_Group";
        }

        protected override float PreferredHeight => GroupPageMath.TabHeight;

        public override bool IsVisible
        {
            get
            {
                if (!GroupPageView.GroupOf(SelPawn, out var camp, out _)) return false;
                labelKey = camp != null ? "CC_Tab_Camp" : "CC_Tab_Group";
                return true;
            }
        }

        public override void Notify_ClearingAllMapsMemory()
        {
            base.Notify_ClearingAllMapsMemory();
            GroupPageView.Reset();
            GroupPageDraw.Reset();
        }

        protected override void FillTab()
        {
            var p = SelPawn;
            var all = new Rect(0f, 0f, size.x, size.y);
            var rect = all.ContractedBy(10f);
            // Drawn in Rimfolk's own look when it is on, as the portrait by the inspect pane is.
            bool ownOn = WindowFrame.OwnLookOn;
            bool was = ownOn && UiKit.BeginOwnColours();
            try
            {
                if (ownOn && Event.current.type == EventType.Repaint) Widgets.DrawBoxSolid(all.ContractedBy(1f), UiKit.WindowGround);
                var page = GroupPageView.PageOf(p);
                if (page == null)
                {
                    UiKit.EmptyState(rect, Icons.Visitor, "CC_GroupPage_None".Translate());
                    return;
                }
                if (page.key != shownKey)
                {
                    scroll = Vector2.zero;
                    shownKey = page.key;
                }
                float y = GroupPageDraw.Head(rect, page);
                PawnPane.Draw(new Rect(rect.x, y, rect.width, rect.yMax - y), GroupPageDraw.Sections(page), ref scroll, ref height, folds, "CC_GroupPage_Empty".Translate().Resolve(), p);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("a group's page", e);
            }
            finally
            {
                if (ownOn) UiKit.EndOwnColours(was);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
            }
        }
    }

    /// <summary>Draws a group's page (GroupPage): its head, and its sections laid out by PawnPane, each drawn of its own.</summary>
    public static class GroupPageDraw
    {
        private static GroupPage sectionsOf;
        private static List<PaneSection> sections;

        public static void Reset()
        {
            sectionsOf = null;
            sections = null;
        }

        /// <summary>A badness (GroupPageMath.Badness: 0 good to 3 bad) as its token.</summary>
        private static Color Tone(int badness) => badness <= 0 ? UiKit.Good : badness == 1 ? UiKit.Info : badness == 2 ? UiKit.Warn : UiKit.Bad;

        private static string T(string key) => key.Translate().Resolve();

        // ---------------- The head ----------------

        /// <summary>Who they are, how they stand and how their stay goes. Returns where the sections begin.</summary>
        public static float Head(Rect r, GroupPage g)
        {
            float y = r.y;
            // Clear of the tab's close button in the top right corner.
            UiKit.LabelFit(new Rect(r.x, y, r.width - 28f, 30f), g.title, UiKit.Heading, GameFont.Medium);
            y += 32f;
            float x = r.x;
            if (g.faction != null) x += UiKit.FactionChip(x, y, g.faction, 22f, Mathf.Min(220f, r.width * 0.45f), true) + 8f;
            float rx = r.xMax;
            if (g.moodKnown)
            {
                string label = T("CC_GroupPage_GroupMood_" + g.mood);
                float w = UiKit.PillWidth(label, Icons.Moods, Tone(GroupPageMath.Badness(g.mood)));
                rx -= w;
                UiKit.Pill(rx, y + 2f, label, Tone(GroupPageMath.Badness(g.mood)), Icons.Moods, T("CC_GroupPage_GroupMoodTip"));
                rx -= 6f;
            }
            if (g.warmthKnown)
            {
                string label = T("CC_GroupPage_Warmth_" + g.warmth);
                float w = UiKit.PillWidth(label, Icons.Heart, Tone(GroupPageMath.Badness(g.warmth)));
                rx -= w;
                UiKit.Pill(rx, y + 2f, label, Tone(GroupPageMath.Badness(g.warmth)), Icons.Heart, T(g.camp != null ? "CC_GroupPage_WarmthTipCamp" : "CC_GroupPage_WarmthTip"));
                rx -= 6f;
            }
            if (rx - x > 40f) UiKit.LabelFit(new Rect(x, y, rx - x, 22f), g.count, UiKit.Faint, GameFont.Tiny);
            y += 28f;
            // Their stay: when they came and how long they mean to stay, in words, and the share of it gone as a bar.
            var parts = new List<string>();
            if (!g.since.NullOrEmpty()) parts.Add(g.since);
            if (!g.until.NullOrEmpty()) parts.Add(g.until);
            if (parts.Count > 0)
            {
                UiKit.LabelFit(new Rect(r.x, y, r.width, 20f), string.Join("  ·  ", parts), UiKit.Ink, GameFont.Small);
                y += 21f;
                if (g.stayFill >= 0f)
                {
                    var bar = new Rect(r.x, y, r.width, 6f);
                    UiKit.Bar(bar, g.stayFill, g.untilLevel == StayUntil.Leaving || g.untilLevel == StayUntil.Soon ? UiKit.Warn : UiKit.Info);
                    TooltipHandler.TipRegion(new Rect(r.x, y - 21f, r.width, 28f), T("CC_GroupPage_StayTip"));
                    y += 8f;
                }
            }
            return y + 6f;
        }

        // ---------------- The sections ----------------

        /// <summary>The page's sections, made again with each new build of the page (twice a second at most).</summary>
        public static List<PaneSection> Sections(GroupPage g)
        {
            if (sectionsOf == g && sections != null) return sections;
            var list = new List<PaneSection>();
            var s = g.stock;
            if (s != null && (s.food || s.wood || s.room))
                list.Add(new PaneSection { key = "stocks", header = T("CC_GroupPage_Stocks"), icon = HudIcons.Stock, custom = (x, y, w) => Stocks(x, y, w, s) });
            if (g.needs != null && g.needs.Count > 0)
                list.Add(new PaneSection { key = "needs", header = T("CC_GroupPage_Needs"), icon = Icons.Wishes, custom = (x, y, w) => Needs(x, y, w, g) });
            if (g.people.Count > 0)
                list.Add(new PaneSection { key = "people", header = T("CC_GroupPage_People"), icon = Icons.People, right = g.count, custom = (x, y, w) => People(x, y, w, g) });
            if (g.beds.Count > 0 || g.fire != null)
                list.Add(new PaneSection { key = "night", header = T("CC_GroupPage_Night"), icon = WeatherCharts.Moon, custom = (x, y, w) => Night(x, y, w, g) });
            if (g.goods.Count > 0)
                list.Add(new PaneSection { key = "goods", header = T(g.camp != null ? "CC_GroupPage_GoodsCamp" : "CC_GroupPage_Goods"), icon = Icons.Trader, custom = (x, y, w) => Goods(x, y, w, g) });
            var m = g.mark;
            if (m != null && (m.grove >= 0f || m.game >= 0f))
                list.Add(new PaneSection { key = "mark", header = T("CC_GroupPage_Mark"), icon = Icons.LensLand, custom = (x, y, w) => Mark(x, y, w, m) });
            if (g.moments.Count > 0)
                list.Add(new PaneSection { key = "stay", header = T("CC_GroupPage_Moments"), icon = Icons.History, custom = (x, y, w) => Moments(x, y, w, g) });
            sectionsOf = g;
            sections = list;
            return list;
        }

        // ---------------- Stocks ----------------

        private static float Stocks(float x, float y, float w, CampStock s)
        {
            float start = y;
            if (s.food)
            {
                var l = GroupPageMath.FoodLevel(s.foodUrgency);
                y += Bar(x, y, w, ThingDefOf.MealSimple, null, null, T("CC_GroupPage_Food"), T("CC_GroupPage_Stock_" + l), s.foodFill, GroupPageMath.Badness(l), T("CC_GroupPage_FoodTip"));
            }
            if (s.wood)
            {
                var l = GroupPageMath.WoodLevel(s.woodUrgency);
                y += Bar(x, y, w, ThingDefOf.WoodLog, null, null, T("CC_GroupPage_Wood"), T("CC_GroupPage_Stock_" + l), s.woodFill, GroupPageMath.Badness(l), T("CC_GroupPage_WoodTip"));
            }
            if (s.room)
            {
                var l = GroupPageMath.Room(s.used, s.capacity, s.lyingOut);
                y += Bar(x, y, w, s.storeDef, s.storeStuff, Icons.Base, T("CC_GroupPage_Room"), T("CC_GroupPage_Room_" + l), GroupPageMath.RoomFill(s.used, s.capacity),
                    GroupPageMath.Badness(l), T("CC_GroupPage_RoomTip"));
            }
            return y - start;
        }

        /// <summary>One stock or one mark on the land: the game's icon, its name, its level in words on the right, the bar under them.</summary>
        private static float Bar(float x, float y, float w, ThingDef def, ThingDef stuff, Texture2D icon, string label, string level, float fill, int badness, string tip)
        {
            const float levelW = 170f;
            var c = Tone(badness);
            var iconRect = new Rect(x, y + 4f, GroupPageMath.IconSize, GroupPageMath.IconSize);
            if (!DefIcon(iconRect, def, stuff) && icon != null) UiKit.Icon(iconRect, icon, UiKit.Ink);
            float tx = x + GroupPageMath.IconSize + 8f;
            UiKit.LabelFit(new Rect(tx, y, w - (tx - x) - levelW, 18f), label, UiKit.Ink, GameFont.Small);
            UiKit.LabelFit(new Rect(x + w - levelW, y, levelW, 18f), level, c, GameFont.Tiny, TextAnchor.MiddleRight);
            UiKit.Bar(new Rect(tx, y + 22f, w - (tx - x), 8f), fill, c);
            var row = new Rect(x, y, w, GroupPageMath.StockRow);
            if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(row, tip);
            return GroupPageMath.StockRow + 4f;
        }

        /// <summary>The game's icon for a thing, where it has one that draws. False when not drawn.</summary>
        private static bool DefIcon(Rect r, ThingDef def, ThingDef stuff)
        {
            if (def == null) return false;
            try
            {
                if (!Widgets.CanDrawIconFor(def)) return false;
                Widgets.DefIcon(r, def, stuff);
                return true;
            }
            catch (Exception)
            {
                // A modded thing without a usable graphic.
                return false;
            }
        }

        // ---------------- Needs ----------------

        private static float Needs(float x, float y, float w, GroupPage g)
        {
            float start = y;
            foreach (var n in g.needs)
            {
                float top = y;
                var iconRect = new Rect(x, y + 1f, 20f, 20f);
                if (!NeedIcon(iconRect, n.need, g.stock)) UiKit.Icon(iconRect, Icons.Wishes, UiKit.Ink);
                float tx = x + 28f;
                string pill = T(n.pressing ? "CC_GroupPage_Pressing" : "CC_GroupPage_AtIt");
                var pc = n.pressing ? UiKit.Bad : UiKit.Warn;
                float pw = UiKit.PillWidth(pill, null, pc);
                UiKit.LabelFit(new Rect(tx, y, w - (tx - x) - pw - 6f, 22f), T("CC_GroupPage_Need_" + n.need), UiKit.Ink, GameFont.Small);
                UiKit.Pill(x + w - pw, y + 2f, pill, pc, null, T(n.pressing ? "CC_GroupPage_PressingTip" : "CC_GroupPage_AtItTip"));
                y += 22f;
                if (!n.why.NullOrEmpty())
                {
                    var wr = new Rect(tx, y, w - (tx - x), 16f);
                    UiKit.LabelFit(wr, n.why, UiKit.Faint, GameFont.Tiny);
                    TooltipHandler.TipRegion(wr, n.why);
                    y += 16f;
                }
                if (!n.doing.NullOrEmpty())
                {
                    var dr = new Rect(tx, y, w - (tx - x), 16f);
                    UiKit.LabelFit(dr, n.doing, UiKit.Ink, GameFont.Tiny);
                    TooltipHandler.TipRegion(dr, n.doing);
                    y += 16f;
                }
                y += 6f;
                if (y - top < 26f) y = top + 26f;
            }
            return y - start;
        }

        private static bool NeedIcon(Rect r, CampNeed n, CampStock s)
        {
            switch (n)
            {
                case CampNeed.Food: return DefIcon(r, ThingDefOf.MealSimple, null);
                case CampNeed.Tend: return DefIcon(r, ThingDefOf.MedicineHerbal, null);
                case CampNeed.Wood: return DefIcon(r, ThingDefOf.WoodLog, null);
                case CampNeed.Burn: return DefIcon(r, ThingDefOf.Campfire, null);
                case CampNeed.Store:
                case CampNeed.Room:
                    if (DefIcon(r, s?.storeDef, s?.storeStuff)) return true;
                    UiKit.Icon(r, Icons.Base, UiKit.Ink);
                    return true;
                case CampNeed.Help:
                case CampNeed.Sapling:
                    UiKit.Icon(r, GroupPageIcons.Harvest, UiKit.Ink);
                    return true;
                default: return false;
            }
        }

        // ---------------- People ----------------

        private static readonly List<UiKit.PillSpec> pills = new List<UiKit.PillSpec>();

        private static float People(float x, float y, float w, GroupPage g)
        {
            float start = y;
            foreach (var p in g.people)
            {
                if (p.pawn == null) continue;
                y += Person(x, y, w, p) + 4f;
            }
            return y - start;
        }

        private static float Person(float x, float y, float w, GroupPerson p)
        {
            const float pad = 6f;
            float face = GroupPageMath.FaceSize;
            float tx = x + pad + face + 8f, tw = w - (tx - x) - pad;
            pills.Clear();
            foreach (var (want, met, tip) in p.wants)
                pills.Add(new UiKit.PillSpec(T("CC_GroupPage_Want_" + want), met ? UiKit.Good : UiKit.Info, met ? GroupPageIcons.Check : null, tip));
            float wantsH = pills.Count > 0 ? UiKit.Pills(tx, 0f, tw, pills, false) : 0f;
            int wantRows = pills.Count == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt((wantsH + 4f) / (UiKit.PillHeight + 4f)));
            bool ties = p.likes.Count > 0 || p.avoids.Count > 0;
            float h = GroupPageMath.PersonHeight(p.doing != null, wantRows, ties);
            var card = new Rect(x, y, w, h);
            UiKit.Card(card, null, false, false);
            var ring = p.moodKnown ? Tone(GroupPageMath.Badness(p.mood)) : UiKit.Neutral;
            var faceRect = new Rect(x + pad, y + pad, face, face);
            UiKit.Portrait(faceRect, p.pawn, ring);
            // The name, what they are in the group, and their mood on the right.
            float cy = y + 5f;
            float rx = x + w - pad;
            if (p.moodKnown)
            {
                string mood = T("CC_GroupPage_Mood_" + p.mood);
                var mc = Tone(GroupPageMath.Badness(p.mood));
                float mw = UiKit.PillWidth(mood, null, mc);
                rx -= mw;
                UiKit.Pill(rx, cy + 1f, mood, mc, null, T("CC_GroupPage_MoodTip_" + p.mood));
                rx -= 6f;
            }
            Text.Font = GameFont.Small;
            string name = UiKit.Fit(p.pawn.LabelShortCap, Mathf.Max(30f, rx - tx - (p.role != null ? 90f : 0f)));
            float nw = Text.CalcSize(name).x;
            var nameRect = new Rect(tx, cy, Mathf.Min(nw + 2f, rx - tx), 22f);
            UiKit.LabelFit(nameRect, name, UiKit.Ink, GameFont.Small);
            if (p.role != null && nameRect.xMax + 6f < rx)
                UiKit.Pill(nameRect.xMax + 6f, cy + 1f, p.role, UiKit.Info, p.roleIcon, null, rx - nameRect.xMax - 6f);
            cy += 22f;
            if (p.doing != null)
            {
                var dr = new Rect(tx, cy, tw, 16f);
                UiKit.LabelFit(dr, p.doing, UiKit.Faint, GameFont.Tiny);
                TooltipHandler.TipRegion(dr, p.doing);
                cy += 16f;
            }
            if (pills.Count > 0)
            {
                cy += 2f;
                cy += UiKit.Pills(tx, cy, tw, pills);
            }
            if (ties)
            {
                cy += 4f;
                float fx = Ties(tx, cy, p.likes, Icons.Heart, UiKit.Good, p.likesTip);
                if (p.avoids.Count > 0) Ties(fx + (p.likes.Count > 0 ? 10f : 0f), cy, p.avoids, Icons.Vendetta, UiKit.Bad, p.avoidsTip);
            }
            // Their portrait and name lead to them on the map.
            var hit = new Rect(x, y, Mathf.Min(w, nameRect.xMax - x + 4f), face + pad * 2f);
            if (Mouse.IsOver(hit)) Widgets.DrawHighlight(faceRect);
            TooltipHandler.TipRegion(hit, p.tip);
            if (Widgets.ButtonInvisible(hit, false) && p.pawn.Spawned) CameraJumper.TryJumpAndSelect(p.pawn);
            return h;
        }

        /// <summary>A mark and the small faces of the colonists it names. Returns where it ends.</summary>
        private static float Ties(float x, float y, List<Pawn> who, Texture2D icon, Color c, string tip)
        {
            if (who.Count == 0) return x;
            float size = GroupPageMath.TieSize;
            float start = x;
            UiKit.Icon(new Rect(x, y + 2f, size - 4f, size - 4f), icon, c);
            x += size;
            foreach (var o in who)
            {
                UiKit.Portrait(new Rect(x, y, size, size), o, c);
                x += size + 3f;
            }
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(new Rect(start, y, x - start, size), tip);
            return x;
        }

        // ---------------- Their night ----------------

        private static float Night(float x, float y, float w, GroupPage g)
        {
            float start = y;
            const float row = 26f;
            foreach (var b in g.beds)
            {
                DefIcon(new Rect(x, y + 1f, 24f, 24f), b.def, b.stuff);
                string who = b.partner != null ? "CC_GroupPage_BedTwo".Translate(b.sleeper.LabelShort.Named("A"), b.partner.LabelShort.Named("B")).Resolve() : b.sleeper.LabelShort;
                float rx = x + w;
                if (b.rented)
                {
                    string paid = T(b.paid ? "CC_GroupPage_Paid" : "CC_GroupPage_ToPay");
                    UiKit.LabelFit(new Rect(rx - 70f, y, 70f, row), paid, b.paid ? UiKit.Good : UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
                    rx -= 74f;
                    string fee = b.fee.ToString();
                    Text.Font = GameFont.Small;
                    float fw = Text.CalcSize(fee).x + 2f;
                    UiKit.LabelFit(new Rect(rx - fw, y, fw, row), fee, UiKit.Ink, GameFont.Small, TextAnchor.MiddleRight);
                    rx -= fw + 2f;
                    DefIcon(new Rect(rx - 18f, y + 4f, 18f, 18f), ThingDefOf.Silver, null);
                    rx -= 24f;
                }
                string label = (b.rented ? "CC_GroupPage_BedRented" : "CC_GroupPage_BedOwn").Translate(who.Named("WHO"), b.def.label.Named("BED")).Resolve();
                UiKit.LabelFit(new Rect(x + 30f, y, rx - x - 30f, row), label, UiKit.Ink, GameFont.Small);
                y += row;
            }
            if (g.fire != null)
            {
                DefIcon(new Rect(x, y + 1f, 24f, 24f), g.fire.def, g.fire.Stuff);
                float tx = x + 30f;
                if (g.fireWatch != null)
                {
                    UiKit.Portrait(new Rect(tx, y + 3f, 20f, 20f), g.fireWatch, UiKit.Info);
                    tx += 26f;
                }
                string words = g.fireWatch != null ? "CC_GroupPage_FireWatch".Translate(g.fireWatch.LabelShort.Named("NAME")).Resolve() : T("CC_GroupPage_Fire");
                UiKit.LabelFit(new Rect(tx, y, x + w - tx, row), words, UiKit.Ink, GameFont.Small);
                y += row;
            }
            return y - start;
        }

        // ---------------- Their goods ----------------

        private static float Goods(float x, float y, float w, GroupPage g)
        {
            const float h = 26f, labelMost = 120f;
            float cx = x, cy = y;
            Text.Font = GameFont.Tiny;
            foreach (var good in g.goods)
            {
                var t = good?.thing;
                if (t == null || t.Destroyed) continue;
                string label = UiKit.Fit(t.LabelCapNoCount, labelMost);
                string count = GroupPageMath.CountWords(good.count);
                float countW = Text.CalcSize(count).x + 4f;
                float cw = GroupPageMath.GoodsIcon + 12f + Mathf.Min(labelMost, Text.CalcSize(label).x + 2f) + countW;
                if (cx > x && cx + cw > x + w)
                {
                    cx = x;
                    cy += h + 4f;
                }
                var r = new Rect(cx, cy, cw, h);
                UiKit.Card(r, null, false, true);
                try
                {
                    Widgets.ThingIcon(new Rect(cx + 4f, cy + 3f, GroupPageMath.GoodsIcon, GroupPageMath.GoodsIcon), t);
                }
                catch (Exception)
                {
                    // A modded thing without a usable graphic: just its name.
                }
                UiKit.LabelFit(new Rect(cx + GroupPageMath.GoodsIcon + 8f, cy, cw - GroupPageMath.GoodsIcon - 10f - countW, h), label, UiKit.Ink, GameFont.Tiny);
                // How many, as the trade window shows it: the number after the name, quieter.
                UiKit.LabelFit(new Rect(r.xMax - countW - 3f, cy, countW, h), count, UiKit.Faint, GameFont.Tiny);
                var thing = t;
                int n = good.count;
                TooltipHandler.TipRegion(r, () => "CC_GroupPage_GoodsTip".Translate(thing.LabelCapNoCount.Named("THING"), n.Named("COUNT")).Resolve()
                    + (thing.def.description.NullOrEmpty() ? "" : "\n\n" + GroupPageMath.Cut(thing.def.description, GroupPageMath.TipMost)),
                    thing.thingIDNumber ^ 0x6A11);
                cx += cw + 4f;
                Text.Font = GameFont.Tiny;
            }
            if (g.moreGoods)
            {
                string more = T("CC_GroupPage_MoreGoods");
                float mw = UiKit.PillWidth(more);
                if (cx > x && cx + mw > x + w)
                {
                    cx = x;
                    cy += h + 4f;
                }
                UiKit.Pill(cx, cy + 4f, more, UiKit.Faint, null, T("CC_GroupPage_MoreGoodsTip"));
            }
            Text.Font = GameFont.Small;
            return cy - y + h + 2f;
        }

        // ---------------- Their mark on the land ----------------

        private static float Mark(float x, float y, float w, CampMark m)
        {
            float start = y;
            if (m.grove >= 0f)
            {
                var l = GroupPageMath.Grove(m.grove);
                y += Bar(x, y, w, null, null, GroupPageIcons.Chop, T("CC_GroupPage_Trees"), T("CC_GroupPage_Thin_" + l), GroupPageMath.ThinFill(m.grove, CampMindMath.ThinMost),
                    GroupPageMath.Badness(l), T("CC_GroupPage_TreesTip"));
            }
            if (m.game >= 0f)
            {
                var l = GroupPageMath.Game(m.game);
                y += Bar(x, y, w, null, null, GroupPageIcons.Hunt, T("CC_GroupPage_Game"), T("CC_GroupPage_Thin_" + l), GroupPageMath.ThinFill(m.game, NpcGiveTakeMath.GameStops),
                    GroupPageMath.Badness(l), T("CC_GroupPage_GameTip"));
            }
            return y - start;
        }

        // ---------------- The stay's moments ----------------

        private static float Moments(float x, float y, float w, GroupPage g)
        {
            const float badge = 18f, whenW = 112f;
            float start = y;
            float tx = x + badge + 8f, tw = Mathf.Max(60f, w - badge - 8f - whenW - 6f);
            for (int i = 0; i < g.moments.Count; i++)
            {
                var m = g.moments[i];
                Text.Font = GameFont.Small;
                if (m.measuredWidth != tw)
                {
                    m.measuredWidth = tw;
                    m.height = Mathf.Max(badge + 2f, Text.CalcHeight(m.text ?? "", tw));
                }
                float h = m.height + 6f;
                // The line between one moment and the one before it.
                if (i < g.moments.Count - 1) Widgets.DrawBoxSolid(new Rect(x + badge / 2f - 0.5f, y + badge, 1f, h - badge + 1f), UiKit.DividerColor);
                MomentBadge(new Rect(x, y, badge, badge), m, g);
                GUI.color = m.arrival ? UiKit.Faint : UiKit.Ink;
                Widgets.Label(new Rect(tx, y, tw, m.height), m.text ?? "");
                GUI.color = Color.white;
                UiKit.LabelFit(new Rect(x + w - whenW, y, whenW, 18f), m.when, UiKit.Faint, GameFont.Tiny, TextAnchor.MiddleRight);
                var row = new Rect(x, y, w, h - 2f);
                if (!m.tip.NullOrEmpty())
                {
                    if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                    TooltipHandler.TipRegion(row, m.tip);
                }
                y += h;
            }
            Text.Font = GameFont.Small;
            return y - start;
        }

        private static void MomentBadge(Rect r, GroupMomentRow m, GroupPage g)
        {
            if (m.arrival)
            {
                UiKit.Badge(r, g.camp != null ? Icons.Base : g.idle == IdleGroup.Caravan ? Icons.Trader : Icons.Visitor, UiKit.Info);
                return;
            }
            switch (m.tone)
            {
                case MomentTone.Good:
                    UiKit.Badge(r, Icons.Heart, UiKit.Good);
                    break;
                case MomentTone.Bad:
                    UiKit.Badge(r, Icons.Warning, UiKit.Bad);
                    break;
                case MomentTone.Asked:
                    UiKit.Badge(r, Icons.Inbox, UiKit.Gold);
                    break;
                default:
                    UiKit.Badge(r, Icons.Journal, UiKit.Faint);
                    break;
            }
        }
    }
}
