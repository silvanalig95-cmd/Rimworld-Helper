using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Old camps' sites as the region window shows them (CampGround.cs, CampSiteGrowMath.cs; the player's rule since 3
    /// December 2026 that windows are designed, not just laid out): each site a card with its name, how far it has grown (a
    /// pill and four steps), what stands of it as chips with the game's own building icons, and who held it as a small
    /// timeline, each holder by their people's icon in their colour with what they put up. A camp's own card shows the site
    /// it moved into the same way: the pill and the pieces.
    /// </summary>
    public static class CampSitesPanel
    {
        private const float Gap = 8f, Node = 20f, MostHolds = 4;

        /// <summary>A stage's colour: a fire with tents dim, huts cool, a settled camp gold, a hamlet warm.</summary>
        public static Color StageColor(int stage) => stage >= CampSiteGrowMath.Hamlet ? UiKit.Warm : stage == 2 ? UiKit.Gold : stage == 1 ? UiKit.Cool : UiKit.Dim;

        /// <summary>The pill with how far it has grown, and its steps beside it, one lit for each it has reached. Returns the width used.</summary>
        public static float StagePill(float x, float y, int stage, bool draw = true)
        {
            string label = CampGrounds.StageLabel(stage);
            var color = StageColor(stage);
            float w = UiKit.PillWidth(label, Icons.Making, color);
            if (draw) UiKit.Pill(x, y, label, color, Icons.Making, "CC_CampGround_StageTip".Translate());
            float sx = x + w + 6f, sy = y + UiKit.PillHeight / 2f - 3f;
            for (int i = 1; i <= CampSiteGrowMath.Hamlet; i++)
            {
                if (draw) UiKit.Bar(new Rect(sx, sy, 12f, 6f), i <= stage ? 1f : 0f, color);
                sx += 15f;
            }
            return sx - x;
        }

        /// <summary>What stands of these plans, held by <paramref name="owner"/> (nobody: an empty site), one chip for each kind of piece by its building's own icon.</summary>
        public static List<DialogsUi.Item> Pieces(IEnumerable<CampPlan> plans, Map map, Faction owner, Func<CampPlan, bool> where = null)
        {
            var items = new List<DialogsUi.Item>();
            var seen = new HashSet<string>();
            foreach (var p in plans ?? Enumerable.Empty<CampPlan>())
            {
                if (p?.def == null || p.dropped || (where != null && !where(p))) continue;
                string role = CampGrounds.AddedRole(p.role);
                if (role == "light" || role == "picket" || seen.Contains(role)) continue;
                string label = CampGrounds.PieceLabel(role);
                if (label == null || CampGrounds.StandingAt(map, p, owner) == null) continue;
                seen.Add(role);
                items.Add(new DialogsUi.Item(p.def, label, null, p.def.LabelCap, p.stuff));
            }
            return items;
        }

        // ---------------- On a camp's card ----------------

        /// <summary>The site a camp moved into, for its card: its stage and what of it stands, theirs now (taken over or added).</summary>
        private static List<DialogsUi.Item> CampPieces(Camp c) =>
            UiCache.Get(c, 81, () => Pieces(c.plans, c.map, c.faction, p => p.reuse || CampBuildMath.IsGrowth(p.role)));

        public static float CampSiteHeight(Camp c, float w)
        {
            if (c?.map == null || c.groundId < 0 || CampGrounds.ById(c.groundId) == null) return 0f;
            var items = CampPieces(c);
            return UiKit.PillHeight + 4f + (items.Count > 0 ? DialogsUi.Items(0f, 0f, w, items, null, 200f, false) + 4f : 0f) + 2f;
        }

        public static void CampSite(Camp c, float x, float y, float w)
        {
            var g = c?.map == null || c.groundId < 0 ? null : CampGrounds.ById(c.groundId);
            if (g == null) return;
            StagePill(x, y, g.stage);
            y += UiKit.PillHeight + 4f;
            var items = CampPieces(c);
            if (items.Count > 0) DialogsUi.Items(x, y, w, items, null, 200f);
        }

        // ---------------- The old sites ----------------

        /// <summary>What a site's card shows, worked out once a second.</summary>
        private sealed class Info
        {
            public string title, empty;
            public List<DialogsUi.Item> pieces;
            public Camp holding;
            public bool contested;
            public readonly List<(string line, string added, Texture2D icon, Color color)> holds = new List<(string, string, Texture2D, Color)>();
            public int before;
            public float width = -1f, height, piecesH;
            public readonly List<(float line, float added)> holdH = new List<(float, float)>();

            public static Info Of(CampGround g)
            {
                var info = new Info { title = CampGrounds.Title(g).CapitalizeFirst() };
                var holding = g.holder >= 0 ? CampTracker.Instance?.ById(g.holder) : null;
                info.holding = holding != null && holding.Active ? holding : null;
                info.contested = CampGroundMath.Contested(CampGrounds.Holds(g));
                if (info.holding == null && g.leftTick >= 0) info.empty = "CC_CampGround_EmptySince".Translate((g.leftTick / GenDate.TicksPerDay + 1).Named("DAY")).Resolve();
                info.pieces = info.holding != null ? Pieces(info.holding.plans, g.map, info.holding.faction, p => p.reuse || CampBuildMath.IsGrowth(p.role)) : Pieces(g.plans, g.map, null);
                var list = g.held.AsEnumerable().Reverse().ToList();
                foreach (var h in list.Take((int)MostHolds))
                {
                    Texture2D icon = null;
                    var color = UiKit.Faint;
                    try
                    {
                        icon = h.faction?.def?.FactionIcon;
                        if (h.faction != null) color = h.faction.Color;
                    }
                    catch (Exception)
                    {
                        icon = null;
                    }
                    if (icon == null || icon == BaseContent.BadTex) icon = Icons.Visitor;
                    string added = null;
                    if (h.how != "held")
                    {
                        var words = (h.added ?? new List<string>()).Select(CampGrounds.PieceLabel).Where(x => x != null).Distinct().ToList();
                        if (words.Count > 0) added = "CC_CampGround_HoldAdded".Translate(TextUtil.JoinAnd(words).Named("THING")).Resolve();
                    }
                    info.holds.Add((CampGrounds.HoldWords(h).CapitalizeFirst(), added, icon, color));
                }
                info.before = Math.Max(0, list.Count - (int)MostHolds);
                return info;
            }

            public float Measure(float w)
            {
                if (Mathf.Abs(width - w) < 0.5f) return height;
                width = w;
                piecesH = pieces.Count > 0 ? DialogsUi.Items(0f, 0f, w, pieces, null, 200f, false) : 0f;
                holdH.Clear();
                float tw = w - Node - 8f;
                float hh = 0f;
                foreach (var h in holds)
                {
                    Text.Font = GameFont.Small;
                    float a = Text.CalcHeight(h.line, tw);
                    Text.Font = GameFont.Tiny;
                    float b = h.added.NullOrEmpty() ? 0f : Text.CalcHeight(h.added, tw);
                    Text.Font = GameFont.Small;
                    holdH.Add((a, b));
                    hh += Mathf.Max(Node, a + b) + 6f;
                }
                if (before > 0) hh += 18f;
                height = 8f + 24f + UiKit.PillHeight + 6f + (piecesH > 0f ? piecesH : 20f) + 8f + hh + 4f;
                return height;
            }
        }

        /// <summary>The land's old camps' sites, the latest left first, each a card. Returns the y below them (unchanged with none).</summary>
        public static float Sites(float y, float w, Map map)
        {
            if (map == null) return y;
            var home = CampTracker.Instance?.HomeOf(map);
            if (home == null) return y;
            var sites = UiCache.Get(home, 79, () => CampGrounds.On(map).OrderByDescending(g => g.holder >= 0 ? int.MaxValue : g.leftTick).ToList());
            if (sites.Count == 0) return y;
            float th = UiKit.SectionTitle(0f, y, w, "CC_CampGround_SitesTitle".Translate(), sites.Count, Icons.History, UiKit.StrangerColor);
            TooltipHandler.TipRegion(new Rect(0f, y, w, th), "CC_CampGround_SitesTip".Translate());
            y += th;
            foreach (var g in sites) y = SiteCard(g, y, w) + Gap;
            return y + 6f;
        }

        private static float SiteCard(CampGround g, float y, float w)
        {
            var info = UiCache.Get(g, 80, () => Info.Of(g));
            float inner = w - 20f;
            float h = info.Measure(inner);
            var r = new Rect(0f, y, w, h);
            UiKit.Card(r, UiKit.WithAlpha(StageColor(g.stage), 0.7f), false, false);
            float x = r.x + 10f, cy = r.y + 8f;
            // Its name; a click shows it on the map.
            var titleRect = new Rect(x, cy, inner, 24f);
            UiKit.LabelFit(titleRect, info.title, UiKit.Heading);
            if (g.map != null && Widgets.ButtonInvisible(titleRect)) CameraJumper.TryJump(new GlobalTargetInfo(g.center, g.map));
            cy += 24f;
            // How far it has grown, and how it stands now.
            float px = x + StagePill(x, cy, g.stage) + 8f;
            if (info.holding != null)
                px += UiKit.Pill(px, cy, "CC_CampGround_HeldNowPill".Translate(), UiKit.Cool, Icons.Visitor, CampGrounds.HistoryLine(g)) + 4f;
            if (info.contested) px += UiKit.Pill(px, cy, "CC_CampGround_ContestedPill".Translate(), UiKit.Danger, Icons.Warning, "CC_CampGround_Contested".Translate()) + 4f;
            if (info.empty != null && px + UiKit.PillWidth(info.empty) <= x + inner) UiKit.Pill(px, cy, info.empty, UiKit.Faint);
            cy += UiKit.PillHeight + 6f;
            // What stands of it, by the game's own icons.
            if (info.piecesH > 0f) DialogsUi.Items(x, cy, inner, info.pieces, null, 200f);
            else UiKit.LabelFit(new Rect(x, cy, inner, 20f), "CC_CampGround_NothingStands".Translate(), UiKit.Faint, GameFont.Tiny);
            cy += (info.piecesH > 0f ? info.piecesH : 20f) + 8f;
            // Who held it, the latest first: a small timeline, each by their people's icon in its colour.
            float tx = x + Node + 8f, tw = inner - Node - 8f;
            for (int i = 0; i < info.holds.Count; i++)
            {
                var (line, added, icon, color) = info.holds[i];
                var (lh, ah) = info.holdH[i];
                float rowH = Mathf.Max(Node, lh + ah);
                if (i < info.holds.Count - 1 || info.before > 0) Widgets.DrawBoxSolid(new Rect(x + Node / 2f - 1f, cy + Node, 2f, rowH + 6f - Node + 2f), UiKit.CardBorder);
                UiKit.Badge(new Rect(x, cy, Node, Node), icon, color);
                Text.Font = GameFont.Small;
                GUI.color = UiKit.Ink;
                Widgets.Label(new Rect(tx, cy, tw, lh), line);
                if (ah > 0f)
                {
                    Text.Font = GameFont.Tiny;
                    GUI.color = UiKit.Faint;
                    Widgets.Label(new Rect(tx, cy + lh, tw, ah), added);
                    Text.Font = GameFont.Small;
                }
                GUI.color = Color.white;
                cy += rowH + 6f;
            }
            if (info.before > 0) UiKit.LabelFit(new Rect(tx, cy, tw, 18f), "CC_CampGround_MoreHolders".Translate(info.before).Resolve(), UiKit.Faint, GameFont.Tiny);
            return y + h;
        }
    }
}
