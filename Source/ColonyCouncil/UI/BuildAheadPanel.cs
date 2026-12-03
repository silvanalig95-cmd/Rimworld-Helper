using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The top of the Plan page: building ahead (Building/BuildAhead.cs). The rooms the colony needs against what is built
    /// and planned (beds, cold store places, seats, hospital beds, workshop bench places, store places), each by the game's
    /// own icon with a bar of what stands and is planned against the need and how it stands as a pill; the rooms being built
    /// with their stages as steps and the materials the stage at hand still needs as chips; the next one or two rooms to
    /// build and every other step (a stage to build first, a stockpile by a site, what holds a room up, a blueprint where a
    /// room was to grow), each with its numbers and Do it / Show / Not this, then the steps done lately with Undo and
    /// whether each worked. The cards are the Making page's (UI/AheadPanel.cs).
    /// </summary>
    public static class BuildAheadPanel
    {
        private static readonly Folds folds = new Folds("aside");
        private const float Pad = 8f;

        // The bar between the room and its numbers has no heading of its own, only its tooltip (null here).
        private static readonly string[] Columns = { "CC_Build_Col_Room", null, "CC_Build_Col_Need", "CC_Build_Col_Built", "CC_Build_Col_Planned", "CC_Build_Col_State" };

        /// <summary>Draws the section; returns its height.</summary>
        public static float Draw(float x, float y, float width, Map map)
        {
            if (map == null || !map.IsPlayerHome) return 0f;
            float top = y;
            var view = BuildAhead.For(map);
            var n = view.needs;
            if (n?.food == null) return 0f;
            var input = n.input;
            y += UiKit.SectionTitle(x, y, width, "CC_Build_Section".Translate(), Icons.Plan);
            TooltipHandler.TipRegion(new Rect(x, y - UiKit.SectionHeight, width, 24f), "CC_Build_SectionTip".Translate());
            string builders = input.builders == 0
                ? "CC_Build_BuildersNone".Translate().Resolve()
                : "CC_Build_Builders".Translate(input.builders.Named("BUILDERS"), Mathf.RoundToInt(input.builderHoursADay).Named("ADAY"), Mathf.RoundToInt(input.queuedHours).Named("QUEUED")).Resolve();
            y += UiKit.Paragraph(x + Pad, y, width - 2 * Pad, "CC_Build_Intro".Translate(Ahead.Who(n.food)).Resolve() + " " + builders, UiKit.Faint, GameFont.Tiny) + 6f;

            y += Rows(x, y, width, n) + 6f;
            y += Projects(x, y, width, n) + 4f;
            if (!view.heldBack.NullOrEmpty()) y += UiKit.Paragraph(x + Pad, y, width - 2 * Pad, view.heldBack, UiKit.Soon, GameFont.Tiny) + 6f;

            var open = BuildAhead.Open(map);
            if (open.Count == 0)
            {
                UiKit.EmptyLine(new Rect(x, y, width, UiKit.RowDense + 4f), "CC_Build_None".Translate());
                y += UiKit.RowDense + 10f;
            }
            foreach (var s in open) y += AheadPanel.DrawStep(s, x, y, width) + 4f;

            y += AheadPanel.Done(x, y + 4f, width, map, BuildAhead.Source) + 4f;
            y += AheadPanel.Aside(x, y, width, BuildAhead.Source, folds) + 8f;
            return y - top;
        }

        private static Color StateColor(GrowthRow r) =>
            r.Short > 0 ? r.level >= 3 ? UiKit.Sour : UiKit.Soon : r.SoonShort > 0 ? UiKit.Gold : UiKit.Warm;

        /// <summary>
        /// The rooms the colony needs as rows: each kind by the game's own icon (a bed, a cooler, a chair, a hospital bed, a
        /// bench, a shelf), what is built and planned against the need as one bar, the numbers right-aligned, and how it
        /// stands as a pill in its colour.
        /// </summary>
        private static float Rows(float x, float y, float width, GrowthNeeds n)
        {
            var rows = n.plan.rows.Where(r => r.need > 0 || r.built > 0 || r.planned > 0).ToList();
            if (rows.Count == 0) return 0f;
            float[] share = { 0.25f, 0.17f, 0.1f, 0.09f, 0.09f, 0.3f };
            float inner = width - 2 * Pad;
            float Col(int i) => x + Pad + share.Take(i).Sum() * inner;
            float top = y;
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            for (int i = 0; i < Columns.Length; i++)
            {
                // The number columns (need, built, planned) right-aligned, as their numbers are.
                bool num = i >= 2 && i <= 4;
                var r = new Rect(Col(i), y, share[i] * inner - (num ? 10f : 4f), 18f);
                Text.Anchor = num ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                if (Columns[i] != null) Widgets.Label(r, Columns[i].Translate());
                TooltipHandler.TipRegion(r, Columns[i] != null ? (Columns[i] + "Tip").Translate() : "CC_UiPlan_Build_BarTip".Translate());
            }
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = UiKit.Ink;
            y += 18f;
            int index = 0;
            foreach (var row in rows)
            {
                var line = new Rect(x, y, width, 22f);
                UiKit.Zebra(line, index++);
                if (Mouse.IsOver(line)) Widgets.DrawHighlight(line);
                const TextAnchor num = TextAnchor.MiddleRight;
                var color = StateColor(row);
                PlanningUi.DefIcon(new Rect(Col(0), y + 2f, 18f, 18f), PlanningUi.RoomKindIcon(row.kind), null, Icons.Rooms);
                UiKit.LabelFit(new Rect(Col(0) + 22f, y, share[0] * inner - 26f, 22f), ("CC_Build_Row_" + row.kind).Translate().Resolve(), UiKit.Ink);
                PlanningUi.StockBar(new Rect(Col(1), y + 8f, share[1] * inner - 12f, 7f), row.built, row.planned, row.need, row.soon, color);
                string need = row.soon > row.need ? "CC_Build_NeedSoon".Translate(row.need, row.soon).Resolve() : row.need.ToString();
                UiKit.LabelFit(new Rect(Col(2), y, share[2] * inner - 10f, 22f), need, UiKit.Ink, GameFont.Tiny, num);
                UiKit.LabelFit(new Rect(Col(3), y, share[3] * inner - 10f, 22f), row.built.ToString(), UiKit.Faint, GameFont.Tiny, num);
                UiKit.LabelFit(new Rect(Col(4), y, share[4] * inner - 10f, 22f), row.planned > 0 ? row.planned.ToString() : "-", UiKit.Faint, GameFont.Tiny, num);
                UiKit.Pill(Col(5), y + 2f, BuildAhead.RowState(row), color, null, null, share[5] * inner - 4f);
                TooltipHandler.TipRegion(line, BuildAhead.RowReason(row, n));
                y += 22f;
            }
            Text.Font = GameFont.Small;
            return y - top;
        }

        private static string[] stageWords;

        /// <summary>The stages' short words for the steps, translated once.</summary>
        private static string[] StageWords()
        {
            if (stageWords != null) return stageWords;
            stageWords = new string[GrowthMath.Finished];
            for (int i = 0; i < GrowthMath.Finished; i++) stageWords[i] = ("CC_UiPlan_Stage_" + GrowthMath.Stages[i]).Translate().Resolve();
            return stageWords;
        }

        /// <summary>
        /// The rooms being built, each as its icon and name with its stages as steps (the one at hand lit), what is left in
        /// faint ink, and the materials its stage still needs as chips against what the colony has; then how many rooms
        /// keep a side free to grow into.
        /// </summary>
        private static float Projects(float x, float y, float width, GrowthNeeds n)
        {
            float top = y;
            var building = n.projects.Where(s => !s.project.Done && s.AnythingLeft).ToList();
            foreach (var st in building)
            {
                float rowTop = y;
                var p = st.project;
                float nameW = Mathf.Min(220f, (width - 2 * Pad) * 0.3f);
                var icon = p.template?.Icon;
                if (icon != null) GUI.DrawTexture(new Rect(x + Pad, y + 2f, 18f, 18f), icon);
                else UiKit.Icon(new Rect(x + Pad, y + 2f, 18f, 18f), Icons.Rooms, UiKit.Faint);
                UiKit.LabelFit(new Rect(x + Pad + 22f, y, nameW - 22f, 22f), p.Label.CapitalizeFirst(), UiKit.Ink);
                float sx = x + Pad + nameW + 6f;
                UiKit.StepsLine(new Rect(sx, y, Mathf.Max(0f, x + width - Pad - sx), 22f), StageWords(), Mathf.Clamp(st.stage, 0, GrowthMath.Finished - 1));
                y += 22f;
                string left = "CC_UiPlan_Project_Left".Translate(st.PiecesLeft.Named("LEFT"), Hours(st.Hours).Named("HOURS")).Resolve();
                if (p.KeepsSide) left += " " + "CC_Build_Project_Keeps".Translate(("CC_Build_Side_" + p.growSide).Translate().Resolve()).Resolve();
                y += UiKit.Paragraph(x + Pad + 22f, y, width - 2 * Pad - 22f, left, UiKit.Faint, GameFont.Tiny) + 2f;
                var chips = MaterialChips(st, p.map);
                if (chips.Count > 0) y += PlanningUi.Chips(x + Pad + 22f, y, width - 2 * Pad - 22f, chips, 220f) + 4f;
                var rect = new Rect(x, rowTop, width, y - rowTop);
                var state = st;
                TooltipHandler.TipRegion(rect, () => ProjectTip(state), p.id ^ 0x2B41);
                if (Mouse.IsOver(rect) && p.map == Find.CurrentMap)
                {
                    MapHighlights.Cells("build-project:" + p.id, p.map, p.Rect.ClipInsideMap(p.map).EdgeCells, UiKit.Info, p.Label);
                    if (p.KeepsSide)
                        MapHighlights.Cells("build-grow:" + p.id, p.map, p.StripRect.ClipInsideMap(p.map).Cells, UiKit.Faint, "CC_Build_KeptLabel".Translate(p.Label).Resolve());
                }
                y += 4f;
            }
            int keeping = n.projects.Count(s => s.project.KeepsSide);
            if (keeping > 0) y += UiKit.Paragraph(x + Pad, y, width - 2 * Pad, "CC_Build_Kept".Translate(keeping).Resolve(), UiKit.Faint, GameFont.Tiny) + 2f;
            return y - top;
        }

        private static string Hours(float h) => h < 10f ? h.ToString("0.#") : Mathf.RoundToInt(h).ToString();

        /// <summary>A room being built in a sentence, then what each stage has left.</summary>
        private static string ProjectTip(ProjectState st)
        {
            var tip = new List<string> { BuildAhead.ProjectLine(st), "" };
            for (int i = 0; i < GrowthMath.Finished; i++)
                tip.Add("CC_Build_Project_TipStage".Translate(("CC_Build_Stage_" + GrowthMath.Stages[i]).Translate().Resolve().CapitalizeFirst().Named("STAGE"), st.left[i].Named("LEFT")).Resolve());
            return string.Join("\n", tip);
        }

        // A room's material chips, kept a second (what the stores hold changes slowly; the page is drawn every frame).
        private static readonly Dictionary<ProjectState, (float at, List<PlanningUi.Chip> chips)> chipsKept = new Dictionary<ProjectState, (float, List<PlanningUi.Chip>)>();

        /// <summary>The materials a room's stage at hand still needs (else the whole room's), each by its own icon against what the colony has; six at most.</summary>
        private static List<PlanningUi.Chip> MaterialChips(ProjectState st, Map map)
        {
            float now = Time.realtimeSinceStartup;
            if (chipsKept.TryGetValue(st, out var kept) && now - kept.at < 1f && now >= kept.at) return kept.chips;
            if (chipsKept.Count > 40) chipsKept.Clear();
            var chips = new List<PlanningUi.Chip>();
            var needs = st.stageNeeds != null && st.stageNeeds.Count > 0 ? st.stageNeeds : st.needs;
            if (needs != null && map != null)
                foreach (var kv in needs.OrderByDescending(k => k.Value))
                {
                    if (kv.Key == null || kv.Value <= 0) continue;
                    int have = MaterialCounts.Have(map, kv.Key);
                    chips.Add(PlanningUi.Count(kv.Key, have, kv.Value,
                        "CC_UiPlan_MaterialTip".Translate(kv.Key.LabelCap.Named("THING"), kv.Value.Named("NEED"), have.Named("HAVE")).Resolve()));
                    if (chips.Count >= 6) break;
                }
            chipsKept[st] = (now, chips);
            return chips;
        }
    }
}
