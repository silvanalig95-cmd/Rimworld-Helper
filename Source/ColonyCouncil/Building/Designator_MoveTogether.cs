using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// The group held to be moved together (<see cref="GroupMove"/>): it follows the mouse as the game's own ghosts, each
    /// piece green where it fits and red where it doesn't, by the game's placing check; Q and E (the game's rotate keys),
    /// the rotate buttons and the mouse wheel turn it as a whole about its middle; a click places the game's reinstall
    /// orders for what fits; a right-click or Escape lets it go (the game's own handling of a designator).
    /// </summary>
    public class Designator_MoveTogether : Designator
    {
        private static readonly Color WasColor = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color LineColor = new Color(1f, 1f, 1f, 0.5f);

        private readonly List<GroupPiece> pieces;
        private readonly Map home;
        private readonly int midX, midZ;
        /// <summary>The cells the group covers where it stands, drawn faintly while it is held.</summary>
        private readonly List<IntVec3> was = new List<IntVec3>();
        private readonly int picked, along;

        /// <summary>Quarter turns clockwise from how the group stands.</summary>
        public int quarters;

        private float lastWheelAt = -10f;
        private GroupPlan plan;
        private IntVec3 planAt = IntVec3.Invalid;
        private int planQ;
        private float planTime;

        /// <summary>How often the held group's fit is looked at again while the mouse rests on one cell, in real seconds.</summary>
        private const float LookAgainSeconds = 0.5f;

        /// <summary>The group being held now, or null.</summary>
        public static Designator_MoveTogether Held => Find.DesignatorManager?.SelectedDesignator as Designator_MoveTogether;

        public Designator_MoveTogether(List<GroupPiece> pieces, Map map)
        {
            this.pieces = pieces ?? new List<GroupPiece>();
            home = map;
            useMouseIcon = true;
            icon = TexCommand.Install;
            soundSucceeded = SoundDefOf.Designate_PlaceBuilding;
            var boxes = this.pieces.Select(p => p.at.Covers).ToList();
            GroupMoveMath.Middle(boxes, out midX, out midZ);
            var cells = new HashSet<IntVec3>();
            foreach (var p in this.pieces)
                if (p.thing != null && p.thing.Spawned)
                    foreach (var c in p.thing.OccupiedRect())
                        cells.Add(c);
            was.AddRange(cells);
            picked = this.pieces.Count(p => p.picked);
            along = this.pieces.Count - picked;
        }

        public override string Label => "CC_GroupMove_Label".Translate();
        public override string Desc => "CC_GroupMove_Desc".Translate();

        /// <summary>Picks up what is selected (and what stands or hangs on it) and holds it at the mouse.</summary>
        public static void Begin()
        {
            var map = Find.CurrentMap;
            if (map == null) return;
            var pieces = GroupMove.Pick(Find.Selector.SelectedObjects, map);
            if (pieces.Count == 0) return;
            Find.DesignatorManager.Select(new Designator_MoveTogether(pieces, map));
        }

        public override bool CanRemainSelected() =>
            home != null && Find.CurrentMap == home && pieces.Any(p => p.thing != null && !p.thing.Destroyed && p.thing.Spawned && p.thing.Map == home);

        // ---------------- Turning ----------------

        public void Turn(int dir)
        {
            if (dir == 0) return;
            quarters = GroupMoveMath.Norm(quarters + dir);
            plan = null;
            SoundDefOf.DragSlider.PlayOneShotOnCamera();
        }

        /// <summary>The mouse wheel while the group is held (Building/GroupMovePatches.cs): it turns the group, never the camera's zoom.</summary>
        public void Wheel(float deltaY)
        {
            float now = Time.realtimeSinceStartup;
            int dir = GroupMoveMath.WheelTurn(deltaY, now, lastWheelAt);
            if (dir == 0) return;
            lastWheelAt = now;
            Turn(dir);
        }

        public override void SelectedProcessInput(Event ev)
        {
            base.SelectedProcessInput(ev);
            int dir = RotateControls.FromKeys();
            if (dir != 0) Turn(dir);
        }

        public override void DoExtraGuiControls(float leftX, float bottomY) => RotateControls.Draw(leftX, bottomY, Turn);

        // ---------------- Where it goes ----------------

        /// <summary>The group put down at the cell, looked at again when the cell or the turn changes, or after a moment.</summary>
        private GroupPlan PlanAt(IntVec3 c, bool fresh)
        {
            float now = Time.realtimeSinceStartup;
            if (!fresh && plan != null && planAt == c && planQ == quarters && now - planTime < LookAgainSeconds && now >= planTime) return plan;
            try
            {
                plan = GroupMove.Plan(pieces, midX, midZ, c, quarters, home);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving together: where the group goes", e);
                plan = new GroupPlan { at = c, quarters = quarters };
            }
            planAt = c;
            planQ = quarters;
            planTime = now;
            return plan;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (home == null || !c.InBounds(home)) return false;
            var p = PlanAt(c, false);
            if (p.Moving > 0) return true;
            if (p.targets.Count > 0 && p.targets.All(t => t.fits && t.unmoved)) return "CC_GroupMove_Why_Already".Translate().CapitalizeFirst();
            string why = GroupMoveMath.Commonest(p.targets.Where(t => !t.fits).Select(t => t.why).ToList(), out _, out _);
            return "CC_GroupMove_DoneNone".Translate(why.NullOrEmpty() ? "CC_GroupMove_Why_Cannot".Translate().Resolve() : why).Resolve().CapitalizeFirst();
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            var p = PlanAt(c, true);
            GroupMove.Carry(p, home);
            plan = null;
        }

        /// <summary>One click puts the group down: the orders are placed, and the hand is free again.</summary>
        protected override void FinalizeDesignationSucceeded()
        {
            base.FinalizeDesignationSucceeded();
            Find.DesignatorManager.Deselect();
        }

        // ---------------- Drawing ----------------

        public override void SelectedUpdate()
        {
            base.SelectedUpdate();
            var c = UI.MouseCell();
            if (home == null || Find.CurrentMap != home || !c.InBounds(home)) return;
            var p = PlanAt(c, false);
            if (was.Count > 0) GenDraw.DrawFieldEdges(was, WasColor);
            foreach (var t in p.targets)
            {
                var b = t.piece.thing;
                if (b == null || (t.fits && t.unmoved)) continue;
                DrawGhost(b.def, b.Stuff, t.cell, t.rot, t.fits ? Designator_Place.CanPlaceColor : Designator_Place.CannotPlaceColor);
            }
            var from = new IntVec3(midX, 0, midZ);
            if (from != c && from.InBounds(home)) GenDraw.DrawLineBetween(from.ToVector3Shifted(), c.ToVector3Shifted(), SimpleColor.White, 0.12f);
        }

        private static void DrawGhost(ThingDef def, ThingDef stuff, IntVec3 cell, Rot4 rot, Color col)
        {
            try
            {
                GhostDrawer.DrawGhostThing(cell, rot, def, def.graphic, col, AltitudeLayer.Blueprint, null, false, stuff);
            }
            catch
            {
                GenDraw.DrawFieldEdges(GenAdj.OccupiedRect(cell, rot, def.size).Cells.ToList(), col);
            }
        }

        /// <summary>The note by the mouse: what is held, how much of it fits here, why the rest doesn't, and the keys.</summary>
        public override void DrawMouseAttachments()
        {
            var c = UI.MouseCell();
            if (home == null || Find.CurrentMap != home || !c.InBounds(home))
            {
                base.DrawMouseAttachments();
                return;
            }
            try
            {
                GroupMoveNote.Draw(PlanAt(c, false), picked, along, quarters, Event.current.mousePosition);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("moving together: the note by the mouse", e);
            }
        }
    }

    /// <summary>The note beside the mouse while a group is held: a small card in Rimfolk's look.</summary>
    public static class GroupMoveNote
    {
        private const float Width = 300f, Pad = 8f, RowH = 20f, IconSize = 18f, MaxReasons = 3;

        public static void Draw(GroupPlan plan, int picked, int along, int quarters, Vector2 mouse)
        {
            if (plan == null) return;
            int fit = plan.targets.Count(t => t.fits);
            int wont = plan.targets.Count - fit;
            var reasons = GroupMoveMath.Grouped(plan.targets.Where(t => !t.fits).Select(t => t.why).ToList(), (int)MaxReasons);
            string keys = "CC_GroupMove_Note_Keys".Translate(KeyBindingDefOf.Designator_RotateLeft.MainKeyLabel, KeyBindingDefOf.Designator_RotateRight.MainKeyLabel).Resolve();
            Text.Font = GameFont.Tiny;
            float keysH = Text.CalcHeight(keys, Width - 2 * Pad);
            float h = Pad + 24f + RowH + 4f + UiKit.PillHeight + 4f + reasons.Count * RowH + 4f + keysH + Pad;
            var r = new Rect(mouse.x + 26f, mouse.y + 10f, Width, h);
            if (r.xMax > UI.screenWidth - 4f) r.x = mouse.x - Width - 16f;
            if (r.yMax > UI.screenHeight - 4f) r.y = UI.screenHeight - 4f - h;
            if (UiKit.OwnLook) UiKit.RoundBox(r, UiKit.Panel, UiKit.Edge, SkinMath.RadiusCard);
            else Widgets.DrawWindowBackground(r);
            float x = r.x + Pad, y = r.y + Pad, w = r.width - 2 * Pad;

            // The game's own reinstall icon, and what this is.
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x, y + 1f, 22f, 22f), TexCommand.Install, ScaleMode.ScaleToFit);
            UiKit.LabelFit(new Rect(x + 28f, y, w - 28f, 24f), "CC_GroupMove_Label".Translate().CapitalizeFirst(), UiKit.Ink, GameFont.Small);
            y += 24f;
            string held = along > 0 ? "CC_GroupMove_Note_PickedAlong".Translate(picked, along).Resolve() : "CC_GroupMove_Note_Picked".Translate(picked).Resolve();
            UiKit.LabelFit(new Rect(x, y, w, RowH), held, UiKit.Faint, GameFont.Tiny);
            y += RowH + 4f;

            // How much of it fits here, as pills.
            float px = x;
            px += UiKit.Pill(px, y, "CC_GroupMove_Note_Fit".Translate(fit).Resolve(), UiKit.Warm) + 4f;
            if (wont > 0) px += UiKit.Pill(px, y, "CC_GroupMove_Note_WontFit".Translate(wont).Resolve(), UiKit.Sour) + 4f;
            if (GroupMoveMath.Norm(quarters) != 0) UiKit.Pill(px, y, "CC_GroupMove_Note_Turned".Translate(GroupMoveMath.Degrees(quarters)).Resolve(), UiKit.Cool, null, null, x + w - px);
            y += UiKit.PillHeight + 4f;

            // Why the rest doesn't, each with the icon of a piece that stays for it.
            foreach (var (why, count) in reasons)
            {
                var one = plan.targets.FirstOrDefault(t => !t.fits && (t.why ?? "") == why)?.piece.thing;
                var iconRect = new Rect(x, y + 1f, IconSize, IconSize);
                if (one == null || !PlanningUi.DefIcon(iconRect, one.def, one.Stuff)) UiKit.Icon(iconRect, TexCommand.Install, UiKit.Sour);
                string line = count > 1 ? "CC_GroupMove_Note_Reason_Many".Translate(count, why).Resolve() : why.CapitalizeFirst();
                UiKit.LabelFit(new Rect(x + IconSize + 6f, y, w - IconSize - 6f, RowH), line, UiKit.Ink, GameFont.Tiny);
                y += RowH;
            }
            y += 4f;

            // The keys.
            Text.Font = GameFont.Tiny;
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(x, y, w, keysH), keys);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }
    }

    /// <summary>
    /// The "Move together" button, shown once for everything selected (on the first piece that can be moved), with how
    /// many are selected in its corner, and a key of its own in Options, Keyboard ("Rimfolk"), set by the player.
    /// </summary>
    public class Command_MoveTogether : Command_Action
    {
        public int count;

        public override string TopRightLabel => count > 1 ? count.ToString() : null;
    }
}
