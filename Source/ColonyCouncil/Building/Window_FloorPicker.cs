using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The floor chooser for the room planner. Floors are grouped into families (stone tiles, carpets, plank floors,
    /// ...) with one row each and every design of the family as a small button on that row. A floor that can be made
    /// of different materials (wood, stone, metal) gets a material row once chosen. By default it only shows what the
    /// colony has the materials for; designs that still need research can be shown greyed out.
    /// </summary>
    public class Window_FloorPicker : FramedWindow
    {
        private readonly RoomTemplateDef template;
        private readonly RoomPlanConfig cfg;
        private readonly Map map;
        private readonly Rect near;
        private readonly int area;
        private readonly List<Family> families;
        private static bool onlyAffordable = true;
        private static bool showLocked;
        private Vector2 scroll;
        private float contentHeight = 300f;

        // The kit's tokens, which follow the look: the chosen design is a gold-edged chip, one short of material has a red
        // foot, one still to research is greyed (UI/UiKitPlanning.cs), so each shows in Rimfolk's own look as in the game's.
        private static Color Faint => UiKit.Faint;
        private static Color Short => UiKit.Danger;
        private static Color LockedColor => UiKit.Dim;
        private static Color ChosenFill => UiKit.WithAlpha(UiKit.Good, 0.16f);

        private class Family
        {
            public string label;
            /// <summary>Most of the materials in stock first.</summary>
            public List<TerrainDef> members;
            /// <summary>What tells the members apart ("granite", "parquet"), or the full label for one-member families.</summary>
            public Dictionary<TerrainDef, string> shortLabels;
        }

        protected override string FrameTitle => "CC_Floor_Title".Translate(template.label).Resolve();

        protected override Texture2D FrameIcon => Icons.CatRoomDesign ?? Icons.Rooms;

        /// <summary>In Rimfolk's frame (key "FloorPicker"), opening first beside the room planner.</summary>
        public Window_FloorPicker(RoomTemplateDef template, RoomPlanConfig cfg, Map map, Rect near) : base("FloorPicker")
        {
            this.template = template;
            this.cfg = cfg;
            this.map = map;
            this.near = near;
            area = Mathf.Max(1, template.size.x * template.size.z);
            families = BuildFamilies(RoomPlanConfig.FloorOptions(map, true), map);
            layer = WindowLayer.GameUI;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            forcePause = false;
            draggable = true;
            soundAppear = null;
        }

        protected override float UnframedMargin => 10f;

        public override Vector2 InitialSize => new Vector2(460f, 580f);

        protected override bool OwnFirstPlace => true;

        protected override void PlaceUnframed()
        {
            var size = InitialSize;
            float x = near.width > 0f ? near.xMax + 6f : (UI.screenWidth - size.x) / 2f;
            float y = near.height > 0f ? Mathf.Min(near.y, UI.screenHeight - 35f - size.y - 6f) : (UI.screenHeight - size.y) / 2f;
            windowRect = new Rect(Mathf.Clamp(x, 0f, UI.screenWidth - size.x), Mathf.Max(0f, y), size.x, size.y);
        }

        public static void Open(RoomTemplateDef t, RoomPlanConfig cfg, Map map, Rect near)
        {
            var existing = Find.WindowStack.WindowOfType<Window_FloorPicker>();
            if (existing != null)
            {
                existing.Close(false);
                if (existing.template == t) return;
            }
            Find.WindowStack.Add(new Window_FloorPicker(t, cfg, map, near));
        }

        // ---------------- Materials ----------------

        // ---------------- What each floor shows, kept a second ----------------

        // The window is drawn every frame, and a floor mod brings hundreds of floors: whether each is researched, has
        // enough material, which material it would take, its stats line and its tooltip are worked out once a second and
        // kept, and at once again after a pick, a material or a checkbox (the plan's version, the filters, the floor).
        private float keptAt = -1f;
        private int keptVersion = int.MinValue;
        private bool keptOnly, keptShowLocked;
        private TerrainDef keptCurrent;
        private readonly Dictionary<TerrainDef, bool> lockedKept = new Dictionary<TerrainDef, bool>();
        private readonly Dictionary<TerrainDef, ThingDef> stuffKept = new Dictionary<TerrainDef, ThingDef>();
        private readonly Dictionary<(TerrainDef, ThingDef), bool> affordableKept = new Dictionary<(TerrainDef, ThingDef), bool>();
        private readonly Dictionary<(TerrainDef, ThingDef), string> statsKept = new Dictionary<(TerrainDef, ThingDef), string>();
        private readonly Dictionary<(TerrainDef, ThingDef), string> tipKept = new Dictionary<(TerrainDef, ThingDef), string>();
        private readonly Dictionary<Family, List<TerrainDef>> shownKept = new Dictionary<Family, List<TerrainDef>>();
        private TerrainDef suggestedKept;

        private float currentAt = -1f;
        private int currentVersion = int.MinValue;
        private TerrainDef currentFloor;

        /// <summary>The floor the plan would use now: the player's pick, else the plan's own (worked out once a second, or at once after a change).</summary>
        private TerrainDef CurrentFloor()
        {
            if (cfg.ChosenFloorHolds(map)) return cfg.floor;
            float now = Time.realtimeSinceStartup;
            if (currentVersion != cfg.version || now - currentAt > 1f || now < currentAt)
            {
                currentFloor = cfg.Floor(template, map);
                currentAt = now;
                currentVersion = cfg.version;
            }
            return currentFloor;
        }

        private void Keep(TerrainDef current)
        {
            float now = Time.realtimeSinceStartup;
            if (now - keptAt <= 1f && now >= keptAt && keptVersion == cfg.version && keptCurrent == current && keptOnly == onlyAffordable
                && keptShowLocked == showLocked)
                return;
            keptAt = now;
            keptVersion = cfg.version;
            keptCurrent = current;
            keptOnly = onlyAffordable;
            keptShowLocked = showLocked;
            lockedKept.Clear();
            stuffKept.Clear();
            affordableKept.Clear();
            statsKept.Clear();
            tipKept.Clear();
            shownKept.Clear();
            chipsKept.Clear();
            suggestedKept = template.FloorFor(cfg.style, map, cfg.theme) ?? template.ResolveFloor(map);
        }

        private ThingDef StuffFor(TerrainDef f)
        {
            if (f == null || !f.MadeFromStuff) return null;
            if (!stuffKept.TryGetValue(f, out var stuff))
                stuffKept[f] = stuff = f == cfg.Floor(template, map) ? cfg.FloorStuff(f, map, area) : MaterialPicker.Pick(f, map, area, MaterialUse.Floor);
            return stuff;
        }

        private bool Locked(TerrainDef f)
        {
            if (!lockedKept.TryGetValue(f, out bool locked)) lockedKept[f] = locked = !Avail.CanBuild(f, map);
            return locked;
        }

        private string StatsOf(TerrainDef f, ThingDef stuff)
        {
            if (!statsKept.TryGetValue((f, stuff), out var text)) statsKept[(f, stuff)] = text = Stats(f, stuff);
            return text;
        }

        private string TipOf(TerrainDef f, ThingDef stuff)
        {
            if (!tipKept.TryGetValue((f, stuff), out var text)) tipKept[(f, stuff)] = text = Tip(f, stuff);
            return text;
        }

        /// <summary>Stored plus lying around, the same count the planner and the build menu use.</summary>
        private int Have(ThingDef d) => MaterialCounts.Have(map, d);

        private bool Affordable(TerrainDef f, ThingDef stuff)
        {
            if (affordableKept.TryGetValue((f, stuff), out bool ok)) return ok;
            ok = true;
            if (f.MadeFromStuff && stuff == null) ok = false;
            else
                foreach (var c in f.CostListAdjusted(stuff, false))
                    if (Have(c.thingDef) < c.count * area)
                    {
                        ok = false;
                        break;
                    }
            affordableKept[(f, stuff)] = ok;
            return ok;
        }

        private bool Affordable(TerrainDef f) => Affordable(f, StuffFor(f));

        // ---------------- Drawing ----------------

        protected override void DoFramedContents(Rect inRect)
        {
            var current = CurrentFloor();
            Keep(current);
            float y = TitleTop(inRect, FrameTitle, 30f, 34f, 32f);

            // Quick picks: none, and what the plan would use on its own (by its own picture), the one in use gold-edged.
            float bx = inRect.x;
            if (QuickButton(ref bx, y, "CC_Planner_NoFloor".Translate(), current == null, null)) Pick(null, true);
            var suggested = suggestedKept;
            if (suggested != null && QuickButton(ref bx, y, "CC_Floor_Suggested".Translate(suggested.label), current == suggested, suggested)) Pick(suggested, !suggested.MadeFromStuff);
            y += 30f;
            UiKit.Toggle(new Rect(inRect.x, y, inRect.width, 24f), "CC_Floor_OnlyAffordable".Translate(area), ref onlyAffordable);
            y += 26f;
            UiKit.Toggle(new Rect(inRect.x, y, inRect.width, 24f), "CC_Floor_ShowLocked".Translate(), ref showLocked);
            y += 28f;

            var outRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - 22f);
            var viewRect = new Rect(0f, 0f, outRect.width - 16f, contentHeight);
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            float cy = 0f;
            // The floor chosen now, with its material if it has one.
            if (current != null && current.MadeFromStuff)
            {
                cy += DrawMaterials(current, viewRect.width, cy) + 8f;
            }
            int hidden = 0;
            foreach (var fam in families)
            {
                if (!shownKept.TryGetValue(fam, out var shown))
                    shownKept[fam] = shown = fam.members.Where(f => f == current || ((showLocked || !Locked(f)) && (!onlyAffordable || Locked(f) || Affordable(f)))).ToList();
                if (shown.Count == 0)
                {
                    hidden++;
                    continue;
                }
                cy += DrawFamily(fam, shown, current, viewRect.width, cy) + 4f;
            }
            if (hidden > 0)
            {
                GUI.color = Faint;
                Text.Font = GameFont.Tiny;
                string note = "CC_Floor_Hidden".Translate(hidden);
                float h = Text.CalcHeight(note, viewRect.width);
                Widgets.Label(new Rect(0f, cy + 2f, viewRect.width, h), note);
                cy += h + 6f;
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }
            contentHeight = Mathf.Max(cy, 40f);
            Widgets.EndScrollView();

            GUI.color = Faint;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inRect.x, inRect.yMax - 20f, inRect.width, 20f), "CC_Floor_Hint".Translate());
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
        }

        /// <summary>The material row for a floor made of wood, stone or metal: every allowed material, stock first.</summary>
        // The chosen floor's material row (its material, the choices in stock order and their chips), kept with the rest.
        private TerrainDef materialsFor;
        private ThingDef materialsChosen;
        private List<ThingDef> materialsOptions;
        private List<PlanningUi.Chip> materialsChips;
        private float materialsAt = -1f;
        private readonly Dictionary<Family, List<PlanningUi.Chip>> chipsKept = new Dictionary<Family, List<PlanningUi.Chip>>();

        private float DrawMaterials(TerrainDef floor, float width, float y)
        {
            int need = floor.CostStuffCount * area;
            if (materialsFor != floor || materialsOptions == null || materialsAt != keptAt)
            {
                materialsFor = floor;
                materialsAt = keptAt;
                materialsChosen = cfg.FloorStuff(floor, map, area);
                var picked = materialsChosen;
                materialsOptions = Avail.AllowedStuffs(floor)
                    .Where(s => MaterialPicker.Allowed(s, MaterialUse.Floor) && (s == picked || !onlyAffordable || Have(s) >= need))
                    .OrderByDescending(s => Have(s))
                    .ThenBy(s => s.label)
                    .ToList();
                // Each material by its own icon (granite blocks, steel, any mod's), what the colony has of it after its name.
                materialsChips = materialsOptions.Select(s => new PlanningUi.Chip(s, s.LabelAsStuff.CapitalizeFirst(), "CC_UiPlan_Here".Translate(Have(s)).Resolve(),
                    TipOf(floor, s), null, Have(s) < need) { lit = s == picked }).ToList();
            }
            var chosen = materialsChosen;
            var options = materialsOptions;
            const float iconSize = 36f;
            float textX = iconSize + 8f;
            float textW = width - textX;
            float chipsH = ChipsHeight(materialsChips, textW);
            float h = 48f + chipsH;
            var row = new Rect(0f, y, width, h);
            Widgets.DrawBoxSolid(row, ChosenFill);
            Widgets.DefIcon(new Rect(4f, y + 4f, iconSize, iconSize), floor, chosen);
            Widgets.Label(new Rect(textX, y + 2f, textW, 24f), "CC_Floor_MaterialOf".Translate(GenLabel.ThingLabel(floor, chosen).CapitalizeFirst()));
            GUI.color = Faint;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(textX, y + 22f, textW, 20f), options.Count > 0 ? "CC_Floor_MaterialHint".Translate(need).ToString() : "CC_Floor_NoMaterial".Translate().ToString());
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            var spots = ChipSpots(materialsChips, textW);
            for (int i = 0; i < options.Count; i++)
                if (PlanningUi.ChipButton(textX + spots[i].x, y + 44f + spots[i].row * (PlanningUi.ChipH + 4f), materialsChips[i], out _, textW) && options[i] != chosen)
                    cfg.PickFloorStuff(options[i]);
            return h;
        }

        /// <summary>The designs of a family as chips: each floor's own picture in the material it would take, its name; kept with the rest.</summary>
        private List<PlanningUi.Chip> FamilyChips(Family fam, List<TerrainDef> shown, TerrainDef current)
        {
            if (chipsKept.TryGetValue(fam, out var list)) return list;
            list = shown.Select(f => new PlanningUi.Chip(f, fam.shortLabels[f], null, TipOf(f, StuffFor(f)), StuffFor(f), !Locked(f) && !Affordable(f))
                { lit = f == current, dim = Locked(f) }).ToList();
            chipsKept[fam] = list;
            return list;
        }

        /// <summary>Where chips sit in rows across a width (as <see cref="PlanningUi.Chips"/> lays them).</summary>
        private static List<(int row, float x)> ChipSpots(List<PlanningUi.Chip> chips, float width)
        {
            var widths = chips.Select(c => PlanningUi.ChipWidth(c, width)).ToList();
            return PlanningLooksMath.ChipRows(widths, width, 4f, out _);
        }

        private float DrawFamily(Family fam, List<TerrainDef> shown, TerrainDef current, float width, float y)
        {
            bool hasCurrent = current != null && fam.members.Contains(current);
            var rep = hasCurrent ? current : shown[0];
            const float iconSize = 36f;
            float textX = iconSize + 8f;
            float textW = width - textX;

            // Chips for families with several designs; a whole-row click for the rest.
            bool chips = fam.members.Count > 1;
            var designs = chips ? FamilyChips(fam, shown, current) : null;
            float chipsHeight = chips ? ChipsHeight(designs, textW) : 0f;
            float h = Mathf.Max(iconSize + 8f, 46f + chipsHeight);
            var row = new Rect(0f, y, width, h);
            if (hasCurrent) Widgets.DrawBoxSolid(row, ChosenFill);
            else Widgets.DrawLightHighlight(row);
            UiKit.RowHover(row);

            Widgets.DefIcon(new Rect(4f, y + 4f, iconSize, iconSize), rep, StuffFor(rep));
            string title = fam.label.CapitalizeFirst();
            if (fam.members.Any(m => m.MadeFromStuff)) title += "  " + "CC_Floor_HasMaterials".Translate();
            Widgets.Label(new Rect(textX, y + 2f, textW, 24f), title);
            GUI.color = Faint;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(textX, y + 22f, textW, 20f), StatsOf(rep, StuffFor(rep)));
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            if (chips)
            {
                var spots = ChipSpots(designs, textW);
                for (int i = 0; i < shown.Count; i++)
                {
                    var f = shown[i];
                    if (PlanningUi.ChipButton(textX + spots[i].x, y + 44f + spots[i].row * (PlanningUi.ChipH + 4f), designs[i], out _, textW, !Locked(f))) Pick(f, !f.MadeFromStuff);
                }
            }
            else
            {
                var f = shown[0];
                bool locked = Locked(f);
                string flag = locked ? "CC_Floor_Locked".Translate().ToString() : !Affordable(f) ? "CC_Floor_Short".Translate().ToString() : null;
                // Still to research, or short of material, as a pill at the row's end.
                if (flag != null) UiKit.Pill(width - 4f - Mathf.Min(UiKit.PillWidth(flag, null, locked ? LockedColor : Short), 130f), y + 5f, flag, locked ? LockedColor : Short, null, null, 130f);
                TooltipHandler.TipRegion(row, TipOf(f, StuffFor(f)));
                if (!locked && Widgets.ButtonInvisible(row)) Pick(f, !f.MadeFromStuff);
            }
            return h;
        }

        /// <summary>The height chips take in rows across the width, with the gap under the last row.</summary>
        private static float ChipsHeight(List<PlanningUi.Chip> chips, float width) =>
            chips == null || chips.Count == 0 ? 0f : PlanningUi.ChipsHeight(chips, width, width) + 4f;

        /// <summary>A quick pick as a chip (the floor's own picture when it has one), gold-edged when it is the one in use.</summary>
        private static bool QuickButton(ref float x, float y, string label, bool active, TerrainDef floor)
        {
            var chip = new PlanningUi.Chip(floor, label) { lit = active };
            bool clicked = PlanningUi.ChipButton(x, y + 2f, chip, out float w, 260f);
            x += w + 6f;
            return clicked;
        }

        /// <summary>Chooses a floor. One that comes in several materials keeps the window open so the material can be picked.</summary>
        private void Pick(TerrainDef f, bool close)
        {
            cfg.floorChosen = true;
            cfg.floor = f;
            if (f != null && f.MadeFromStuff && cfg.floorStuff != null && !Avail.StuffAllowed(f, cfg.floorStuff)) cfg.floorStuff = null;
            cfg.Changed();
            if (close) Close();
            else scroll = Vector2.zero;
        }

        private static string Stats(TerrainDef f, ThingDef stuff)
        {
            var parts = new List<string>();
            float beauty = f.GetStatValueAbstract(StatDefOf.Beauty, stuff);
            float clean = f.GetStatValueAbstract(StatDefOf.Cleanliness, stuff);
            if (beauty != 0f) parts.Add("CC_Floor_Beauty".Translate(beauty.ToStringByStyle(ToStringStyle.FloatMaxOne, ToStringNumberSense.Offset)));
            if (clean != 0f) parts.Add("CC_Floor_Clean".Translate(clean.ToStringByStyle(ToStringStyle.FloatMaxOne, ToStringNumberSense.Offset)));
            float work = f.GetStatValueAbstract(StatDefOf.WorkToBuild, stuff);
            parts.Add(work <= 300f ? "CC_Floor_Quick".Translate() : work >= 1500f ? "CC_Floor_Slow".Translate() : "CC_Floor_Medium".Translate());
            return string.Join("  ·  ", parts);
        }

        private string Tip(TerrainDef f, ThingDef stuff)
        {
            var lines = new List<string> { GenLabel.ThingLabel(f, stuff).CapitalizeFirst() };
            if (!f.description.NullOrEmpty()) lines.Add(f.description);
            if (Locked(f))
            {
                var missing = f.researchPrerequisites?.Where(r => !r.IsFinished).Select(r => r.LabelCap.ToString()).ToList();
                lines.Add("");
                lines.Add(missing != null && missing.Count > 0 ? "CC_Floor_NeedsResearch".Translate(string.Join(", ", missing)).ToString() : "CC_Floor_CantBuild".Translate().ToString());
            }
            if (f.MadeFromStuff && stuff == null) return string.Join("\n", lines);
            var cost = f.CostListAdjusted(stuff, false);
            if (cost.Count > 0)
            {
                lines.Add("");
                foreach (var c in cost)
                    lines.Add("CC_Floor_CostLine".Translate(c.count * area, c.thingDef.label, Have(c.thingDef)));
            }
            return string.Join("\n", lines);
        }

        // ---------------- Families ----------------

        private static List<Family> BuildFamilies(List<TerrainDef> floors, Map map)
        {
            // Designs the game groups in one Architect dropdown belong together; so do floors without a dropdown
            // whose labels differ only in their first word ("granite tile", "marble tile"; "oak plank floor", ...).
            string Key(TerrainDef f)
            {
                if (f.designatorDropdown != null) return "dd:" + f.designatorDropdown.defName;
                string stem = Stem(f.label);
                if (stem != null && floors.Count(o => o.designatorDropdown == null && Stem(o.label) == stem) > 1) return "stem:" + stem;
                return "floor:" + f.defName;
            }
            var result = new List<Family>();
            foreach (var group in floors.GroupBy(Key))
            {
                var members = group
                    .OrderByDescending(f => Avail.CanBuild(f, map) ? 1 : 0)
                    .ThenByDescending(f => Stock(f, map))
                    .ThenBy(f => f.label)
                    .ToList();
                var fam = new Family { members = members, shortLabels = new Dictionary<TerrainDef, string>() };
                if (members.Count == 1)
                {
                    fam.label = members[0].label;
                    fam.shortLabels[members[0]] = members[0].LabelCap;
                }
                else
                {
                    var dd = members[0].designatorDropdown;
                    string suffix = CommonSuffix(members.Select(m => m.label).ToList());
                    fam.label = dd != null && !dd.label.NullOrEmpty() ? dd.label : !suffix.NullOrEmpty() ? suffix : members[0].label;
                    foreach (var m in members)
                    {
                        string s = m.label;
                        if (!suffix.NullOrEmpty() && s.Length > suffix.Length && s.EndsWith(suffix)) s = s.Substring(0, s.Length - suffix.Length).Trim();
                        fam.shortLabels[m] = s.CapitalizeFirst();
                    }
                    // Two designs that would read the same: fall back to their full labels.
                    if (fam.shortLabels.Values.Distinct().Count() < members.Count)
                        foreach (var m in members) fam.shortLabels[m] = m.LabelCap;
                }
                result.Add(fam);
            }
            return result
                .OrderByDescending(f => f.members.Any(m => Avail.CanBuild(m, map)) ? 1 : 0)
                .ThenBy(f => f.members.Min(m => m.GetStatValueAbstract(StatDefOf.WorkToBuild)))
                .ThenBy(f => f.label)
                .ToList();
        }

        /// <summary>How many rooms' worth of the scarcest material is in stock (best material for floors made of one).</summary>
        private static int Stock(TerrainDef f, Map map)
        {
            var stuff = f.MadeFromStuff ? MaterialPicker.Pick(f, map, 1, MaterialUse.Floor) : null;
            if (f.MadeFromStuff && stuff == null) return 0;
            return f.CostListAdjusted(stuff, false).Select(c => MaterialCounts.Have(map, c.thingDef) / Mathf.Max(1, c.count)).DefaultIfEmpty(int.MaxValue).Min();
        }

        /// <summary>The label without its first word, if what's left is specific enough to group by ("tile" yes, "floor" no).</summary>
        private static string Stem(string label)
        {
            if (label.NullOrEmpty()) return null;
            var words = label.ToLowerInvariant().Split(' ');
            if (words.Length < 2) return null;
            string stem = string.Join(" ", words.Skip(1));
            return stem == "floor" || stem == "floors" || stem == "flooring" ? null : stem;
        }

        /// <summary>The words all labels end with: "granite tile" + "marble tile" give "tile".</summary>
        private static string CommonSuffix(List<string> labels)
        {
            var split = labels.Select(l => (l ?? "").Split(' ')).ToList();
            int n = split.Min(s => s.Length);
            int k = 0;
            while (k < n)
            {
                string word = split[0][split[0].Length - 1 - k];
                if (!split.All(s => s[s.Length - 1 - k] == word)) break;
                k++;
            }
            // Keep at least one distinguishing word in every label.
            if (k == 0 || split.Any(s => s.Length <= k)) return "";
            return string.Join(" ", split[0].Skip(split[0].Length - k));
        }
    }
}
