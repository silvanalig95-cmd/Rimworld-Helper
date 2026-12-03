using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// Defense → Defenses: the colony's defense read from its map. On the left, the map with the ways raiders walk in and
    /// the narrow places on them, then where they come from, what the colony faces, who fights, what stands already, and
    /// how it's commonly done. On the right, the defense lines, the advice (most urgent first, what's done marked), each
    /// with its reasoning and a button that puts the plan down at the place it's about, and the defense plans to place by
    /// hand. Drawn in the design's grammar (docs/design/interface.md, "The look"): the view header from the window (the
    /// "?" to its Almanac page), each part a section whose heading folds and carries its count, rows, acts greyed with why
    /// not, an empty state where a part has nothing; a colonist or a people named on the page is a link to its card, which
    /// opens in the window's drawer. The survey is worked out when the page opens (at most once a game hour unless asked
    /// again); the page's text once a second.
    /// </summary>
    public static class DefensePanel
    {
        private static Vector2 scroll;
        private static float height = 900f;
        private static Model model;
        private static float modelAt = -1f;
        private static Texture2D mini;
        private static DefenseSurvey miniFor;
        private static readonly Folds adviceFolds = new Folds("aside");
        /// <summary>The page's sections folded away this session (by key: from, face, fight, stand, how, lines, advice, plans).</summary>
        private static readonly Folds folds = new Folds();
        private static readonly Dictionary<(string, int, GameFont), float> heights = new Dictionary<(string, int, GameFont), float>();

        /// <summary>A plan the colony can't build yet: soon's colour on its edge and its reason (UI/UiKit.cs's tokens).</summary>
        private static Color HighColor => UiKit.Soon;

        private const float LeftW = 330f;
        private const float Gap = 14f;
        private const float ButtonsW = 150f;

        private class Model
        {
            public DefenseSurvey s;
            public List<DefenseAdviceItem> advice;
            public List<string> from = new List<string>(), face = new List<string>(), fight = new List<string>(), stand = new List<string>(), how = new List<string>();
            public List<(DefenseTemplateDef t, string line, string reason)> plans = new List<(DefenseTemplateDef, string, string)>();
            public Pawn marshal;
            /// <summary>The marshal's line, their name a link.</summary>
            public string marshalLine;
            public string stat;
            public int open;
        }

        /// <summary>Back to the top of the page, where the defense lines are.</summary>
        public static void ScrollToTop() => scroll = Vector2.zero;

        public static void Draw(Rect rect, Map map)
        {
            if (map == null || !map.IsPlayerHome)
            {
                UiKit.EmptyState(rect, Icons.CatDefense, "CC_NoHomeMap".Translate());
                return;
            }
            DefenseOverlay.PageDrawn();
            if (model == null || model.s?.map != map || Time.realtimeSinceStartup - modelAt > 1f)
            {
                try
                {
                    model = Build(DefenseSurvey.For(map));
                }
                catch (System.Exception e)
                {
                    CouncilLog.ErrorOnce("defenses page", e);
                    model = new Model();
                }
                modelAt = Time.realtimeSinceStartup;
            }
            var m = model;
            float top = UiKit.PageHeader(rect, Icons.Defenses ?? Icons.CatDefense, "CC_Def_Header".Translate(), "CC_Def_Sub".Translate(), m.stat, null, 300f);
            var again = new Rect(rect.xMax - 140f, rect.y + 6f, 140f, 26f);
            if (UiKit.ActButton(again, "CC_Def_SurveyAgain".Translate(), null))
            {
                DefenseSurvey.For(map, true);
                modelAt = -1f;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            TooltipHandler.TipRegion(again, "CC_Def_SurveyAgain_Tip".Translate());
            bool show = DefenseOverlay.Show;
            var showRect = new Rect(rect.xMax - 300f, rect.y + 8f, 150f, 24f);
            UiKit.Toggle(showRect, "CC_Def_ShowOnMap".Translate(), ref show);
            TooltipHandler.TipRegion(showRect, "CC_Def_ShowOnMap_Tip".Translate());
            if (show != DefenseOverlay.Show) DefenseOverlay.Show = show;
            if (m.s == null)
            {
                UiKit.EmptyState(new Rect(rect.x, rect.y + top, rect.width, rect.height - top), Icons.CatDefense, "CC_Def_NoSurvey".Translate());
                return;
            }

            var outRect = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            try
            {
                float w = view.width;
                bool two = w >= 760f;
                float lw = two ? LeftW : w;
                float rx = two ? lw + Gap : 0f;
                float rw = two ? w - lw - Gap : w;
                float left = DrawLeft(m, 0f, 0f, lw);
                float right = DrawRight(m, rx, two ? 0f : left + 10f, rw);
                height = Mathf.Max(two ? Mathf.Max(left, right) : right, 100f) + 10f;
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = UiKit.Ink;
            }
        }

        // ---------------- The model ----------------

        private static Model Build(DefenseSurvey s)
        {
            var m = new Model { s = s };
            heights.Clear();
            if (s == null) return m;
            var r = s.result;
            m.advice = DefenseAdvice.For(s);
            m.open = m.advice.Count(a => !a.done && !a.standing);
            m.stat = "CC_Def_Stat".Translate(s.raidPoints.ToString("0")).Resolve();

            // Where they come from.
            if (r == null || r.unreachable) m.from.Add("CC_Def_From_None".Translate());
            else
            {
                var sides = Enumerable.Range(0, 4).Where(i => r.sideReach[i] > 0).Select(i => DefenseSurvey.FacingWord(i)).ToList();
                m.from.Add(sides.Count == 4 ? "CC_Def_From_All".Translate().ToString()
                    : sides.Count == 1 ? "CC_Def_From_One".Translate(sides[0]).ToString()
                    : "CC_Def_From_Many".Translate(TextUtil.JoinAnd(sides)).ToString());
                if (r.concentration >= 0.35f) m.from.Add("CC_Def_From_Mostly".Translate(DefenseSurvey.Direction(DefenseMath.Compass(r.angle))).ToString());
                if (r.enclosed) m.from.Add("CC_Def_Enclosed".Translate());
                else if (r.openings > 0) m.from.Add("CC_Def_Openings".Translate(r.openings));
                // Whose ways these are, and whether a shut door is on them: only where no open way is left (DefenseMath).
                if (r.BreakAll) m.from.Add("CC_Def_Ways_Shut".Translate());
                else if (r.TotalBreak > 0)
                {
                    var shutSides = Enumerable.Range(0, 4).Where(i => r.sideBreak[i] > 0).Select(i => DefenseSurvey.FacingWord(i)).ToList();
                    m.from.Add("CC_Def_Ways_ShutSome".Translate(TextUtil.JoinAnd(shutSides)).Resolve());
                }
                else if (s.doors > 0) m.from.Add("CC_Def_Ways_Open".Translate());
                for (int i = 0; i < s.chokes.Count && i < 3; i++)
                {
                    var c = s.chokes[i];
                    string gap = "CC_Def_GapSummary".Translate(DefenseAdvice.Where(s, c.cell), s.GapWords(c), DefenseSurvey.Cells(c.c.width), Mathf.Max(1, Mathf.RoundToInt(c.c.share * 10f))).Resolve();
                    var holder = s.CoveringLine(c);
                    if (holder != null) gap += " " + "CC_Def_GapCovered".Translate(DefenseLineReview.NameOf(holder, s.map)).Resolve();
                    m.from.Add(gap);
                }
                if (DefenseSurvey.Dirty(s.map)) m.from.Add("CC_Def_SurveyDirty".Translate());
                if (s.chokes.Count == 0) m.from.Add("CC_Def_NoGaps".Translate());
            }

            // What they face.
            m.face.Add("CC_Def_Face_Points".Translate(s.raidPoints.ToString("0")).Resolve());
            if (s.hostiles.Count > 0)
            {
                var named = s.hostiles.Where(f => f != null).GroupBy(f => f.Name).Select(g => g.First()).Take(5).ToList();
                m.face.Add(PaneLinks.Mark("CC_Def_Face_Hostile".Translate(TextUtil.JoinAnd(named.Select(f => f.Name).ToList())).Resolve(), named));
            }
            else m.face.Add("CC_Def_Face_NoHostile".Translate());
            if (s.canDrop) m.face.Add("CC_Def_Face_Pods".Translate());
            if (s.canSiege) m.face.Add("CC_Def_Face_Siege".Translate());
            if (s.canBreach) m.face.Add("CC_Def_Face_Breach".Translate());
            if (s.mechanoids) m.face.Add((s.mechsYet ? "CC_Def_Face_Mechs" : "CC_Def_Face_MechsLater").Translate());
            if (s.mechClusters) m.face.Add("CC_Def_Face_Cluster".Translate());
            if (s.thickRoof >= 40) m.face.Add("CC_Def_Face_Insects".Translate(s.thickRoof));
            if (s.anomaly) m.face.Add("CC_Def_Face_Anomaly".Translate());
            if (s.wastepacks > 0) m.face.Add("CC_Def_Face_Waste".Translate(s.wastepacks));

            // Who fights.
            m.fight.Add("CC_Def_Fight_Count".Translate(s.fighters, s.ranged, s.melee).Resolve() + (s.unarmed > 0 ? " " + "CC_Def_Fight_Unarmed".Translate(s.unarmed).Resolve() : ""));
            // The best shot and the best in close fighting by name, each a link to their card.
            if (s.bestShooter != null)
                m.fight.Add(PaneLinks.Mark("CC_Def_Fight_Shooter".Translate(s.bestShooter.Named("PAWN"), s.bestShooter.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? 0,
                    s.bestShooter.equipment?.Primary?.LabelNoCount ?? "").Resolve(), s.bestShooter));
            if (s.bestMelee != null)
                m.fight.Add(PaneLinks.Mark("CC_Def_Fight_Melee".Translate(s.bestMelee.Named("PAWN"), s.bestMelee.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0,
                    s.bestMelee.equipment?.Primary?.LabelNoCount ?? "").Resolve(), s.bestMelee));
            if (s.bestRange > 0f) m.fight.Add("CC_Def_Fight_Reach".Translate(s.bestRange.ToString("0")).Resolve());

            // What stands already.
            m.stand.Add("CC_Def_Stand_Walls".Translate(s.walls, s.doors).Resolve() + " " + (r != null && r.enclosed ? "CC_Def_Stand_Enclosed" : "CC_Def_Stand_Open").Translate().Resolve());
            if (s.autoTurrets + s.mannedTurrets > 0) m.stand.Add("CC_Def_Stand_Turrets".Translate(s.autoTurrets + s.mannedTurrets).Resolve());
            m.stand.Add("CC_Def_Stand_Cover".Translate(s.cover, s.traps).Resolve());
            if (s.embrasures > 0) m.stand.Add("CC_Def_Stand_Embrasures".Translate(s.embrasures).Resolve());
            if (s.mortars > 0) m.stand.Add("CC_Def_Stand_Mortars".Translate(s.mortars).Resolve());
            if (s.outerWalls > 0) m.stand.Add("CC_Def_Stand_Double".Translate(Mathf.RoundToInt(s.doubleWalls * 100f)).Resolve());

            // How it's commonly done.
            bool low = Avail.IsPreIndustrial;
            if (r != null && !r.unreachable)
            {
                if (s.thickRoof >= 200) m.how.Add("CC_Def_How_Mountain".Translate());
                else if (s.chokes.Count > 0 && s.chokes[0].c.share >= 0.6f && !s.chokes[0].gated) m.how.Add("CC_Def_How_Pass".Translate());
                else if (r.openShare >= 0.5f) m.how.Add("CC_Def_How_Open".Translate());
            }
            for (int i = 0; i < 5; i++) m.how.Add(((low ? "CC_Def_How_Low_" : "CC_Def_How_High_") + i).Translate());

            // The plans.
            foreach (var t in DefenseTemplateDef.All)
            {
                var pieces = t.ResolveCached(s.map, out string reason);
                string line = reason ?? (pieces.Count == 0 ? "" : "CC_Build_Contains".Translate(string.Join(", ",
                    pieces.GroupBy(p => p.def).Select(g => g.Count() > 1 ? g.Count() + "× " + g.Key.label : g.Key.label))).Resolve());
                m.plans.Add((t, line, reason));
            }
            // The marshal of the colony whose home this is.
            if (ColonyCouncilMod.Settings.offices) m.marshal = OfficeTracker.For(s.map)?.HolderOf(Interplay.Marshal);
            if (m.marshal != null) m.marshalLine = PaneLinks.Mark(OfficeNames.Key("CC_Def_Marshal", m.marshal.Named("PAWN")), m.marshal);
            return m;
        }

        // ---------------- Left: the map and the facts ----------------

        private static float DrawLeft(Model m, float x, float y, float w)
        {
            var s = m.s;
            // The map, as big as the column is wide.
            float mapH = Mathf.Min(w, 330f) - 16f;
            float boxH = mapH + 46f;
            var box = new Rect(x, y, w, boxH);
            UiKit.Card(box, null, false, false);
            var area = new Rect(x + 8f, y + 8f, w - 16f, mapH);
            DrawMiniMap(s, area);
            Text.Font = GameFont.Tiny;
            float lx = x + 10f;
            // The little map's own colours (a picture's colours, as the region map's land is).
            lx = Legend(lx, y + mapH + 14f, CWay, "CC_Def_Legend_Ways".Translate());
            lx = Legend(lx, y + mapH + 14f, CGap, "CC_Def_Legend_Gaps".Translate());
            lx = Legend(lx, y + mapH + 14f, CDoor, "CC_Def_Legend_Gates".Translate());
            Legend(lx, y + mapH + 14f, CHome, "CC_Def_Legend_Home".Translate());
            Text.Font = GameFont.Small;
            y += boxH + SectionGap;
            y = Facts(x, y, w, "CC_Def_Card_From".Translate(), "from", m.from) + SectionGap;
            y = Facts(x, y, w, "CC_Def_Card_Face".Translate(), "face", m.face) + SectionGap;
            // The enemies on the land now, by group, each with its bounty's act (Services/BountyPanels.cs).
            y = BountyPanels.DefenseSection(x, y, w, s.map) + SectionGap;
            y = Facts(x, y, w, "CC_Def_Card_Fight".Translate(), "fight", m.fight) + SectionGap;
            y = Facts(x, y, w, "CC_Def_Card_Stand".Translate(), "stand", m.stand) + SectionGap;
            y = Facts(x, y, w, "CC_Def_Card_How".Translate(), "how", m.how);
            return y + 8f;
        }

        /// <summary>Between two sections (docs/design/interface.md, "Spacing and sizes").</summary>
        private const float SectionGap = 16f;

        private static float Legend(float x, float y, Color c, string text)
        {
            Widgets.DrawBoxSolid(new Rect(x, y + 5f, 10f, 4f), c);
            float tw = Text.CalcSize(text).x;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(x + 14f, y - 2f, tw + 4f, 18f), text);
            GUI.color = UiKit.Ink;
            return x + 14f + tw + 12f;
        }

        private static float Measure(string text, float w, GameFont font)
        {
            var key = (text, (int)w, font);
            if (heights.TryGetValue(key, out float h)) return h;
            var old = Text.Font;
            Text.Font = font;
            h = LinkTextMath.HasMarks(text) ? LinkText.Height(text, w, font) : Text.CalcHeight(text, w);
            Text.Font = old;
            if (heights.Count > 400) heights.Clear();
            heights[key] = h;
            return h;
        }

        /// <summary>
        /// A section of facts: its heading (folding, with its name) and a row for each line, a small dot before it, the names
        /// in it links. Returns the y under it.
        /// </summary>
        private static float Facts(float x, float y, float w, string title, string key, List<string> lines)
        {
            y += UiKit.SectionHeading(x, y, w, title, -1, folds, key, out bool open);
            if (!open) return y;
            float textW = w - 12f;
            foreach (var l in lines)
            {
                float lh = Measure(l, textW, GameFont.Tiny);
                Widgets.DrawBoxSolid(new Rect(x + 3f, y + 6f, 3f, 3f), UiKit.HeaderColor);
                LinkText.Draw(new Rect(x + 12f, y, textW, lh), l, UiKit.Ink, GameFont.Tiny);
                y += lh + 3f;
            }
            Text.Font = GameFont.Small;
            return y;
        }

        // ---------------- The little map ----------------

        private static readonly Color32 CRock = new Color32(92, 86, 78, 255);
        private static readonly Color32 COpen = new Color32(46, 52, 40, 255);
        private static readonly Color32 CHome = new Color32(70, 98, 58, 255);
        private static readonly Color32 CWater = new Color32(40, 76, 120, 255);
        private static readonly Color32 CWall = new Color32(200, 200, 200, 255);
        private static readonly Color32 CDoor = new Color32(115, 190, 255, 255);
        private static readonly Color32 COther = new Color32(120, 110, 100, 255);
        private static readonly Color32 CBridge = new Color32(150, 125, 85, 255);
        private static readonly Color32 CFog = new Color32(18, 18, 18, 255);
        private static readonly Color32 CWay = new Color32(240, 75, 60, 255);
        private static readonly Color32 CGap = new Color32(255, 230, 75, 255);
        private static readonly Color32 CCore = new Color32(225, 225, 190, 255);

        /// <summary>The map in a few colors, drawn once per survey into a texture: ground, rock, water, walls, home, the ways in and the gaps.</summary>
        private static void DrawMiniMap(DefenseSurvey s, Rect area)
        {
            if (miniFor != s || mini == null)
            {
                if (mini != null) UnityEngine.Object.Destroy(mini);
                mini = MakeMini(s);
                miniFor = s;
            }
            if (mini == null) return;
            float scale = Mathf.Min(area.width / s.grid.w, area.height / s.grid.h);
            var r = new Rect(area.x + (area.width - s.grid.w * scale) / 2f, area.y + (area.height - s.grid.h * scale) / 2f, s.grid.w * scale, s.grid.h * scale);
            GUI.DrawTexture(r, mini);
            Widgets.DrawBox(r);
            if (!Mouse.IsOver(r)) return;
            var mp = Event.current.mousePosition;
            int cx = Mathf.Clamp((int)((mp.x - r.x) / scale), 0, s.grid.w - 1);
            int cz = Mathf.Clamp((int)((r.yMax - mp.y) / scale), 0, s.grid.h - 1);
            TooltipHandler.TipRegion(r, "CC_Def_MapTip".Translate());
            if (Widgets.ButtonInvisible(r))
            {
                Pages.LeaveForMap();
                CameraJumper.TryJump(new IntVec3(cx, 0, cz), s.map);
            }
        }

        private static Texture2D MakeMini(DefenseSurvey s)
        {
            var g = s.grid;
            var r = s.result;
            if (g == null) return null;
            var px = new Color32[g.w * g.h];
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c;
                switch (g.kind[i])
                {
                    case DefenseMath.Rock: c = CRock; break;
                    case DefenseMath.Water: c = CWater; break;
                    case DefenseMath.Wall: c = CWall; break;
                    case DefenseMath.Door: c = CDoor; break;
                    case DefenseMath.Other: c = COther; break;
                    case DefenseMath.Bridge: c = CBridge; break;
                    case DefenseMath.Unknown: c = CFog; break;
                    default: c = g.core[i] ? CCore : g.home[i] ? CHome : COpen; break;
                }
                if (r?.flow != null && r.flow[i] > 0 && g.kind[i] != DefenseMath.Door)
                {
                    // Ways in: redder where more of them pass.
                    float t = Mathf.Clamp01(0.45f + r.flow[i] / (float)Mathf.Max(1, r.walks) * 3f);
                    c = Color32.Lerp(c, CWay, t);
                }
                px[i] = c;
            }
            foreach (var info in s.chokes)
                foreach (int i in info.c.span)
                    px[i] = info.gated || info.coveredBy >= 0 ? CDoor : CGap;
            var tex = new Texture2D(g.w, g.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        // ---------------- Right: the advice and the plans ----------------

        private static float DrawRight(Model m, float x, float y, float w)
        {
            var s = m.s;
            try
            {
                y = DefenseLinesPanel.Draw(s, x, y, w, folds);
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("defense lines on the page", e);
            }
            y += SectionGap - 6f;
            y += UiKit.SectionHeading(x, y, w, "CC_Def_Advice".Translate(), m.open, folds, "advice", out bool adviceOpen,
                m.open > 0 ? "CC_Def_AdviceOpen".Translate(m.open).Resolve() : "CC_Def_AdviceNone".Translate().Resolve());
            if (adviceOpen)
            {
                if (m.marshalLine != null && m.advice.Any(a => !a.done && !a.standing))
                {
                    var face = new Rect(x + 2f, y + 2f, 26f, 26f);
                    UiKit.Portrait(face, m.marshal, UiKit.Gold);
                    if (Widgets.ButtonInvisible(face, false))
                    {
                        Cards.Click();
                        Cards.Open(m.marshal);
                    }
                    LinkText.Line(new Rect(x + 34f, y + 4f, w - 36f, 22f), m.marshalLine, UiKit.Quote, GameFont.Tiny);
                    y += 34f;
                }
                if (m.advice.Count == 0) y += UiKit.EmptyState(x, y, w, Icons.Priorities, "CC_Def_AdviceEmpty".Translate(), 90f);
                foreach (var a in m.advice) y = AdviceCard(a, s, x, y, w) + 8f;
                // The advice set aside with "Not this", to bring back.
                y += AheadPanel.Aside(x, y, w, DefenseAdvice.Source, adviceFolds) + 8f;
            }
            y += SectionGap - 8f;
            // Weapons for each colonist (Weapons/WeaponPickUi.cs): the colony's view of the best weapon for each, opened here
            // by a colonist's ask in the inbox.
            try
            {
                if (WeaponPickPanel.TakeFocus())
                {
                    if (!folds.IsOpen(WeaponPickPanel.FoldKey)) folds.Toggle(WeaponPickPanel.FoldKey);
                    scroll.y = y;
                }
                float before = y;
                y = WeaponPickPanel.Draw(s.map, x, y, w, folds);
                if (y > before) y += SectionGap - 8f;
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("weapons for each colonist on the page", e);
            }
            // Clothes and armour for each colonist (Apparel/ApparelPickUi.cs), next to the weapons: each colonist's gaps and
            // the better pieces the colony has, opened here by the quiet line on the gear tab.
            try
            {
                if (ApparelPickPanel.TakeFocus())
                {
                    if (!folds.IsOpen(ApparelPickPanel.FoldKey)) folds.Toggle(ApparelPickPanel.FoldKey);
                    scroll.y = y;
                }
                float before = y;
                y = ApparelPickPanel.Draw(s.map, x, y, w, folds);
                if (y > before) y += SectionGap - 8f;
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("clothes and armour for each colonist on the page", e);
            }
            y += UiKit.SectionHeading(x, y, w, "CC_Def_Plans".Translate(), m.plans.Count, folds, "plans", out bool plansOpen, "CC_Def_PlansSub".Translate().Resolve());
            if (plansOpen)
                foreach (var (t, line, reason) in m.plans)
                    y = PlanCard(t, line, reason, s, x, y, w) + 8f;
            return y;
        }

        private static Color LevelColor(AdviceLevel l) => UiKit.LevelColor(l);

        /// <summary>A piece of advice as a row: its level, what to do and why, and its acts at the right, each greyed with why when it can't be done.</summary>
        private static float AdviceCard(DefenseAdviceItem a, DefenseSurvey s, float x, float y, float w)
        {
            float textX = x + 100f;
            float textW = Mathf.Max(80f, w - 100f - ButtonsW - 8f);
            float titleH = Measure(a.title ?? "", textW, GameFont.Small);
            float whyH = Measure(a.why ?? "", textW, GameFont.Tiny);
            bool gap = a.choke >= 0 && a.choke < s.chokes.Count && a.key != null && (a.key.StartsWith("gap") || a.key.StartsWith("cover"));
            var lineThere = gap ? DefenseLines.Of(s.map)?.ForChoke(s, s.chokes[a.choke]) : null;
            int buttons = (a.template != null && !a.done ? 1 : 0) + (a.look.IsValid ? 1 : 0) + (a.article != null ? 1 : 0) + (gap ? 1 : 0) + (a.done ? 0 : 1);
            float h = Mathf.Max(56f, titleH + whyH + 16f, buttons * 28f + 8f);
            var color = a.done ? UiKit.Done : LevelColor(a.Level);
            var r = new Rect(x, y, w, h);
            UiKit.Card(r, UiKit.WithAlpha(color, a.done ? 0.35f : 0.7f), false, false);
            if (a.done)
            {
                UiKit.Pill(x + 10f, y + 10f, "CC_Def_Done_Pill".Translate(), UiKit.Done, null, null, 84f);
                GUI.color = UiKit.WithAlpha(UiKit.Ink, 0.6f);
            }
            else UiKit.Pill(x + 10f, y + 10f, (a.standing ? "CC_Def_Standing_Pill" : "CC_Level_" + a.Level).Translate(), color, a.Level >= AdviceLevel.High ? Icons.Warning : null, null, 84f);
            // The level's colour on its tag and the card's edge, beside the words; the title in ink.
            GUI.color = a.done ? UiKit.Faint : UiKit.Ink;
            Widgets.Label(new Rect(textX, y + 6f, textW, titleH), a.title);
            GUI.color = a.done ? UiKit.Dim : UiKit.Ink;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(textX, y + 6f + titleH, textW, whyH), a.why);
            Text.Font = GameFont.Small;
            GUI.color = UiKit.Ink;

            float bx = x + w - ButtonsW - 6f, by = y + 6f;
            if (a.template != null && !a.done)
            {
                // Greyed with the reason when the colony can't build it yet, rather than refused after the click.
                string reason = a.template.UnavailableReason(s.map);
                if (UiKit.ActButton(new Rect(bx, by, ButtonsW, 24f), "CC_Def_PlanHere".Translate(), reason, "CC_Def_PlanHere_Tip".Translate(a.template.LabelNow).Resolve()))
                    Designator_PlanDefense.Begin(a.template, true, a.choke);
                by += 28f;
            }
            if (a.look.IsValid)
            {
                if (UiKit.ActButton(new Rect(bx, by, ButtonsW, 24f), "CC_Show".Translate(), null, "CC_Plan_ShowTip".Translate()))
                {
                    Pages.LeaveForMap();
                    DefenseOverlay.Show = true;
                    CameraJumper.TryJump(a.look, s.map);
                }
                by += 28f;
            }
            if (a.article != null)
            {
                if (UiKit.ActButton(new Rect(bx, by, ButtonsW, 24f), "CC_ReadMore".Translate(), null, "CC_Same_ReadMoreTip".Translate(a.article.label.CapitalizeFirst()).Resolve()))
                    MainTabWindow_Council.OpenAlmanac(a.article);
                by += 28f;
            }
            if (gap)
            {
                if (UiKit.ActButton(new Rect(bx, by, ButtonsW, 24f), (lineThere != null ? "CC_DefLine_OpenIts" : "CC_DefLine_MakeLine").Translate(), null,
                        (lineThere != null ? "CC_DefLine_OpenIts_Tip" : "CC_DefLine_MakeLine_Tip").Translate()))
                {
                    if (lineThere != null) DefenseLinesPanel.Open(s.map, lineThere);
                    else DefenseLinesPanel.MakeFromAdvice(s, a.choke);
                }
                by += 28f;
            }
            // Not this: set aside here and on the Plan page alike, until brought back below the advice.
            if (!a.done && AheadPanel.NotThis(new Rect(bx, by, ButtonsW, 24f), DefenseAdvice.KeyOf(a), a.title, s.map)) modelAt = -1f;
            return y + h;
        }

        /// <summary>A defense plan as a row: its picture, name, size and purpose, what it holds, and its acts, greyed with why when it can't be built yet.</summary>
        private static float PlanCard(DefenseTemplateDef t, string line, string reason, DefenseSurvey s, float x, float y, float w)
        {
            const float icon = 44f;
            float textX = x + icon + 18f;
            float textW = Mathf.Max(80f, w - icon - 18f - ButtonsW - 8f);
            var g = t.GridFor(s?.map, DefensePlanConfig.For(t));
            string title = t.LabelCapNow + "  (" + g.W + "×" + g.H + ")";
            string purpose = t.purpose ?? t.description ?? "";
            float titleH = Measure(title, textW, GameFont.Small);
            float purposeH = Measure(purpose, textW, GameFont.Tiny);
            float lineH = line.NullOrEmpty() ? 0f : Measure(line, textW, GameFont.Tiny);
            float h = Mathf.Max(icon + 12f, titleH + purposeH + lineH + 16f, 66f);
            var r = new Rect(x, y, w, h);
            UiKit.Card(r, reason != null ? UiKit.WithAlpha(HighColor, 0.5f) : (Color?)null, false, false);
            var ir = new Rect(x + 8f, y + 6f, icon, icon);
            Widgets.DrawBoxSolid(ir, UiKit.WithAlpha(UiKit.Shade, 0.25f));
            GUI.color = reason == null ? UiKit.Ink : UiKit.WithAlpha(UiKit.Ink, 0.4f);
            if (t.Icon != null) GUI.DrawTexture(ir.ContractedBy(4f), t.Icon);
            GUI.color = reason == null ? UiKit.Ink : UiKit.Faint;
            Widgets.Label(new Rect(textX, y + 6f, textW, titleH), title);
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(textX, y + 6f + titleH, textW, purposeH), purpose);
            if (lineH > 0f)
            {
                GUI.color = reason != null ? HighColor : UiKit.Faint;
                Widgets.Label(new Rect(textX, y + 6f + titleH + purposeH + 2f, textW, lineH), line);
            }
            Text.Font = GameFont.Small;
            GUI.color = UiKit.Ink;
            float bx = x + w - ButtonsW - 6f;
            if (UiKit.ActButton(new Rect(bx, y + 6f, ButtonsW, 24f), "CC_Build_Plan".Translate(), reason)) Designator_PlanDefense.Begin(t, false);
            bool spot = s.chokes.Count > 0 || s.approach.IsValid || t.placeAt == "core";
            string spotWhyNot = reason ?? (spot ? null : "CC_Def_AtSpot_WhyNot".Translate().Resolve());
            if (UiKit.ActButton(new Rect(bx, y + 34f, ButtonsW, 24f), "CC_Def_AtSpot".Translate(), spotWhyNot)) Designator_PlanDefense.Begin(t, true);
            return y + h;
        }
    }
}
