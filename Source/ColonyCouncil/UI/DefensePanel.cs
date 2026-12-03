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
    /// how it's commonly done (each gap as a row with marks; the threats, peoples, fighters and buildings by the game's own
    /// pictures and the colonists' faces: UI/UiKitDefense.cs, docs/ui-review/defense.md). On the right, the defense lines, the advice (most urgent first, what's done marked), each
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

        /// <summary>A line of facts: its words (names in them links) and the game's picture of what it is about, or none (a dot).</summary>
        private struct Fact
        {
            public string text;
            public UiKitRegion.Picture pic;

            public Fact(string text, UiKitRegion.Picture pic = default)
            {
                this.text = text;
                this.pic = pic;
            }
        }

        /// <summary>A narrow place on the way in, as its row shows it (DefenseUi.GapRow).</summary>
        private struct GapLook
        {
            public string head, raids, word, tip;
            public int marks, state;
            public bool held;
        }

        /// <summary>The best shot or the best in close: their face, their weapon by its own icon, their skill.</summary>
        private struct Best
        {
            public Pawn p;
            public ThingDef weapon, stuff;
            public string caption, weaponTip, skill;
        }

        private class Model
        {
            public DefenseSurvey s;
            public List<DefenseAdviceItem> advice;
            public List<Fact> from = new List<Fact>(), fromAfter = new List<Fact>(), faceTop = new List<Fact>(), face = new List<Fact>(), fight = new List<Fact>(),
                fightAfter = new List<Fact>(), how = new List<Fact>();
            public List<GapLook> gaps = new List<GapLook>();
            /// <summary>The hostile peoples, each a chip with its icon in its colour and a link to its card.</summary>
            public List<Faction> hostile = new List<Faction>();
            public string hostileWord;
            /// <summary>Who fights: how many fight each way, the fighters with how each fights and their weapon, the best two.</summary>
            public int ranged, melee, unarmed;
            public List<Pawn> fighters = new List<Pawn>();
            public List<int> kinds = new List<int>();
            public List<string> fighterTips = new List<string>();
            public string[] fightTips = new string[3];
            public List<UiKitCouncilPeople.Share> shares = new List<UiKitCouncilPeople.Share>();
            public float sharesFor = -1f;
            public Best shot, close;
            /// <summary>What stands: the colony's own buildings of each kind as chips with their counts, walled in or not, the outer wall's thickness.</summary>
            public List<PlanningUi.Chip> stand = new List<PlanningUi.Chip>();
            public bool walled, showDouble;
            public string walledWord, walledTip, doubleLabel, doubleValue, doubleTip;
            public float doubleShare;
            public List<(DefenseTemplateDef t, string line, string reason, List<PlanningUi.Chip> pieces)> plans =
                new List<(DefenseTemplateDef, string, string, List<PlanningUi.Chip>)>();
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

            // Where they come from: the edges in sentences, then each narrow place as a row (where, how wide, how many raids
            // in ten pass it, held or not), its old sentence as the row's tooltip.
            if (r == null || r.unreachable) m.from.Add(new Fact("CC_Def_From_None".Translate()));
            else
            {
                var sides = Enumerable.Range(0, 4).Where(i => r.sideReach[i] > 0).Select(i => DefenseSurvey.FacingWord(i)).ToList();
                m.from.Add(new Fact(sides.Count == 4 ? "CC_Def_From_All".Translate().ToString()
                    : sides.Count == 1 ? "CC_Def_From_One".Translate(sides[0]).ToString()
                    : "CC_Def_From_Many".Translate(TextUtil.JoinAnd(sides)).ToString()));
                if (r.concentration >= 0.35f) m.from.Add(new Fact("CC_Def_From_Mostly".Translate(DefenseSurvey.Direction(DefenseMath.Compass(r.angle))).ToString()));
                if (r.enclosed) m.from.Add(new Fact("CC_Def_Enclosed".Translate()));
                else if (r.openings > 0) m.from.Add(new Fact("CC_Def_Openings".Translate(r.openings)));
                // Whose ways these are, and whether a shut door is on them: only where no open way is left (DefenseMath).
                if (r.BreakAll) m.from.Add(new Fact("CC_Def_Ways_Shut".Translate()));
                else if (r.TotalBreak > 0)
                {
                    var shutSides = Enumerable.Range(0, 4).Where(i => r.sideBreak[i] > 0).Select(i => DefenseSurvey.FacingWord(i)).ToList();
                    m.from.Add(new Fact("CC_Def_Ways_ShutSome".Translate(TextUtil.JoinAnd(shutSides)).Resolve()));
                }
                else if (s.doors > 0) m.from.Add(new Fact("CC_Def_Ways_Open".Translate()));
                for (int i = 0; i < s.chokes.Count && i < 3; i++)
                {
                    var c = s.chokes[i];
                    string where = DefenseAdvice.Where(s, c.cell), what = s.GapWords(c), wide = DefenseSurvey.Cells(c.c.width);
                    int marks = DefenseLooksMath.GapMarks(c.c.share);
                    string gap = "CC_Def_GapSummary".Translate(where, what, wide, marks).Resolve();
                    var holder = s.CoveringLine(c);
                    if (holder != null) gap += " " + "CC_Def_GapCovered".Translate(DefenseLineReview.NameOf(holder, s.map)).Resolve();
                    int state = DefenseLooksMath.GapState(holder != null, c.gated);
                    m.gaps.Add(new GapLook
                    {
                        head = "CC_UiDef_Gap_Head".Translate(where.Named("WHERE"), what.Named("WHAT"), wide.Named("WIDE")).Resolve(),
                        raids = "CC_UiDef_Gap_Raids".Translate(marks.Named("COUNT")).Resolve(),
                        word = (state == DefenseLooksMath.GapLine ? "CC_UiDef_Gap_Line" : state == DefenseLooksMath.GapGate ? "CC_UiDef_Gap_Gate" : "CC_UiDef_Gap_Open").Translate(),
                        tip = gap, marks = marks, state = state, held = c.Held
                    });
                }
                if (DefenseSurvey.Dirty(s.map)) m.fromAfter.Add(new Fact("CC_Def_SurveyDirty".Translate()));
                if (s.chokes.Count == 0) m.fromAfter.Add(new Fact("CC_Def_NoGaps".Translate()));
            }

            // What they face: the raids' size by the game's threat letter, the hostile peoples by their icons, each threat by
            // the game's own picture of it.
            m.faceTop.Add(new Fact("CC_Def_Face_Points".Translate(s.raidPoints.ToString("0")).Resolve(), DefenseUi.Threat("points")));
            if (s.hostiles.Count > 0)
            {
                m.hostile = s.hostiles.Where(f => f != null).GroupBy(f => f.Name).Select(g => g.First()).Take(5).ToList();
                m.hostileWord = "CC_UiDef_Hostile".Translate();
            }
            else m.face.Add(new Fact("CC_Def_Face_NoHostile".Translate()));
            if (s.canDrop) m.face.Add(new Fact("CC_Def_Face_Pods".Translate(), DefenseUi.Threat("pods")));
            if (s.canSiege) m.face.Add(new Fact("CC_Def_Face_Siege".Translate(), DefenseUi.Threat("siege")));
            if (s.canBreach) m.face.Add(new Fact("CC_Def_Face_Breach".Translate(), DefenseUi.Threat("breach")));
            if (s.mechanoids) m.face.Add(new Fact((s.mechsYet ? "CC_Def_Face_Mechs" : "CC_Def_Face_MechsLater").Translate(), DefenseUi.Threat("mechs")));
            if (s.mechClusters) m.face.Add(new Fact("CC_Def_Face_Cluster".Translate(), DefenseUi.Threat("mechs")));
            if (s.thickRoof >= 40) m.face.Add(new Fact("CC_Def_Face_Insects".Translate(s.thickRoof), DefenseUi.Threat("insects")));
            if (s.anomaly) m.face.Add(new Fact("CC_Def_Face_Anomaly".Translate(), DefenseUi.Threat("anomaly")));
            if (s.wastepacks > 0) m.face.Add(new Fact("CC_Def_Face_Waste".Translate(s.wastepacks), DefenseUi.Threat("waste")));

            // Who fights: the count, then one bar of how they fight, their faces, and the best shot and best in close by face,
            // weapon and skill (a link to their card each).
            m.fight.Add(new Fact("CC_Def_Fight_Count".Translate(s.fighters, s.ranged, s.melee).Resolve() + (s.unarmed > 0 ? " " + "CC_Def_Fight_Unarmed".Translate(s.unarmed).Resolve() : "")));
            m.ranged = s.ranged;
            m.melee = s.melee;
            m.unarmed = s.unarmed;
            m.fightTips[DefenseLooksMath.Ranged] = "CC_UiDef_Fight_Ranged".Translate(s.ranged.Named("COUNT")).Resolve();
            m.fightTips[DefenseLooksMath.Melee] = "CC_UiDef_Fight_Melee".Translate(s.melee.Named("COUNT")).Resolve();
            m.fightTips[DefenseLooksMath.Unarmed] = "CC_UiDef_Fight_Unarmed".Translate(s.unarmed.Named("COUNT")).Resolve();
            foreach (var p in s.fighterPawns)
            {
                if (p == null) continue;
                var weapon = p.equipment?.Primary;
                m.fighters.Add(p);
                m.kinds.Add(DefenseLooksMath.FightKind(weapon != null, weapon != null && weapon.def.IsRangedWeapon));
                m.fighterTips.Add(p.LabelShortCap + "\n" + (weapon != null ? weapon.LabelCapNoCount : "CC_UiDef_NoWeapon".Translate().ToString()) + "\n\n" + "CC_UI_OpenPage".Translate());
            }
            if (s.bestShooter != null) m.shot = BestOf(s.bestShooter, SkillDefOf.Shooting, "CC_UiDef_BestShot");
            if (s.bestMelee != null) m.close = BestOf(s.bestMelee, SkillDefOf.Melee, "CC_UiDef_BestClose");
            if (s.bestRange > 0f) m.fightAfter.Add(new Fact("CC_Def_Fight_Reach".Translate(s.bestRange.ToString("0")).Resolve()));

            // What stands already: the colony's own building of each kind (its commonest, in its material) with how many stand.
            foreach (var kind in DefenseLooksMath.StandKinds)
            {
                int n = StandCount(s, kind);
                if (n <= 0 && !DefenseLooksMath.ShowsNone(kind)) continue;
                var (def, stuff) = DefenseUi.Standing(s, kind);
                if (def == null) continue;
                string tip = (n > 0 ? GenLabel.ThingLabel(def, stuff).CapitalizeFirst() + "\n\n" : "") + StandTip(s, kind);
                var chip = new PlanningUi.Chip(def, n.ToString(), ("CC_UiDef_Stand_" + kind).Translate(), tip, stuff);
                chip.dim = n <= 0;
                m.stand.Add(chip);
            }
            m.walled = r != null && r.enclosed;
            m.walledWord = (m.walled ? "CC_UiDef_Walled" : "CC_UiDef_NotWalled").Translate();
            m.walledTip = (m.walled ? "CC_Def_Stand_Enclosed" : "CC_Def_Stand_Open").Translate();
            m.showDouble = s.outerWalls > 0;
            if (m.showDouble)
            {
                int pct = Mathf.RoundToInt(s.doubleWalls * 100f);
                m.doubleShare = s.doubleWalls;
                m.doubleLabel = "CC_UiDef_Double".Translate();
                m.doubleValue = pct + "%";
                m.doubleTip = "CC_Def_Stand_Double".Translate(pct).Resolve();
            }

            // How it's commonly done.
            bool low = Avail.IsPreIndustrial;
            if (r != null && !r.unreachable)
            {
                if (s.thickRoof >= 200) m.how.Add(new Fact("CC_Def_How_Mountain".Translate()));
                else if (s.chokes.Count > 0 && s.chokes[0].c.share >= 0.6f && !s.chokes[0].gated) m.how.Add(new Fact("CC_Def_How_Pass".Translate()));
                else if (r.openShare >= 0.5f) m.how.Add(new Fact("CC_Def_How_Open".Translate()));
            }
            for (int i = 0; i < 5; i++) m.how.Add(new Fact(((low ? "CC_Def_How_Low_" : "CC_Def_How_High_") + i).Translate()));

            // The plans: what each holds as chips (each piece by its own icon in its material, how many), the old line kept
            // as the words for a plan the colony can't build yet.
            foreach (var t in DefenseTemplateDef.All)
            {
                var pieces = t.ResolveCached(s.map, out string reason);
                string line = reason ?? (pieces.Count == 0 ? "" : "CC_Build_Contains".Translate(string.Join(", ",
                    pieces.GroupBy(p => p.def).Select(g => g.Count() > 1 ? g.Count() + "× " + g.Key.label : g.Key.label))).Resolve());
                var chips = new List<PlanningUi.Chip>();
                if (reason == null)
                    foreach (var g in pieces.GroupBy(p => p.def))
                    {
                        int n = g.Count();
                        var stuff = g.First().stuff;
                        chips.Add(new PlanningUi.Chip(g.Key, g.Key.LabelCap, n > 1 ? "×" + n : null, GenLabel.ThingLabel(g.Key, stuff).CapitalizeFirst(), stuff));
                    }
                m.plans.Add((t, line, reason, chips));
            }
            // The marshal of the colony whose home this is.
            if (ColonyCouncilMod.Settings.offices) m.marshal = OfficeTracker.For(s.map)?.HolderOf(Interplay.Marshal);
            if (m.marshal != null) m.marshalLine = PaneLinks.Mark(OfficeNames.Key("CC_Def_Marshal", m.marshal.Named("PAWN")), m.marshal);
            return m;
        }

        /// <summary>The best shot or best in close as a row's model: their weapon (its own icon in its material) and their skill's level.</summary>
        private static Best BestOf(Pawn p, SkillDef skill, string captionKey)
        {
            var weapon = p.equipment?.Primary;
            return new Best
            {
                p = p,
                weapon = weapon?.def,
                stuff = weapon?.Stuff,
                caption = captionKey.Translate(),
                weaponTip = weapon?.LabelCapNoCount,
                skill = skill.label + " " + (p.skills?.GetSkill(skill)?.Level ?? 0)
            };
        }

        /// <summary>How many of a kind of standing defence the survey counted.</summary>
        private static int StandCount(DefenseSurvey s, string kind)
        {
            switch (kind)
            {
                case DefenseLooksMath.Wall: return s.walls;
                case DefenseLooksMath.Door: return s.doors;
                case DefenseLooksMath.Turret: return s.autoTurrets + s.mannedTurrets;
                case DefenseLooksMath.Cover: return s.cover;
                case DefenseLooksMath.Trap: return s.traps;
                case DefenseLooksMath.Embrasure: return s.embrasures;
                default: return s.mortars;
            }
        }

        /// <summary>A standing defence chip's tooltip: the page's old sentence for it.</summary>
        private static string StandTip(DefenseSurvey s, string kind)
        {
            switch (kind)
            {
                case DefenseLooksMath.Wall:
                case DefenseLooksMath.Door: return "CC_Def_Stand_Walls".Translate(s.walls, s.doors).Resolve();
                case DefenseLooksMath.Turret: return "CC_Def_Stand_Turrets".Translate(s.autoTurrets + s.mannedTurrets).Resolve();
                case DefenseLooksMath.Cover:
                case DefenseLooksMath.Trap: return "CC_Def_Stand_Cover".Translate(s.cover, s.traps).Resolve();
                case DefenseLooksMath.Embrasure: return "CC_Def_Stand_Embrasures".Translate(s.embrasures).Resolve();
                default: return "CC_Def_Stand_Mortars".Translate(s.mortars).Resolve();
            }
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
            y = From(m, x, y, w) + SectionGap;
            y = Face(m, x, y, w) + SectionGap;
            // The enemies on the land now, by group, each with its bounty's act (Services/BountyPanels.cs).
            y = BountyPanels.DefenseSection(x, y, w, s.map) + SectionGap;
            // Guards, escorts and bounties: hired on the council window's Hired help, a click away from here.
            y = HiredCard(x, y, w, s.map) + SectionGap;
            y = Fight(m, x, y, w) + SectionGap;
            y = Stand(m, x, y, w) + SectionGap;
            y = Facts(x, y, w, "CC_Def_Card_How".Translate(), "how", m.how);
            return y + 8f;
        }

        /// <summary>Where they come from: the edges in sentences, each narrow place as a row with its marks and its state.</summary>
        private static float From(Model m, float x, float y, float w)
        {
            y += UiKit.SectionHeading(x, y, w, "CC_Def_Card_From".Translate(), -1, folds, "from", out bool open);
            if (!open) return y;
            y = FactLines(x, y, w, m.from);
            foreach (var g in m.gaps) y += DefenseUi.GapRow(x, y + 1f, w, g.head, g.marks, g.raids, g.word, DefenseUi.GapColor(g.state, g.held), g.tip) + 5f;
            return FactLines(x, y, w, m.fromAfter);
        }

        /// <summary>What you face: the raids' size, the hostile peoples as chips (each a link to its card), each threat by its picture.</summary>
        private static float Face(Model m, float x, float y, float w)
        {
            y += UiKit.SectionHeading(x, y, w, "CC_Def_Card_Face".Translate(), -1, folds, "face", out bool open);
            if (!open) return y;
            y = FactLines(x, y, w, m.faceTop);
            if (m.hostile.Count > 0)
            {
                const float indent = 22f, chipH = 22f;
                UiKit.LabelFit(new Rect(x + indent, y, w - indent, 18f), m.hostileWord, UiKit.Faint, GameFont.Tiny);
                y += 18f;
                float cx = x + indent, max = w - indent;
                foreach (var f in m.hostile)
                {
                    float fw = UiKit.FactionChipWidth(f, chipH, max);
                    if (cx > x + indent && cx + fw > x + w)
                    {
                        cx = x + indent;
                        y += chipH + 4f;
                    }
                    cx += UiKit.FactionChip(cx, y, f, chipH, max, true) + 6f;
                }
                y += chipH + 6f;
            }
            return FactLines(x, y, w, m.face);
        }

        /// <summary>
        /// Who fights: the count, one bar of ranged, melee and no weapon, the fighters' faces ringed by how they fight, the
        /// best shot and the best in close by face, weapon and skill, and the longest reach.
        /// </summary>
        private static float Fight(Model m, float x, float y, float w)
        {
            y += UiKit.SectionHeading(x, y, w, "CC_Def_Card_Fight".Translate(), -1, folds, "fight", out bool open);
            if (!open) return y;
            y = FactLines(x, y, w, m.fight);
            if (m.fighters.Count > 0)
            {
                if (m.sharesFor != w)
                {
                    // The bar's parts, made again only when the column's width changes.
                    m.shares.Clear();
                    var widths = DefenseLooksMath.FightWidths(m.ranged, m.melee, m.unarmed, w - 2f);
                    for (int k = 0; k < 3; k++)
                        if (widths[k] > 0f)
                            m.shares.Add(new UiKitCouncilPeople.Share { width = widths[k], color = DefenseUi.FightColor(k), icon = DefenseUi.FightIcon(k), tip = m.fightTips[k] });
                    m.sharesFor = w;
                }
                UiKitCouncilPeople.ShareBar(new Rect(x, y + 2f, w, 18f), m.shares);
                y += 26f;
                y += DefenseUi.FighterFaces(x, y, w, m.fighters, m.kinds, m.fighterTips) + 8f;
            }
            if (m.shot.p != null) y += BestRow(x, y, w, m.shot, DefenseUi.FightColor(DefenseLooksMath.Ranged));
            if (m.close.p != null) y += BestRow(x, y, w, m.close, DefenseUi.FightColor(DefenseLooksMath.Melee));
            return FactLines(x, y, w, m.fightAfter);
        }

        /// <summary>The best shot or the best in close: the caption, their face and name (a link), their weapon by its own icon, their skill.</summary>
        private static float BestRow(float x, float y, float w, Best b, Color ring)
        {
            const float h = 24f, captionW = 78f, icon = 22f;
            UiKit.LabelFit(new Rect(x, y, captionW, h), b.caption, UiKit.Faint, GameFont.Tiny);
            float cx = x + captionW + 2f;
            float skillW = UiKit.KeptWidth(b.skill, GameFont.Tiny) + 4f;
            float chipMax = Mathf.Max(h + 30f, x + w - cx - icon - skillW - 10f);
            cx += UiKit.PawnChip(cx, y, b.p, h - 2f, true, chipMax, ring, null, true, true) + 6f;
            if (b.weapon != null)
            {
                var ir = new Rect(cx, y + 1f, icon, icon);
                if (PlanningUi.DefIcon(ir, b.weapon, b.stuff))
                {
                    if (!b.weaponTip.NullOrEmpty()) TooltipHandler.TipRegion(ir, b.weaponTip);
                    cx += icon + 4f;
                }
            }
            UiKit.LabelFit(new Rect(cx, y, Mathf.Max(0f, x + w - cx), h), b.skill, UiKit.Faint, GameFont.Tiny);
            return h + 4f;
        }

        /// <summary>What stands already: the colony's own buildings of each kind as chips with their counts, walled in or not, the outer wall as a meter.</summary>
        private static float Stand(Model m, float x, float y, float w)
        {
            y += UiKit.SectionHeading(x, y, w, "CC_Def_Card_Stand".Translate(), -1, folds, "stand", out bool open);
            if (!open) return y;
            y += PlanningUi.Chips(x, y, w, m.stand, w) + 6f;
            UiKit.Pill(x, y, m.walledWord, m.walled ? UiKit.Good : UiKit.Soon, null, m.walledTip);
            y += UiKit.PillHeight + 6f;
            if (m.showDouble)
            {
                int tone = DefenseLooksMath.WallTone(m.doubleShare);
                var color = tone == DefenseLooksMath.ToneHolds ? UiKit.Good : tone == DefenseLooksMath.ToneClose ? UiKit.Soon : UiKit.Danger;
                UiKit.Meter(new Rect(x, y, w, UiKit.MeterHeight), m.doubleShare, color, m.doubleLabel, m.doubleValue, null, m.doubleTip);
                y += UiKit.MeterHeight + 2f;
            }
            return y;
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
        private static float Facts(float x, float y, float w, string title, string key, List<Fact> lines)
        {
            y += UiKit.SectionHeading(x, y, w, title, -1, folds, key, out bool open);
            if (!open) return y;
            return FactLines(x, y, w, lines);
        }

        /// <summary>
        /// Lines of facts: each with the game's picture of what it is about before it (a small dot where it has none), the
        /// words lined up after the pictures, the names in them links. Returns the y under them.
        /// </summary>
        private static float FactLines(float x, float y, float w, List<Fact> lines)
        {
            if (lines == null || lines.Count == 0) return y;
            bool pics = false;
            foreach (var l in lines)
                if (l.pic.Has)
                {
                    pics = true;
                    break;
                }
            const float pic = 16f;
            float indent = pics ? pic + 6f : 12f;
            float textW = w - indent;
            foreach (var l in lines)
            {
                float lh = Measure(l.text, textW, GameFont.Tiny);
                if (l.pic.Has) UiKitRegion.Draw(new Rect(x, y, pic, pic), l.pic);
                else Widgets.DrawBoxSolid(new Rect(x + (pics ? pic / 2f - 1.5f : 3f), y + 6f, 3f, 3f), UiKit.HeaderColor);
                LinkText.Draw(new Rect(x + indent, y, textW, lh), l.text, UiKit.Ink, GameFont.Tiny);
                y += Mathf.Max(lh, l.pic.Has ? pic : 0f) + 3f;
            }
            Text.Font = GameFont.Small;
            return y;
        }

        // ---------------- Guards, escorts and bounties ----------------

        private static string hiredTitle, hiredNone, hiredOpen, hiredOpenTip;
        private static readonly string[] hiredKindTips = new string[3];
        private static readonly HiredWork[] HiredKinds = { HiredWork.Guards, HiredWork.Escort, HiredWork.Bounty };
        private static readonly int[] hiredLive = new int[3];
        private static int hiredLiveFor = -1;
        private static string hiredLiveWord;

        /// <summary>
        /// Guards, escorts and bounties: hired on the council window's Hired help since it left this window (the player,
        /// 3 December 2026: "the hired help doesn't make sense under the defense menu, since it doesn't just include defensive
        /// options"), so a small card here under the enemies on the land: the board's icon and the three kinds by theirs, each
        /// lit while one is under way at this home, how many, and a button that opens Hired help. Returns the y under it.
        /// </summary>
        private static float HiredCard(float x, float y, float w, Map map)
        {
            const float h = 58f, icon = 16f;
            var card = new Rect(x, y, w, h);
            UiKit.Card(card, null, false, false);
            hiredTitle ??= "CC_DefHired_Title".Translate().Resolve();
            hiredNone ??= "CC_DefHired_None".Translate().Resolve();
            hiredOpen ??= "CC_DefHired_Open".Translate().Resolve();
            hiredOpenTip ??= "CC_DefHired_OpenTip".Translate().Resolve();
            UiKit.Icon(new Rect(x + 10f, y + 8f, 20f, 20f), HiredUi.BoardIcon, UiKit.Gold);
            UiKit.LabelFit(new Rect(x + 38f, y + 6f, w - 46f, 24f), hiredTitle, UiKit.Ink);
            // What is under way at this home, of the three.
            int all = 0;
            for (int k = 0; k < 3; k++) hiredLive[k] = 0;
            var book = ServiceBook.Instance;
            if (book != null)
                foreach (var c in book.contracts)
                {
                    if (c == null || !c.Live || c.home != map) continue;
                    int at = System.Array.IndexOf(HiredKinds, c.kind);
                    if (at < 0) continue;
                    hiredLive[at]++;
                    all++;
                }
            float bw = UiKit.ActButtonWidth(hiredOpen);
            var button = new Rect(card.xMax - bw - 8f, y + 29f, bw, 24f);
            float cx = x + 38f;
            for (int k = 0; k < 3; k++)
            {
                var r = new Rect(cx, y + 33f, icon, icon);
                UiKit.Icon(r, HiredUi.KindIcon(HiredKinds[k]), hiredLive[k] > 0 ? UiKit.Good : UiKit.WithAlpha(UiKit.Faint, 0.6f));
                hiredKindTips[k] ??= ("CC_Hire_Ask_" + HiredKinds[k]).Translate().Resolve();
                TooltipHandler.TipRegion(r, hiredKindTips[k]);
                cx += icon + 5f;
            }
            if (all > 0 && hiredLiveFor != all)
            {
                hiredLiveFor = all;
                hiredLiveWord = "CC_DefHired_Live".Translate(all.Named("COUNT")).Resolve();
            }
            UiKit.LabelFit(new Rect(cx + 4f, y + 30f, Mathf.Max(0f, button.x - cx - 10f), 22f), all > 0 ? hiredLiveWord : hiredNone, all > 0 ? UiKit.Good : UiKit.Faint,
                GameFont.Tiny);
            if (UiKit.ActButton(button, hiredOpen, null, hiredOpenTip))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Pages.Open("Hired");
            }
            return y + h;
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
                foreach (var (t, line, reason, pieces) in m.plans)
                    y = PlanCard(t, line, reason, pieces, s, x, y, w) + 8f;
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

        /// <summary>
        /// A defense plan as a row: its picture, name, size and purpose, what it holds as chips (each piece by its own icon in
        /// its material, how many), and its acts, greyed with why when it can't be built yet (its reason in the chips' place).
        /// </summary>
        private static float PlanCard(DefenseTemplateDef t, string line, string reason, List<PlanningUi.Chip> pieces, DefenseSurvey s, float x, float y, float w)
        {
            const float icon = 44f;
            float textX = x + icon + 18f;
            float textW = Mathf.Max(80f, w - icon - 18f - ButtonsW - 8f);
            var g = t.GridFor(s?.map, DefensePlanConfig.For(t));
            string title = t.LabelCapNow + "  (" + g.W + "×" + g.H + ")";
            string purpose = t.purpose ?? t.description ?? "";
            float titleH = Measure(title, textW, GameFont.Small);
            float purposeH = Measure(purpose, textW, GameFont.Tiny);
            bool chips = pieces != null && pieces.Count > 0;
            float lineH = chips ? PlanningUi.ChipsHeight(pieces, textW, textW) + 4f : line.NullOrEmpty() ? 0f : Measure(line, textW, GameFont.Tiny);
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
            if (chips)
            {
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                PlanningUi.Chips(textX, y + 6f + titleH + purposeH + 4f, textW, pieces, textW);
                Text.Font = GameFont.Tiny;
            }
            else if (lineH > 0f)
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
