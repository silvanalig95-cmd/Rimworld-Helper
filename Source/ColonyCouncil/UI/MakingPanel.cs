using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// Planning → Making: planning ahead at the top (UI/AheadPanel.cs), then what the colony could make
    /// (Building/Making.cs). What could be made now from what's in
    /// stock with no bill for it, bench by bench, each with a bill ready to set up; harvests and finds no bench here
    /// puts to its own use, and what would; benches standing without bills.
    /// </summary>
    public static class MakingPanel
    {
        private static Vector2 scroll;
        private static float height = 600f;
        private static List<(string key, bool on, List<string> texts)> preview = new List<(string, bool, List<string>)>();
        private static int previewFrame = -999, previewVersion = -1;
        private static Map previewMap;
        private static List<(string key, bool on, List<Suggestion> steps)> byHand = new List<(string, bool, List<Suggestion>)>();
        private static readonly Folds autoFolds = new Folds("aside");

        private const float ButtonsW = 160f;

        public static void Draw(Rect rect, Map map)
        {
            if (map == null || !map.IsPlayerHome)
            {
                UiKit.EmptyState(rect, Icons.Colony, "CC_NoHomeMap".Translate());
                return;
            }
            var r = Making.For(map);
            string stat = r.could.Count > 0 ? "CC_Making_Stat".Translate(r.could.Count).Resolve() : null;
            float top = UiKit.PageHeader(rect, Icons.Making, "CC_Making_Header".Translate(), "CC_Making_Sub".Translate(), stat, UiKit.Gold, 170f, "CC_Making_HeaderTip".Translate());
            if (UiKit.ActButton(new Rect(rect.xMax - 160f, rect.y + 6f, 160f, UiKit.RowStandard), "CC_Base_LookAgain".Translate(), null))
            {
                Making.For(map, true);
                Ahead.For(map, true);
            }

            var outRect = new Rect(rect.x, rect.y + top, rect.width, rect.height - top);
            var view = new Rect(0f, 0f, outRect.width - 18f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float y = 0f;

            // Planning ahead: the stocks, the fields and what to do about them, at the top (UI/AheadPanel.cs).
            y += AheadPanel.Draw(0f, y, view.width, map) + 6f;

            y += UiKit.SectionTitle(0f, y, view.width, "CC_Making_Could".Translate(), r.could.Count) + 4f;
            if (r.could.Count == 0) y += Empty(y, view.width, "CC_Making_CouldNone".Translate());
            ThingDef lastBench = null;
            foreach (var o in r.could)
            {
                if (o.benchDef != lastBench)
                {
                    lastBench = o.benchDef;
                    // The bench by its own picture (in its material's colour), its name after it.
                    float bx = PlanningUi.DefIcon(new Rect(8f, y + 5f, 20f, 20f), o.benchDef, o.bench?.Stuff) ? 34f : 8f;
                    Text.Font = GameFont.Small;
                    GUI.color = UiKit.Faint;
                    Widgets.Label(new Rect(bx, y + 4f, view.width - 8f - bx, 22f), o.benchDef.LabelCap);
                    GUI.color = UiKit.Ink;
                    y += 28f;
                }
                y += DrawOption(o, r, 0f, y, view.width) + 4f;
            }
            y += UiKit.SectionGap - 4f;

            // The chains followed to the end: what the building and the bills wait on, link by link, and the bills that can't go on.
            if (r.chains.Count > 0 || r.starved.Count > 0)
            {
                y += UiKit.SectionTitle(0f, y, view.width, "CC_Making_Chains".Translate(), r.chains.Count + r.starved.Count) + 4f;
                // Where the rates come from: the colony's record of the last days, or the estimate until it covers a day.
                string from = r.measured ? "CC_Making_Chain_Record".Translate(r.measuredDays.ToString("0.#")).Resolve()
                    : ColonyUse.Recording ? "CC_Making_Chain_RecordSoon".Translate().Resolve() : "CC_Making_Chain_RecordOff".Translate().Resolve();
                y += UiKit.Paragraph(8f, y, view.width - 16f, from, UiKit.Faint, GameFont.Tiny) + 6f;
                foreach (var root in r.chains)
                {
                    foreach (var node in root.All()) y += DrawLink(node, root, r, 0f, y, view.width, map) + 3f;
                    y += 6f;
                }
                foreach (var sb in r.starved) y += DrawStarved(sb, 0f, y, view.width) + 4f;
                y += UiKit.SectionGap - 4f;
            }

            y += UiKit.SectionTitle(0f, y, view.width, "CC_Making_Unused".Translate(), r.unused.Count) + 4f;
            if (r.unused.Count == 0) y += Empty(y, view.width, "CC_Making_UnusedNone".Translate());
            foreach (var u in r.unused) y += DrawUnused(u, 0f, y, view.width, map) + 4f;
            y += UiKit.SectionGap - 4f;

            if (r.idle.Count > 0)
            {
                // The benches standing without bills by their own pictures, as chips, and what that means under them.
                y += UiKit.SectionTitle(0f, y, view.width, "CC_Making_Idle".Translate(r.idle.Count)) + 4f;
                var idle = IdleChips(r);
                y += PlanningUi.Chips(8f, y, view.width - 16f, idle, 240f) + 4f;
                y += UiKit.Paragraph(8f, y, view.width - 16f, "CC_UiPlan_IdleNote".Translate(), UiKit.Faint, GameFont.Tiny) + 8f;
            }

            // The automations: what each would do now, and the last things done, undone at a click (Building/Automations.cs).
            var auto = CouncilGameComponent.Instance?.automations;
            if (auto != null)
            {
                y += UiKit.SectionTitle(0f, y, view.width, "CC_Auto_Section".Translate()) + 4f;
                TooltipHandler.TipRegion(new Rect(0f, y - 28f, view.width, 24f), "CC_Auto_SectionTipWhatsOn".Translate());
                int version = SuggestTracker.Instance?.Version ?? 0;
                if (Time.frameCount - previewFrame > 120 || previewMap != map || version != previewVersion)
                {
                    preview = auto.Preview(map);
                    byHand = auto.HandSteps(map);
                    previewFrame = Time.frameCount;
                    previewMap = map;
                    previewVersion = version;
                }
                // Each automation: whether it is on, and what it would do now as steps to do by hand (the same doing, kept
                // with Undo and checked later; "Not this" sets it aside for the automation too).
                foreach (var (key, on, texts) in preview)
                {
                    string label = ("CC_Settings_" + char.ToUpperInvariant(key[0]) + key.Substring(1)).Translate();
                    string state = (on ? "CC_Check_Auto_On" : "CC_Check_Auto_Off").Translate();
                    var steps = byHand.FirstOrDefault(h => h.key == key).steps ?? new List<Suggestion>();
                    // Lines with nothing to do by hand (the day's budget spent) still say so.
                    var said = texts.Where(t => !steps.Any(s => s.title == t)).Take(2).ToList();
                    string body = steps.Count == 0 && said.Count == 0 ? "CC_Auto_WouldNothing".Translate().Resolve() : string.Join(" ", said);
                    // Whether it is on as a pill before its name, rather than a word in brackets.
                    float pw = UiKit.Pill(8f, y + 2f, state.CapitalizeFirst(), on ? UiKit.Good : UiKit.Faint, null, null, 90f);
                    float ax = 8f + pw + 6f;
                    y += Mathf.Max(UiKit.PillHeight + 4f, UiKit.Paragraph(ax, y, view.width - 8f - ax, label + (body.NullOrEmpty() ? "" : ": " + body), on ? UiKit.Ink : UiKit.Faint)) + 4f;
                    foreach (var s in steps)
                    {
                        if (SuggestTracker.Instance != null && !SuggestTracker.Instance.Offered(s.key, s.map)) continue;
                        y += AheadPanel.DrawStep(s, 8f, y, view.width - 8f) + 4f;
                    }
                }
                y += AheadPanel.Done(0f, y + 4f, view.width, map, AutomationTracker.AutomationSource) + 4f;
                y += AheadPanel.Aside(0f, y, view.width, AutomationTracker.AutomationSource, autoFolds) + 4f;
                var last = auto.actions.AsEnumerable().Reverse().Take(6).ToList();
                if (last.Count > 0)
                {
                    y += 4f;
                    Text.Font = GameFont.Small;
                    GUI.color = UiKit.Faint;
                    Widgets.Label(new Rect(8f, y, view.width - 16f, 22f), "CC_Auto_Last".Translate());
                    GUI.color = UiKit.Ink;
                    y += 24f;
                    foreach (var a in last)
                    {
                        Text.Font = GameFont.Tiny;
                        string text = "CC_DayN".Translate(a.tick / GenDate.TicksPerDay + 1).ToString() + ": " + a.text + (a.undone ? " " + "CC_Auto_UndoneMark".Translate() : "");
                        float th = Text.CalcHeight(text, view.width - 16f - 90f);
                        GUI.color = a.undone ? UiKit.Dim : UiKit.Faint;
                        Widgets.Label(new Rect(8f, y, view.width - 16f - 90f, th), text);
                        GUI.color = UiKit.Ink;
                        Text.Font = GameFont.Small;
                        if (a.CanUndo)
                        {
                            var ur = new Rect(view.width - 84f, y, 76f, 24f);
                            if (UiKit.ActButton(ur, "CC_Auto_Undo".Translate(), null))
                            {
                                SoundDefOf.Tick_Low.PlayOneShotOnCamera();
                                auto.Undo(a);
                                previewFrame = -999;
                            }
                            TooltipHandler.TipRegion(ur, "CC_Auto_UndoTip".Translate());
                        }
                        y += Mathf.Max(th, 24f) + 4f;
                    }
                }
                y += 8f;
            }
            height = Mathf.Max(y + 10f, 100f);
            Widgets.EndScrollView();
        }

        // ---------------- The parts as chips, kept per result ----------------

        private static Making.Result chipsOf;
        private static readonly Dictionary<object, List<PlanningUi.Chip>> chipsKept = new Dictionary<object, List<PlanningUi.Chip>>();

        /// <summary>A batch's parts as chips (their own icons, have / need for one batch, a red foot when short), made once per result.</summary>
        private static List<PlanningUi.Chip> PartChips(object key, List<(ThingDef def, float have, float need)> parts, Making.Result r)
        {
            if (chipsOf != r)
            {
                chipsKept.Clear();
                chipsOf = r;
            }
            if (chipsKept.TryGetValue(key, out var list)) return list;
            list = new List<PlanningUi.Chip>();
            foreach (var (def, have, need) in parts)
            {
                if (def == null) continue;
                string tip = "CC_UiPlan_PartTip".Translate(def.LabelCap.Named("THING"), ((int)have).Named("HAVE"), ((int)need).Named("NEED")).Resolve();
                list.Add(PlanningUi.Count(def, (int)have, (int)need, tip));
            }
            chipsKept[key] = list;
            return list;
        }

        /// <summary>The benches without bills as chips: each bench's own picture in its material, its name.</summary>
        private static List<PlanningUi.Chip> IdleChips(Making.Result r)
        {
            if (chipsOf != r)
            {
                chipsKept.Clear();
                chipsOf = r;
            }
            if (chipsKept.TryGetValue(r.idle, out var list)) return list;
            list = new List<PlanningUi.Chip>();
            foreach (var i in r.idle.Take(8))
                if (i.bench != null) list.Add(new PlanningUi.Chip(i.bench.def, i.bench.LabelCap, null, "CC_UiPlan_IdleTip".Translate(i.bench.LabelCap.Named("BENCH"), i.options.Named("N")).Resolve(), i.bench.Stuff));
            if (r.idle.Count > 8) list.Add(new PlanningUi.Chip(null, "CC_UiPlan_More".Translate(r.idle.Count - 8).Resolve()) { dim = true });
            chipsKept[r.idle] = list;
            return list;
        }

        private static float DrawOption(MakingOption o, Making.Result res, float x, float y, float width)
        {
            Text.Font = GameFont.Small;
            float textW = width - ButtonsW - 60f;
            // What a batch takes as chips with the parts' own icons; why the count is what it is after them.
            var parts = PartChips(o, o.parts, res);
            float chipsH = parts.Count > 0 ? PlanningUi.ChipsHeight(parts, textW, 220f) : 0f;
            string line = parts.Count > 0 ? o.targetWhy : "CC_Making_From".Translate(o.PartsLine.Named("PARTS")).Resolve() + (o.targetWhy != null ? " " + o.targetWhy : "");
            Text.Font = GameFont.Tiny;
            float lineH = line.NullOrEmpty() ? 0f : Text.CalcHeight(line, textW);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(44f, 26f + chipsH + (lineH > 0f ? (chipsH > 0f ? 3f : 0f) + lineH : 0f) + 8f);
            var row = new Rect(x, y, width, h);
            UiKit.Card(row, UiKit.Warm);
            if (Mouse.IsOver(row) && o.bench != null && o.bench.Spawned && o.bench.Map == Find.CurrentMap)
                MapHighlights.Cells("making:" + o.recipe.defName, o.bench.Map, o.bench.OccupiedRect().Cells, UiKit.Good, o.product.LabelCap, o.bench.Position);
            Widgets.ThingIcon(new Rect(x + 10f, y + 6f, 28f, 28f), o.product);
            string title = o.product.LabelCap + (o.productStock > 0 ? " " + "CC_Making_Have".Translate(o.productStock).Resolve() : "");
            if (o.wantedBy != null) title += " " + o.wantedBy;
            UiKit.LabelFit(new Rect(x + 46f, y + 4f, textW, 22f), title, o.wantedBy != null ? UiKit.Gold : UiKit.Ink);
            float ly = y + 26f;
            if (chipsH > 0f) ly += PlanningUi.Chips(x + 46f, ly, textW, parts, 220f) + 3f;
            if (lineH > 0f)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = UiKit.Faint;
                Widgets.Label(new Rect(x + 46f, chipsH > 0f ? ly : y + 24f, textW, lineH), line);
                GUI.color = UiKit.Ink;
                Text.Font = GameFont.Small;
            }
            TooltipHandler.TipRegion(new Rect(x, y, 46f, h), o.recipe.LabelCap + "\n" + (o.recipe.description ?? ""));
            TooltipHandler.TipRegion(new Rect(x + 46f, y, textW, 26f), o.recipe.LabelCap + "\n" + (o.recipe.description ?? ""));
            var br = new Rect(x + width - ButtonsW + 4f, y + 8f, ButtonsW - 12f, 26f);
            if (UiKit.ActButton(br, "CC_Making_SetBill".Translate(o.target), null))
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                Making.SetUpBill(o);
            }
            TooltipHandler.TipRegion(br, "CC_Making_SetBillTip".Translate(o.bench.LabelCap.ToString()) + (o.targetWhy != null ? "\n\n" + o.targetWhy : ""));
            return h;
        }

        /// <summary>
        /// One link of a chain, indented by its depth: the thing, what there is and what is wanted, its use and make in a
        /// day and how long it lasts, the bench and batch that make it (or the plant that yields it, or why the chain
        /// stops here), and the bill, the whole chain's bills, or the sowing, at a click.
        /// </summary>
        private static float DrawLink(ChainNode n, ChainNode root, Making.Result r, float x, float y, float width, Map map)
        {
            float indent = n.depth * 18f;
            x += indent;
            width -= indent;
            Text.Font = GameFont.Small;
            float textW = width - ButtonsW - 60f;
            var lines = new List<string>();
            if (n == root && !n.why.NullOrEmpty()) lines.Add(n.why);
            else if (n != root) lines.Add("CC_Making_Chain_ForParent".Translate(root.thing.label).Resolve());
            if (n.useADay > 0f || n.makeADay > 0f)
            {
                float days = n.DaysLeft;
                lines.Add("CC_Making_Chain_Rates".Translate(n.useADay.ToString("0.#").Named("USE"), n.makeADay.ToString("0.#").Named("MAKE"),
                    (days >= ChainMath.Far ? "CC_Making_Chain_Never".Translate().Resolve() : "CC_Making_Chain_Days".Translate(days.ToString("0.#")).Resolve()).Named("DAYS")).Resolve());
                lines.Add((n.useMeasured && n.makeMeasured ? "CC_Making_Chain_FromBoth" : n.useMeasured ? "CC_Making_Chain_FromUse" : "CC_Making_Chain_FromNone").Translate().Resolve());
            }
            if (n.cycle) lines.Add("CC_Making_Chain_Cycle".Translate());
            else if (n.tooDeep) lines.Add("CC_Making_Chain_Deep".Translate());
            else if (n.recipe != null)
            {
                lines.Add("CC_Making_Chain_Batch".Translate(((int)n.perBatch).Named("N"), (n.hoursABatch >= ChainMath.Far ? "?" : n.hoursABatch.ToString("0.#")).Named("H"),
                    n.bench.LabelCap.ToString().Named("BENCH"), n.PartsLine.Named("PARTS")).Resolve());
                // Who works the bench, for how long a day, and the bench's own speed.
                if (n.benchSpeed <= 0f) lines.Add("CC_Making_Chain_BenchDown".Translate().Resolve());
                else if (Mathf.Abs(n.benchSpeed - 1f) > 0.01f) lines.Add("CC_Making_Chain_BenchSpeed".Translate(n.benchSpeed.ToStringPercent()).Resolve());
                if (n.hand == null) lines.Add("CC_Making_Chain_NoHand".Translate().Resolve());
                else
                    lines.Add((n.handSeen ? "CC_Making_Chain_HandSeen" : "CC_Making_Chain_Hand").Translate(n.hand.LabelShort.Named("HAND"), n.handHours.ToString("0.#").Named("HOURS")).Resolve());
                if (n == root && n.parts.Count > 0) lines.Add("CC_Making_Chain_Lead".Translate(n.LeadDays.ToString("0.#")).Resolve());
            }
            else lines.Add("CC_Making_Chain_NoMaker".Translate());
            if (n.plant != null)
                lines.Add(n.zone != null ? "CC_Making_ZoneGrows".Translate(n.plant.label.Named("PLANT"), n.zone.Cells.Count.Named("N")).Resolve()
                    : "CC_Making_Chain_Plant".Translate(n.plant.label.Named("PLANT"), n.cells.Named("N")).Resolve());
            string line = string.Join(" ", lines);
            Text.Font = GameFont.Tiny;
            float lineH = Text.CalcHeight(line, textW);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(44f, 24f + lineH + 8f);
            var row = new Rect(x, y, width, h);
            UiKit.Card(row, n.cycle || n.tooDeep ? UiKit.Dim : n.recipe == null && n.plant == null ? UiKit.Soon : n.canMake || n.plant != null ? UiKit.Gold : UiKit.Cool);
            if (Mouse.IsOver(row) && n.bench != null && n.bench.Spawned && n.bench.Map == Find.CurrentMap)
                MapHighlights.Cells("chain:" + n.thing.defName + n.depth, n.bench.Map, n.bench.OccupiedRect().Cells, UiKit.Gold, n.thing.LabelCap, n.bench.Position);
            Widgets.ThingIcon(new Rect(x + 10f, y + 6f, 28f, 28f), n.thing);
            string title = n.thing.LabelCap + " " + "CC_Making_Have".Translate(n.stock).Resolve() + " " + "CC_Making_ShortLine".Translate(n.want).Resolve();
            // What there is of what is wanted as a bar at the title's end: full when nothing is short.
            const float barW = 70f;
            UiKit.LabelFit(new Rect(x + 46f, y + 4f, textW - barW - 8f, 22f), title, n == root ? UiKit.Gold : UiKit.Ink);
            var bar = new Rect(x + 46f + textW - barW, y + 12f, barW, 7f);
            UiKit.Bar(bar, PlanningLooksMath.Fill(n.stock, n.stock + n.want), n.want > 0 ? UiKit.Soon : UiKit.Good);
            TooltipHandler.TipRegion(bar.ExpandedBy(0f, 6f), "CC_UiPlan_StockTip".Translate(n.stock.Named("HAVE"), n.want.Named("SHORT")).Resolve());
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(x + 46f, y + 24f, textW, lineH), line);
            GUI.color = UiKit.Ink;
            Text.Font = GameFont.Small;
            if (n.recipe != null) TooltipHandler.TipRegion(new Rect(x, y, width - ButtonsW, h), n.recipe.LabelCap + " (" + n.bench.def.label + ")\n" + (n.recipe.description ?? ""));
            var br = new Rect(x + width - ButtonsW + 4f, y + 8f, ButtonsW - 12f, 26f);
            // The whole chain's bills at the root, when more than one link is still to set.
            int unset = root.All().Count(o => o.recipe != null && !o.billed);
            if (n == root && unset >= 2)
            {
                if (UiKit.ActButton(br, "CC_Making_Chain_SetAll".Translate(unset), null))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    foreach (var link in r.needs.Where(c => c.root == root && !c.billed).ToList()) Making.SetUpChain(link, true);
                    Messages.Message("CC_Making_ChainSet".Translate(root.thing.label.Named("PRODUCT"), unset.Named("N")).Resolve(), new LookTargets(root.bench), MessageTypeDefOf.TaskCompletion, false);
                }
                TooltipHandler.TipRegion(br, "CC_Making_Chain_SetAllTip".Translate());
                br.y += 28f;
                h = Mathf.Max(h, 64f);
            }
            if (n.recipe != null)
            {
                if (n.billed) UiKit.Paragraph(br.x, br.y + 4f, br.width, "CC_Making_BillOn".Translate(), UiKit.Faint);
                else
                {
                    var link = r.needs.FirstOrDefault(c => c.node == n);
                    if (link != null && UiKit.ActButton(br, "CC_Making_SetBill".Translate(n.target), null))
                    {
                        SoundDefOf.Tick_High.PlayOneShotOnCamera();
                        Making.SetUpChain(link);
                    }
                    TooltipHandler.TipRegion(br, "CC_Making_SetBillTip".Translate(n.bench.LabelCap.ToString()));
                }
            }
            else if (n.plant != null && n.cells > 0)
            {
                if (UiKit.ActButton(br, "CC_Making_Sow".Translate(n.cells), null))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    var zone = Sowing.Sow(map, n.plant, n.cells);
                    if (zone != null)
                    {
                        Messages.Message("CC_Making_Sown".Translate(n.cells.Named("N"), n.plant.label.Named("PLANT"), n.thing.label.Named("PRODUCT")).Resolve(), new LookTargets(zone.Cells[0], map), MessageTypeDefOf.TaskCompletion, false);
                        Making.For(map, true);
                    }
                    else Messages.Message("CC_Making_NoGround".Translate(n.plant.label).Resolve(), MessageTypeDefOf.RejectInput, false);
                }
                TooltipHandler.TipRegion(br, "CC_Making_SowTip".Translate());
            }
            return h;
        }

        /// <summary>A link in a chain: the material wanted, the bench here that makes it, and its bill sized to the want.</summary>
        private static float DrawNeed(ChainNeed c, float x, float y, float width)
        {
            Text.Font = GameFont.Small;
            float textW = width - ButtonsW - 60f;
            string line = c.why + " " + (c.canMake ? "CC_Making_From".Translate(c.PartsLine.Named("PARTS")).Resolve() : "CC_Making_CantMake".Translate(c.PartsLine.Named("PARTS")).Resolve());
            Text.Font = GameFont.Tiny;
            float lineH = Text.CalcHeight(line, textW);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(44f, 24f + lineH + 8f);
            var row = new Rect(x, y, width, h);
            UiKit.Card(row, c.canMake ? UiKit.Gold : UiKit.Soon);
            if (Mouse.IsOver(row) && c.bench != null && c.bench.Spawned && c.bench.Map == Find.CurrentMap)
                MapHighlights.Cells("chain:" + c.recipe.defName, c.bench.Map, c.bench.OccupiedRect().Cells, UiKit.Gold, c.product.LabelCap, c.bench.Position);
            Widgets.ThingIcon(new Rect(x + 10f, y + 6f, 28f, 28f), c.product);
            string title = c.product.LabelCap + " " + "CC_Making_Have".Translate(c.stock).Resolve() + (c.shortBy > 0 ? " " + "CC_Making_ShortLine".Translate(c.shortBy).Resolve() : "");
            UiKit.LabelFit(new Rect(x + 46f, y + 4f, textW, 22f), title, UiKit.Ink);
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(x + 46f, y + 24f, textW, lineH), line);
            GUI.color = UiKit.Ink;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(new Rect(x, y, width - ButtonsW, h), c.recipe.LabelCap + " (" + c.benchDef.label + ")\n" + (c.recipe.description ?? ""));
            var br = new Rect(x + width - ButtonsW + 4f, y + 8f, ButtonsW - 12f, 26f);
            if (c.billed) UiKit.Paragraph(br.x, br.y + 4f, br.width, "CC_Making_BillOn".Translate(), UiKit.Faint);
            else if (c.canMake)
            {
                if (UiKit.ActButton(br, "CC_Making_SetBill".Translate(c.target), null))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    Making.SetUpChain(c);
                }
                TooltipHandler.TipRegion(br, "CC_Making_SetBillTip".Translate(c.bench.LabelCap.ToString()));
            }
            else UiKit.Paragraph(br.x, br.y + 4f, br.width, "CC_Making_PartsShort".Translate(), UiKit.Soon);
            return h;
        }

        /// <summary>A section with nothing in it: its sentence as an empty state in one row. Returns the height used.</summary>
        private static float Empty(float y, float width, string text)
        {
            UiKit.EmptyLine(new Rect(0f, y, width, UiKit.RowStandard), text);
            return UiKit.RowStandard + UiKit.CardGap;
        }

        /// <summary>A bill that can't go on, what it waits on, and the bill that would feed it when a bench here can.</summary>
        private static float DrawStarved(StarvedBill sb, float x, float y, float width)
        {
            Text.Font = GameFont.Small;
            float textW = width - ButtonsW - 60f;
            string line = "CC_Making_Starved".Translate(sb.missing).Resolve();
            if (sb.fix == null) line += " " + "CC_Making_StarvedNoFix".Translate().Resolve();
            Text.Font = GameFont.Tiny;
            float lineH = Text.CalcHeight(line, textW);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(44f, 24f + lineH + 8f);
            var row = new Rect(x, y, width, h);
            UiKit.Card(row, UiKit.Soon);
            if (Mouse.IsOver(row) && sb.bench != null && sb.bench.Spawned && sb.bench.Map == Find.CurrentMap)
                MapHighlights.Cells("starved:" + sb.bench.thingIDNumber, sb.bench.Map, sb.bench.OccupiedRect().Cells, UiKit.Warn, sb.bench.LabelCap, sb.bench.Position);
            if (sb.bench != null) Widgets.ThingIcon(new Rect(x + 10f, y + 6f, 28f, 28f), sb.bench);
            UiKit.LabelFit(new Rect(x + 46f, y + 4f, textW, 22f), sb.bench.LabelCap + ": " + sb.bill.LabelCap, UiKit.Ink);
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(x + 46f, y + 24f, textW, lineH), line);
            GUI.color = UiKit.Ink;
            Text.Font = GameFont.Small;
            var br = new Rect(x + width - ButtonsW + 4f, y + 8f, ButtonsW - 12f, 26f);
            if (sb.fix != null && sb.fix.canMake && !sb.fix.billed)
            {
                if (UiKit.ActButton(br, "CC_Making_SetBillFor".Translate(sb.fix.product.label), null))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    Making.SetUpChain(sb.fix);
                }
                TooltipHandler.TipRegion(br, "CC_Making_SetBillTip".Translate(sb.fix.bench.LabelCap.ToString()));
            }
            else if (sb.fix != null && sb.fix.billed) UiKit.Paragraph(br.x, br.y + 4f, br.width, "CC_Making_BillOn".Translate(), UiKit.Faint);
            return h;
        }

        private static float DrawUnused(UnusedStock u, float x, float y, float width, Map map)
        {
            Text.Font = GameFont.Small;
            float textW = width - ButtonsW - 60f;
            string product = (u.recipe.ProducedThingDef ?? u.recipe.products[0].thingDef)?.label ?? u.recipe.label;
            string line = (u.benchBuilt ? "CC_Making_WouldUse_Built" : "CC_Making_WouldUse").Translate(u.benchDef.label.Named("BENCH"), product.Named("PRODUCT")).Resolve();
            if (u.research != null) line += " " + "CC_Making_NeedsResearch".Translate(u.research.LabelCap.ToString()).Resolve();
            Text.Font = GameFont.Tiny;
            float lineH = Text.CalcHeight(line, textW);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(44f, 24f + lineH + 8f);
            var row = new Rect(x, y, width, h);
            UiKit.Card(row, UiKit.Cool);
            if (Mouse.IsOver(row) && map == Find.CurrentMap)
                MapHighlights.Cells("unused:" + u.def.defName, map, map.listerThings.ThingsOfDef(u.def).Where(t => t.Spawned).Take(12).Select(t => t.Position), UiKit.Info, u.def.LabelCap);
            Widgets.ThingIcon(new Rect(x + 10f, y + 6f, 28f, 28f), u.def);
            UiKit.LabelFit(new Rect(x + 46f, y + 4f, textW, 22f), u.def.LabelCap + " " + "CC_Making_Have".Translate(u.stock).Resolve(), UiKit.Ink);
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(x + 46f, y + 24f, textW, lineH), line);
            GUI.color = UiKit.Ink;
            Text.Font = GameFont.Small;
            var br = new Rect(x + width - ButtonsW + 4f, y + 8f, ButtonsW - 12f, 26f);
            if (u.research != null)
            {
                if (UiKit.ActButton(br, "CC_Plan_OpenResearch".Translate(), null))
                {
                    var r = u.research;
                    Pages.GoToGameTab(MainButtonDefOf.Research);
                    if (MainButtonDefOf.Research.TabWindow is MainTabWindow_Research w) w.Select(r);
                }
            }
            else if (!u.benchBuilt && UiKit.ActButton(br, "CC_Making_OpenBuild".Translate(), null))
            {
                var des = BuildCopyCommandUtility.FindAllowedDesignator(u.benchDef);
                if (des != null)
                {
                    Pages.LeaveForMap();
                    Find.DesignatorManager.Select(des);
                }
            }
            return h;
        }
    }
}
