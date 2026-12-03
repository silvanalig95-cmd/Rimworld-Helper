using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The looks review of the planning window and the building windows (docs/ui-review/planning.md): the game's own pictures
/// beside what they name (rooms' furniture, materials, floors, benches, the Colony Manager's jobs by the game's designators),
/// counts as chips against what is needed, amounts as bars, states as pills, a room's stats as meters, a rearranged room's
/// walking as now and after, a shelf's slots as cells; each with its fallback, in the kit's tokens, kept from being worked
/// out every frame. The layout's numbers in PlanningLooksMath.
/// </summary>
public static class UiReviewPlanningTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "planning looks: " + what);
        }

        // ================= The numbers =================

        var spots = PlanningLooksMath.ChipRows(new List<float> { 50f, 50f, 50f }, 120f, 4f, out int rows);
        C(rows == 2 && spots[0] == (0, 0f) && spots[1] == (0, 54f) && spots[2] == (1, 0f), "chips wrap to a new row when the next would not fit");
        PlanningLooksMath.ChipRows(new List<float> { 300f, 20f }, 120f, 4f, out int wideRows);
        C(wideRows == 2, "a chip wider than the row gets a row of its own");
        C(PlanningLooksMath.ChipRows(new List<float>(), 120f, 4f, out int none).Count == 0 && none == 0, "no chips, no rows");
        C(Math.Abs(PlanningLooksMath.RowsHeight(2, 22f, 4f) - 48f) < 0.01f && PlanningLooksMath.RowsHeight(0, 22f, 4f) == 0f, "rows of chips: their heights and the gaps between");

        var (b, p, needAt, soonAt) = PlanningLooksMath.StockShares(3, 1, 6, 8);
        C(Near(b, 0.375f) && Near(p, 0.125f) && Near(needAt, 0.75f) && Near(soonAt, 1f), "a room count's bar: built and planned as shares of the most of need, need soon and what there is");
        var (b2, _, need2, _) = PlanningLooksMath.StockShares(10, 0, 4, 4);
        C(Near(b2, 1f) && Near(need2, 0.4f), "more built than needed fills the bar, the need's mark inside it");
        var (b3, p3, need3, soon3) = PlanningLooksMath.StockShares(0, 0, 0, 0);
        C(b3 == 0f && p3 == 0f && need3 == 0f && soon3 == 0f, "nothing needed and nothing built: an empty bar, no division by nothing");

        C(PlanningLooksMath.Better(3f, 1f, false) == 1 && PlanningLooksMath.Better(3f, 1f, true) == -1 && PlanningLooksMath.Better(2f, 2.2f, true) == 0,
            "now and after: fewer squeezes is better, a narrower way worse, the same is the same");

        C(PlanningLooksMath.SlotCells(3, 5, 40) == (5, 3, false), "a shelf's slots: all its cells, the reserved ones filled");
        C(PlanningLooksMath.SlotCells(7, 5, 40) == (5, 5, true), "more reserved than the shelf holds: every cell filled, marked as over");
        C(PlanningLooksMath.SlotCells(3, 0, 40) == (3, 3, false) && PlanningLooksMath.SlotCells(100, 100, 40).cells == 40, "a shelf of unknown size shows its reservations; a huge one at most forty cells");

        C(PlanningLooksMath.Cover(115, 100f, 1.15f) == 2 && PlanningLooksMath.Cover(110, 100f, 1.15f) == 1 && PlanningLooksMath.Cover(90, 100f, 1.15f) == 0
          && PlanningLooksMath.Cover(0, 0f, 1.15f) == 2, "a material's cover read as the planner always read it: to spare, only just, short");
        C(Near(PlanningLooksMath.Fill(5f, 10f), 0.5f) && PlanningLooksMath.Fill(20f, 10f) == 1f && PlanningLooksMath.Fill(3f, 0f) == 1f && PlanningLooksMath.Fill(-1f, 10f) == 0f,
            "have against want as a bar: a share, full past the want or with no want, never below empty");
        C(PlanningLooksMath.StageFill(0, 5) == 0f && PlanningLooksMath.StageFill(4, 5) == 1f && Near(PlanningLooksMath.StageFill(2, 5), 0.5f) && PlanningLooksMath.StageFill(0, 1) == 0f
          && PlanningLooksMath.StageFill(9, 5) == 1f, "a room stat's meter: how far along the stat's own stages, any mod's stages alike");
        C(PlanningLooksMath.StageTone(0.2f) == 0 && PlanningLooksMath.StageTone(0.5f) == 1 && PlanningLooksMath.StageTone(0.8f) == 2, "a room stat's meter coloured low, middling or high");

        // ================= The code =================

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => Regex.Replace(File.ReadAllText(Path.Combine(src, rel)), @"//[^\n]*", "");

        // The kit: the game's own pictures, softly, with a fallback.
        string kit = Code("UI/UiKitPlanning.cs");
        C(kit.Contains("[StaticConstructorOnStartup]") && kit.Contains("ContentFinder<Texture2D>.Get(path, false)"), "the kit's textures loaded once and softly");
        foreach (var path in new[] { "UI/Designators/Hunt", "UI/Designators/CutPlants", "UI/Designators/Mine", "UI/Designators/Harvest", "UI/Designators/Tame" })
            C(kit.Contains("Tex(\"" + path + "\")"), $"a Colony Manager job by the game's own designator: {path}");
        C(kit.Contains("Widgets.DefIcon(r, def, stuff, 1f, null, false, null, null, null, alpha)") && kit.Contains("Widgets.CanDrawIconFor(def)"),
            "a thing, a building or a floor by the game's own icon, a material's in its colour");
        C(kit.Contains("if (fallback == null) return false;") && kit.Contains("UiKit.Icon(r, fallback, UiKit.WithAlpha(UiKit.Faint, alpha));"),
            "a def without a picture falls back to Rimfolk's glyph, or to its words alone");
        C(kit.Contains("DefDatabase<ThingDef>.GetNamedSilentFail(defName)") && kit.Contains("named[defName] = d;"), "a thing looked up by name once, softly");
        C(kit.Contains("if (most != null) return most;") && kit.Contains("case AheadMath.Meal: return FirstNamed(\"MealSimple\", \"Pemmican\");"),
            "a stock row by what the colony holds most of (any mod's), a base game one when it holds none");
        C(kit.Contains("var foot = c.shortOf ? UiKit.Danger : c.foot;") && kit.Contains("c.lit ? UiKit.Gold"), "a chip: gold-edged when chosen, a red foot when short, an amber one when only just");
        C(kit.Contains("if (UiKit.OwnLook) UiKit.RoundBox(r, c.lit ? UiKit.RaisedHover : UiKit.Raised, edge, SkinMath.RadiusSmall);")
          && kit.Contains("else Widgets.DrawBoxSolidWithOutline(r, c.lit ? UiKit.CardSelected : UiKit.CardFill, edge, 1);"), "a chip in both looks");
        C(kit.Contains("public static bool ChipButton(") && kit.Contains("if (!active) return false;"), "a chip to pick: not clickable while it can't be had");

        // Building ahead.
        string buildAhead = Code("UI/BuildAheadPanel.cs");
        C(buildAhead.Contains("PlanningUi.DefIcon(new Rect(Col(0), y + 2f, 18f, 18f), PlanningUi.RoomKindIcon(row.kind), null, Icons.Rooms)"),
            "building ahead: each kind of room by the game's own furniture, Rimfolk's room glyph as the fallback");
        C(buildAhead.Contains("PlanningUi.StockBar(") && buildAhead.Contains("const TextAnchor num = TextAnchor.MiddleRight"), "building ahead: the count against the need as a bar beside the numbers");
        C(buildAhead.Contains("UiKit.StepsLine(") && buildAhead.Contains("MaterialChips(st, p.map)") && buildAhead.Contains("if (chipsKept.TryGetValue(st, out var kept) && now - kept.at < 1f"),
            "building ahead: a room being built as steps, its materials as chips kept a second");

        // Planning ahead.
        string ahead = Code("UI/AheadPanel.cs");
        C(ahead.Contains("PlanningUi.StockIcon(") && ahead.Contains("rowIcons"), "planning ahead: each stock by its own icon, looked up once a row");
        C(ahead.Contains("PlanningLooksMath.Fill(row.have, row.target)") && ahead.Contains("const TextAnchor num = TextAnchor.MiddleRight"), "planning ahead: what there is against what to keep as a bar");
        C(ahead.Contains("UiKit.Pill(Col(6)"), "planning ahead: how each stock stands as a pill");
        C(ahead.Contains("UiKit.Pill(x + Pad, y + 3f, word, color, null, state, pillW)") && ahead.Contains("\"CC_Ahead_State_Failed\".Translate(d.why"),
            "planning ahead: a step done as a pill (worked, didn't work, not yet), its full sentence the pill's tooltip");

        // Colony Manager and the shopping list.
        string more = Code("UI/AheadMorePanel.cs");
        C(more.Contains("PlanningUi.ManagerJobIcon(i.kind)") && more.Contains("UiKit.Pill(Col(4), y + 2f, state, color"), "Colony Manager's jobs by the game's designators, their state as a pill");
        C(more.Contains("PlanningUi.DefIcon(new Rect(nx, y + 2f, 18f, 18f), PlanningUi.Named(n.key))") && more.Contains("ThingDefOf.Silver"),
            "the shopping list: each item by its own icon, its worth beside the silver's");

        // Making.
        string making = Code("UI/MakingPanel.cs");
        C(making.Contains("PartChips(o, o.parts, res)") && making.Contains("PlanningUi.Count(def, (int)have, (int)need, tip)"), "making: a batch's parts as chips with their own icons, have against need");
        C(making.Contains(": \"CC_Making_From\".Translate(o.PartsLine.Named(\"PARTS\"))"), "making: the parts' sentence kept where there are no chips");
        C(making.Contains("PlanningUi.DefIcon(new Rect(8f, y + 5f, 20f, 20f), o.benchDef, o.bench?.Stuff)"), "making: each bench's heading by its own picture in its material");
        C(making.Contains("UiKit.Bar(bar, PlanningLooksMath.Fill(n.stock, n.stock + n.want)"), "making: a chain link's stock against what is wanted as a bar");
        C(making.Contains("IdleChips(r)") && making.Contains("new PlanningUi.Chip(i.bench.def, i.bench.LabelCap"), "making: the benches without bills as chips with their own pictures");
        C(making.Contains("UiKit.Pill(8f, y + 2f, state.CapitalizeFirst(), on ? UiKit.Good : UiKit.Faint"), "making: whether an automation is on as a pill, not a word in brackets");
        C(making.Contains("if (chipsOf != r)") && making.Contains("chipsKept.Clear();"), "making: the chips made once a result, not every frame");

        // The plan.
        string steps = Code("UI/NextStepsPanel.cs");
        C(steps.Contains("PlanningUi.Plate(plate, def, def == null ? s.template?.Icon ?? s.defense?.Icon : null"), "the plan: each step's picture in a plate (its thing, its room's or its defense's icon)");
        C(steps.Contains("s.research.UnlockedDefs") && steps.Contains("pictures[s] = d;"), "the plan: a research step by what it unlocks, looked up once a step");
        C(steps.Contains("if (picture) textW = Mathf.Max(80f, textW - PictureW - 6f);") && !steps.Contains("textX + tw - 30f"),
            "the plan: the words keep clear of the picture (it used to sit over the title's end)");
        C(steps.Contains("UiKit.LevelColor("), "the plan: an advice's level still by its token");

        // The rooms list.
        string build = Code("UI/BuildPanel.cs");
        C(build.Contains("l.pieces.Add(new PlanningUi.Chip(g.Key, g.Key.LabelCap, n > 1 ? \"×\" + n : null") && build.Contains("PlanningUi.Chips(textX, cy + 3f, textW, l.pieces, 200f)"),
            "the rooms list: what a room holds as chips, each piece by its own icon in its material, how many");
        C(build.Contains("\"CC_Build_Contains\".Translate(") && build.Contains("else if (l.lineH > 0f)"), "the rooms list: a room not to be built yet keeps its reason line");

        // The room planner (the game's look, as it stays).
        string planner = Code("Building/Window_RoomPlanner.cs");
        C(!planner.Contains("new Color("), "the room planner makes no colour of its own: the kit's tokens");
        C(planner.Contains("CostChips(plan, cost, map)") && planner.Contains("PlanningLooksMath.Cover(have, kv.Value, MaterialPicker.Margin)") && planner.Contains("chip.foot = UiKit.Soon;"),
            "the room planner: the cost as chips with the materials' own icons, short in red, only just in amber");
        C(planner.Contains("\"CC_Planner_CostLineLying\".Translate(") && planner.Contains("if (costChips != null && costOf == plan && now - costAt < 0.5f) return costChips;"),
            "the room planner: the old cost line (with what lies around) is the chip's tooltip; the chips kept half a second");
        C(planner.Contains("PlanningUi.DefIcon(ir, icon, iconStuff)") && planner.Contains("null, ThingDefOf.Wall, Coverage(ThingDefOf.Wall, walls, wallUnits, map), walls)"),
            "the room planner: the walls, the door, the floor and each piece by their own pictures in the material picked");
        C(planner.Contains("if (icon != null || caption != null)"), "the room planner: the picture's column kept on every captioned row, so the captions line up with no floor chosen");
        C(planner.Contains("PlanningUi.RoomStat(") && planner.Contains("RoomStatDefOf.Beauty, RoomStatDefOf.Space, RoomStatDefOf.Cleanliness"), "the room planner: a built room's stats as meters");
        C(planner.Contains("Widgets.ButtonText("), "the room planner keeps the game's own buttons (it stays in the game's look)");

        // The floor picker.
        string picker = Code("Building/Window_FloorPicker.cs");
        C(!picker.Contains("new Color(") && !picker.Contains("GUI.color = active ? Chosen") && !picker.Contains("GUI.color = s == chosen ? Chosen"),
            "the floor picker no longer tints buttons the kit's button paints over (the chosen floor showed nothing in Rimfolk's own look)");
        C(picker.Contains("lit = f == current, dim = Locked(f)") && picker.Contains("!Locked(f) && !Affordable(f)") && picker.Contains("PlanningUi.ChipButton("),
            "the floor picker: each design a chip with the floor's own picture, gold-edged when chosen, greyed while to research, a red foot when short");
        C(picker.Contains("new PlanningUi.Chip(s, s.LabelAsStuff.CapitalizeFirst(), \"CC_UiPlan_Here\".Translate(Have(s)).Resolve()"),
            "the floor picker: each material by its own icon with what the colony has");
        C(picker.Contains("UiKit.Pill(width - 4f"), "the floor picker: still to research or short as a pill");
        C(picker.Contains("chipsKept.Clear();"), "the floor picker: the chips kept with the rest, made again after a pick");

        // The ground plan.
        string ground = Code("Building/GroundPlan.cs");
        C(ground.Contains("PlanningUi.Plate(plate, null, r.template?.Icon, r.color)") && ground.Contains("UiKit.CountBadge(plate, n)"),
            "the ground plan: each room by its plan's picture, edged in its colour on the map, its place in the order on the plate");
        C(ground.Contains("good ? UiKit.Good : UiKit.Sour") && ground.Contains("SpotText.Line(r.spot, 3)"), "the ground plan: why there as pills, the line kept for a spot without reasons");

        // Rearranging a room.
        string rearr = Code("Building/Designator_RearrangeRoom.cs");
        C(rearr.Contains("PlanningUi.NowAfter(line, w.label, w.now, w.after, w.better, w.tip)") && rearr.Contains("PlanningLooksMath.Better(now, after, moreIsBetter)"),
            "rearranging: each measure of the walking now and after, the after coloured better or worse");
        C(rearr.Contains("Add(\"Open\", \"Floor\", a.open, b.open, true)") && rearr.Contains("Add(\"Squeezes\", \"Ways\", a.squeezes, b.squeezes, false)"),
            "rearranging: more open floor is better, more squeeze points worse");
        C(rearr.Contains("tip = Said(group)") && rearr.Contains("\"CC_Rearr_Walk_Cut\".Translate()"), "rearranging: the old sentences as tooltips, the cut-off door still said");
        C(rearr.Contains("UnpoweredChips(plan, unpowered)"), "rearranging: the pieces left without power as chips with their own pictures");

        // The shelf.
        string shelf = Code("Building/ShelfReserveWindow.cs");
        C(shelf.Contains("PlanningUi.Slots(") && shelf.Contains("\"CC_Shelf_SlotsUsed\".Translate(reserved, capacity)"), "a shelf: its slots as cells beside the count");
        C(shelf.Contains("if (!PlanningUi.DefIcon(new Rect(4f, ry + 4f, 24f, 24f), kind?.def) && icon != null) GUI.DrawTexture("),
            "a shelf: a kind by the game's own icon in its colour, a group by its category's icon");

        // ================= The words =================

        string keysFile = Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_UiReview_Planning.xml");
        C(File.Exists(keysFile), "the group's words in a file of its own");
        if (File.Exists(keysFile))
        {
            string words = File.ReadAllText(keysFile);
            var keys = new HashSet<string>(Regex.Matches(words, @"<(CC_UiPlan_\w+)>").Cast<Match>().Select(m => m.Groups[1].Value));
            C(!words.Contains("—") && !Regex.IsMatch(words, @">[^<]*![^<]*<"), "the group's words: no em dashes, no exclamation marks");
            string all = string.Join("\n", new[] { "UI/UiKitPlanning.cs", "UI/BuildAheadPanel.cs", "UI/AheadPanel.cs", "UI/AheadMorePanel.cs", "UI/MakingPanel.cs", "UI/NextStepsPanel.cs",
                "UI/BuildPanel.cs", "Building/Window_RoomPlanner.cs", "Building/Window_FloorPicker.cs", "Building/GroundPlan.cs", "Building/Designator_RearrangeRoom.cs",
                "Building/ShelfReserveWindow.cs" }.Select(Code));
            var used = new HashSet<string>(Regex.Matches(all, "\"(CC_UiPlan_\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
            // Keys built from a stem and a name: the stages, the done steps' states, the walking's measures.
            foreach (var s in GrowthMathStages()) used.Add("CC_UiPlan_Stage_" + s);
            foreach (var s in new[] { "Worked", "Failed", "Undone", "NotYet", "Waiting", "Done" }) used.Add("CC_UiPlan_Done_" + s);
            foreach (Match m in Regex.Matches(rearr, "Add\\(\"(\\w+)\", \"\\w+\"")) used.Add("CC_UiPlan_Walk_" + m.Groups[1].Value);
            used.RemoveWhere(k => k == "CC_UiPlan_Stage_" || k == "CC_UiPlan_Done_" || k == "CC_UiPlan_Walk_");
            var missing = used.Where(k => !keys.Contains(k)).ToList();
            var unused = keys.Where(k => !used.Contains(k)).ToList();
            C(missing.Count == 0, $"every word the pages ask for is in the file ({string.Join(", ", missing)})");
            C(unused.Count == 0, $"every word in the file is used ({string.Join(", ", unused)})");
        }
        return n;
    }

    /// <summary>The stages a room being built goes through, but the last (finished): their short words are the steps.</summary>
    private static IEnumerable<string> GrowthMathStages() => new[] { "clear", "walls", "climate", "floors", "furniture" };

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;
}
