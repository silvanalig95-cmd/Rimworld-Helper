using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>
    /// "Rearrange a room": click a built room to see where the council would put its furniture, then say go. While
    /// the window is open the new places show on the map as green outlines, what stays in grey; the moves are
    /// carried out by the game's own reinstall orders (<see cref="RoomRearranger"/>).
    /// </summary>
    public class Designator_RearrangeRoom : Designator
    {
        private static readonly Color Outline = new Color(0.55f, 0.85f, 1f);
        private static readonly Color MoveColor = new Color(0.45f, 0.9f, 0.5f, 0.6f);
        private static readonly Color FromColor = new Color(0.9f, 0.6f, 0.3f, 0.5f);
        private static readonly Color StayColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        private static readonly Color ConduitColor = new Color(1f, 0.85f, 0.3f, 0.7f);

        /// <summary>The room looked over, while its window is open.</summary>
        public RearrangePlan plan;
        /// <summary>
        /// The window's knobs for the room looked over (the aisles, how firmly furniture keeps its place). Rooms aren't
        /// kept in the save, so they last while the window is used for this room and start as usual for the next.
        /// </summary>
        public RoomArrangeMath.Tuning tuning = new RoomArrangeMath.Tuning();
        /// <summary>The piece under the mouse in the window, drawn in full on the map with its name.</summary>
        public RearrangePiece hovered;
        private int hoveredFrame = -10;

        public void Hover(RearrangePiece p)
        {
            hovered = p;
            hoveredFrame = Time.frameCount;
        }

        private RearrangePiece Hovered => Time.frameCount - hoveredFrame < 3 ? hovered : null;

        public Designator_RearrangeRoom()
        {
            useMouseIcon = true;
            icon = Icons.Rearrange ?? Icons.Rooms;
            soundSucceeded = SoundDefOf.Designate_PlanAdd;
        }

        public override string Label => "CC_Rearr_Button".Translate();
        public override string Desc => "CC_Rearr_Desc".Translate();

        public static void Begin()
        {
            if (Find.CurrentMap == null) return;
            Pages.LeaveForMap();
            Find.DesignatorManager.Select(new Designator_RearrangeRoom());
            Messages.Message("CC_Rearr_PickRoom".Translate(), MessageTypeDefOf.SilentInput, false);
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (!c.InBounds(Map)) return false;
            return RoomRearranger.CanDo(c.GetRoom(Map));
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            var room = c.GetRoom(Map);
            if (!RoomRearranger.CanDo(room).Accepted) return;
            // Another room: its knobs start as usual.
            tuning = new RoomArrangeMath.Tuning();
            Look(room, Window_Rearrange.MoveStocked);
        }

        /// <summary>Looks the room over (again, with other choices) and opens or refreshes the window.</summary>
        public void Look(Room room, bool moveStocked)
        {
            try
            {
                plan = RoomRearranger.Survey(room, moveStocked, tuning);
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("looking a room over", e);
                plan = null;
            }
            if (plan == null)
            {
                Messages.Message("CC_Rearr_NotARoom".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Window_Rearrange.OpenFor(this);
        }

        /// <summary>The room looked over, found again from its cells (rooms are rebuilt as the map changes).</summary>
        public Room RoomNow()
        {
            if (plan == null || plan.map == null || Find.CurrentMap != plan.map) return null;
            foreach (var c in plan.cells)
            {
                var room = c.GetRoom(plan.map);
                if (room != null && RoomRearranger.CanDo(room).Accepted) return room;
            }
            return null;
        }

        public void Go()
        {
            if (plan == null) return;
            RoomRearranger.Apply(plan);
            plan = null;
            Find.DesignatorManager.Deselect();
        }

        public override void Deselected()
        {
            base.Deselected();
            Window_Rearrange.CloseFor(this);
        }

        public override void SelectedUpdate()
        {
            base.SelectedUpdate();
            var map = Find.CurrentMap;
            if (map == null) return;
            if (plan == null || plan.map != map)
            {
                var c = UI.MouseCell();
                if (!c.InBounds(map)) return;
                var room = c.GetRoom(map);
                if (room == null || room.PsychologicallyOutdoors || room.CellCount > 600) return;
                GenDraw.DrawFieldEdges(room.Cells.ToList(), RoomRearranger.CanDo(room).Accepted ? Outline : Color.red);
                return;
            }
            GenDraw.DrawFieldEdges(plan.cells, Outline);
            var hov = Hovered;
            foreach (var p in plan.pieces)
            {
                if (p.thing == null) continue;
                bool bright = p == hov;
                if (p.Moves)
                {
                    var from = p.thing.OccupiedRect();
                    GenDraw.DrawFieldEdges(from.Cells.ToList(), bright ? Color.white : FromColor);
                    DrawGhost(p.thing.def, p.thing.Stuff, p.to, p.toRot, bright ? new Color(0.6f, 1f, 0.65f, 0.95f) : MoveColor);
                    // The way it goes: a line from where it stands to where it will.
                    var toRect = GenAdj.OccupiedRect(p.to, p.toRot, p.thing.def.size);
                    GenDraw.DrawLineBetween(from.CenterVector3, toRect.CenterVector3, bright ? SimpleColor.White : SimpleColor.Green, bright ? 0.3f : 0.12f);
                }
                else if (p.Stays) GenDraw.DrawFieldEdges(p.thing.OccupiedRect().Cells.ToList(), bright ? Color.white : StayColor);
            }
            if (plan.layConduits)
                foreach (var p in plan.pieces)
                    if (p.Moves && p.losesPower && p.conduits.Count > 0) GenDraw.DrawFieldEdges(p.conduits, ConduitColor);
        }

        /// <summary>The hovered piece's name over its new place (or where it stays), and the tool's own label at the mouse.</summary>
        public override void DrawMouseAttachments()
        {
            base.DrawMouseAttachments();
            var p = Hovered;
            if (p?.thing == null || plan?.map == null || Find.CameraDriver.CurrentZoom > CameraZoomRange.Far) return;
            var at = p.Moves ? p.to : p.thing.Position;
            if (!at.InBounds(plan.map)) return;
            GenMapUI.DrawThingLabel(at.ToVector3Shifted().MapToUIPosition(), p.thing.LabelCap, Color.white);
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
    }

    /// <summary>
    /// What the council would move, what stays and why, and the button to go ahead. In Rimfolk's frame (key "Rearrange"),
    /// opening first at the screen's right as before.
    /// </summary>
    public class Window_Rearrange : FramedWindow
    {
        private readonly Designator_RearrangeRoom des;
        private Vector2 scroll;
        private float height = 400f;

        /// <summary>Shelves and stores with goods in them are moved too. Remembered for the session.</summary>
        public static bool MoveStocked;

        private const float Width = 460f, BottomH = 40f, KnobLabelW = 150f;

        /// <summary>The aisle choices, in the order of RoomArrangeMath's AisleAsNeeded, AisleOne, AisleTwo.</summary>
        private static readonly string[] AisleNames = { "Needed", "One", "Two" };
        /// <summary>The keep choices and their weights.</summary>
        private static readonly string[] KeepNames = { "Light", "Usual", "Firm" };
        private static readonly float[] Keeps = { RoomArrangeMath.KeepLight, RoomArrangeMath.KeepUsual, RoomArrangeMath.KeepFirm };

        private static int KeepIndex(float keep)
        {
            int best = 1;
            for (int i = 0; i < Keeps.Length; i++)
                if (Mathf.Abs(Keeps[i] - keep) < Mathf.Abs(Keeps[best] - keep)) best = i;
            return best;
        }

        /// <summary>One knob: its label and a row of choices, the chosen one gold-edged. Returns the choice, clicked or as it was.</summary>
        private static int Knob(float x, float y, float width, string labelKey, string prefix, string[] names, int chosen)
        {
            var lr = new Rect(x, y, KnobLabelW, 26f);
            UiKit.LabelFit(lr, labelKey.Translate(), UiKit.Ink);
            TooltipHandler.TipRegion(lr, (labelKey + "Tip").Translate());
            float bw = (width - KnobLabelW - 4f * (names.Length - 1)) / names.Length;
            int result = chosen;
            for (int i = 0; i < names.Length; i++)
            {
                var r = new Rect(x + KnobLabelW + i * (bw + 4f), y, bw, 26f);
                bool on = i == chosen;
                UiKit.Card(r, null, on);
                if (on) Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - 2f, r.width, 2f), UiKit.Gold);
                UiKit.LabelFit(new Rect(r.x + 4f, r.y, r.width - 8f, r.height), (prefix + names[i]).Translate(), on ? UiKit.Gold : UiKit.Ink, GameFont.Small, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(r, (prefix + names[i] + "_Tip").Translate());
                if (!on && Widgets.ButtonInvisible(r))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    result = i;
                }
            }
            return result;
        }

        public static void OpenFor(Designator_RearrangeRoom des)
        {
            var existing = Find.WindowStack.WindowOfType<Window_Rearrange>();
            if (existing != null)
            {
                if (existing.des == des) return;
                existing.Close(false);
            }
            Find.WindowStack.Add(new Window_Rearrange(des));
        }

        public static void CloseFor(Designator_RearrangeRoom des)
        {
            var existing = Find.WindowStack.WindowOfType<Window_Rearrange>();
            if (existing != null && existing.des == des) existing.Close(false);
        }

        protected override string FrameTitle => des.plan == null ? "" : "CC_Rearr_Title".Translate(des.plan.roomLabel).Resolve();

        protected override Texture2D FrameIcon => Icons.Rooms;

        public Window_Rearrange(Designator_RearrangeRoom des) : base("Rearrange")
        {
            this.des = des;
            layer = WindowLayer.GameUI;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            forcePause = false;
            draggable = true;
            soundAppear = null;
            closeOnAccept = false;
        }

        protected override float UnframedMargin => 10f;

        public override Vector2 InitialSize => new Vector2(Width, Mathf.Min(560f, UI.screenHeight - 120f));

        protected override bool OwnFirstPlace => true;

        protected override void PlaceUnframed()
        {
            var size = InitialSize;
            windowRect = new Rect(UI.screenWidth - size.x - 20f, 80f, size.x, size.y).Rounded();
        }

        public override void PostClose()
        {
            base.PostClose();
            if (Find.DesignatorManager.SelectedDesignator == des) Find.DesignatorManager.Deselect();
        }

        protected override void DoFramedContents(Rect inRect)
        {
            var plan = des.plan;
            if (plan == null)
            {
                Close(false);
                return;
            }
            float y = inRect.y;
            // The title, unless the frame has it in its bar.
            if (!TitleInBar)
            {
                UiKit.Icon(new Rect(inRect.x, y + 2f, 24f, 24f), Icons.Rooms, UiKit.Gold);
                UiKit.LabelFit(new Rect(inRect.x + 30f, y, inRect.width - 30f, 30f), "CC_Rearr_Title".Translate(plan.roomLabel), UiKit.Ink, GameFont.Medium);
                y += 32f;
            }
            else y += 4f;
            Text.Font = GameFont.Small;
            int moves = plan.Moves, kept = plan.KeptCount, stays = plan.StayCount;
            string summary = moves == 0 && kept + stays == 0 ? "CC_Rearr_Nothing".Translate().Resolve()
                : "CC_Rearr_Summary".Translate(moves, kept, stays).Resolve();
            y += UiKit.Paragraph(inRect.x, y, inRect.width, summary, UiKit.Faint) + 6f;

            bool before = MoveStocked;
            UiKit.Toggle(new Rect(inRect.x, y, inRect.width, 24f), "CC_Rearr_MoveStocked".Translate(), ref MoveStocked);
            TooltipHandler.TipRegion(new Rect(inRect.x, y, inRect.width, 24f), "CC_Rearr_MoveStockedTip".Translate());
            y += 28f;
            // The room's knobs (RoomArrangeMath.Tuning): how wide the aisles are kept, how firmly furniture keeps its place.
            var t = des.tuning;
            int aisle = Knob(inRect.x, y, inRect.width, "CC_Rearr_Aisle", "CC_Rearr_Aisle_", AisleNames, t.aisle);
            y += 30f;
            int keepWas = KeepIndex(t.keep);
            int keep = Knob(inRect.x, y, inRect.width, "CC_Rearr_Keep", "CC_Rearr_Keep_", KeepNames, keepWas);
            y += 32f;
            bool turned = aisle != t.aisle || keep != keepWas;
            if (turned)
            {
                t.aisle = aisle;
                t.keep = Keeps[keep];
            }
            if (before != MoveStocked || turned)
            {
                var room = des.RoomNow();
                if (room != null) des.Look(room, MoveStocked);
                else Close(false);
                return;
            }

            var outRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - BottomH - y);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float vy = 0f;
            // How the room walks and sits, as it stands and as arranged (RoomWalkMath): each measure now and after, the after
            // in good's colour when it is better and danger's when worse; the old sentences are their tooltips.
            var walk = WalkRows(plan);
            if (walk.Count > 0)
            {
                vy += UiKit.SectionTitle(0f, vy, view.width, "CC_Rearr_Walk_Title".Translate(), Icons.Rooms, UiKit.HeaderColor) + 2f;
                PlanningUi.NowAfterHead(new Rect(6f, vy, view.width - 28f, 16f), "CC_UiPlan_Now".Translate(), "CC_UiPlan_After".Translate());
                vy += 16f;
                for (int i = 0; i < walk.Count; i++)
                {
                    var w = walk[i];
                    var line = new Rect(6f, vy, view.width - 28f, 22f);
                    UiKit.Zebra(new Rect(0f, vy, view.width, 22f), i);
                    PlanningUi.NowAfter(line, w.label, w.now, w.after, w.better, w.tip);
                    vy += 22f;
                }
                if (plan.after != null && !plan.after.doorsJoined)
                    vy += 4f + UiKit.Paragraph(6f, vy + 4f, view.width - 12f, "CC_Rearr_Walk_Cut".Translate(), UiKit.Warn);
                vy += 8f;
            }
            var unpowered = plan.Unpowered.ToList();
            if (unpowered.Count > 0)
            {
                // The pieces left without power by their own pictures, as chips, under what that means.
                vy += UiKit.SectionTitle(0f, vy, view.width, "CC_Rearr_Mind".Translate(), Icons.Warning, UiKit.Warn) + 2f;
                vy += UiKit.Paragraph(6f, vy, view.width - 12f, "CC_UiPlan_Unpowered".Translate(unpowered.Count), UiKit.Warn) + 4f;
                vy += PlanningUi.Chips(6f, vy, view.width - 12f, UnpoweredChips(plan, unpowered), 220f) + 6f;
                int conduits = plan.ConduitCount;
                var lay = new Rect(6f, vy, view.width - 12f, 24f);
                if (conduits > 0)
                {
                    UiKit.Toggle(lay, "CC_Rearr_LayConduits".Translate(conduits), ref plan.layConduits);
                    TooltipHandler.TipRegion(lay, "CC_Rearr_LayConduitsTip".Translate());
                }
                else UiKit.Paragraph(6f, vy, view.width - 12f, "CC_Rearr_NoConduitRun".Translate(), UiKit.Faint);
                vy += 30f;
            }
            vy += UiKit.SectionTitle(0f, vy, view.width, "CC_Rearr_Moving".Translate(moves), null, UiKit.HeaderColor) + 2f;
            if (moves == 0) vy += UiKit.Paragraph(6f, vy, view.width - 12f, "CC_Rearr_NoMoves".Translate(), UiKit.Dim) + 6f;
            foreach (var p in plan.Moving) vy += Row(vy, view.width, p, UiKit.Good, plan.map) + 2f;
            vy += 8f;
            var staying = plan.Staying.ToList();
            if (staying.Count > 0)
            {
                vy += UiKit.SectionTitle(0f, vy, view.width, "CC_Rearr_Staying".Translate(staying.Count), null, UiKit.HeaderColor) + 2f;
                foreach (var p in staying) vy += Row(vy, view.width, p, UiKit.Dim, plan.map) + 2f;
                vy += 8f;
            }
            if (kept > 0) vy += UiKit.Paragraph(6f, vy, view.width - 12f, "CC_Rearr_KeptNote".Translate(kept), UiKit.Faint) + 6f;
            height = Mathf.Max(vy + 6f, 50f);
            Widgets.EndScrollView();

            // The buttons: go ahead, call off what's still under way here, cancel.
            float by = inRect.yMax - 30f;
            var queue = plan.map.GetComponent<RearrangeQueue>();
            int underWay = queue?.CountIn(plan.rect) ?? 0;
            float bw = 150f;
            string go = "CC_Rearr_Go".Translate(moves).Resolve();
            if (UiKit.Button(new Rect(inRect.x, by, bw, 30f), go, ButtonKind.Primary, moves > 0))
            {
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
                des.Go();
                Close(false);
                return;
            }
            if (underWay > 0)
            {
                var stopRect = new Rect(inRect.x + bw + 8f, by, bw, 30f);
                if (UiKit.Button(stopRect, "CC_Rearr_Stop".Translate(underWay)))
                {
                    queue.Cancel(plan.rect);
                    Messages.Message("CC_Rearr_Stopped".Translate(), MessageTypeDefOf.SilentInput, false);
                }
                TooltipHandler.TipRegion(stopRect, "CC_Rearr_StopTip".Translate());
            }
            if (UiKit.Button(new Rect(inRect.xMax - 110f, by, 110f, 30f), "CC_Rearr_Cancel".Translate())) Close(false);
        }

        private struct WalkRow
        {
            public string label, now, after, tip;
            public int better;
        }

        private static RearrangePlan walkOf, unpoweredOf;
        private static List<WalkRow> walkRows;
        private static List<PlanningUi.Chip> unpoweredChips;

        /// <summary>The measures of the room's walking, now and after, made once a plan (the conditions are the sentences').</summary>
        private static List<WalkRow> WalkRows(RearrangePlan plan)
        {
            if (walkOf == plan && walkRows != null) return walkRows;
            walkOf = plan;
            walkRows = new List<WalkRow>();
            var a = plan.before;
            var b = plan.after;
            if (a == null || b == null) return walkRows;
            var said = WalkLines(plan);
            string Said(string key) => said.FirstOrDefault(s => s.key == key).text;
            void Add(string key, string group, float now, float after, bool moreIsBetter) => walkRows.Add(new WalkRow
            {
                label = ("CC_UiPlan_Walk_" + key).Translate().Resolve(),
                now = Mathf.RoundToInt(now).ToString(),
                after = Mathf.RoundToInt(after).ToString(),
                better = PlanningLooksMath.Better(now, after, moreIsBetter),
                tip = Said(group)
            });
            if (a.narrowest > 0 || b.narrowest > 0)
            {
                Add("Narrowest", "Ways", a.narrowest, b.narrowest, true);
                Add("Squeezes", "Ways", a.squeezes, b.squeezes, false);
            }
            if (a.inWay + b.inWay + a.slowed + b.slowed > 0)
            {
                Add("InWay", "InWay", a.inWay, b.inWay, false);
                Add("Slowed", "InWay", a.slowed, b.slowed, false);
            }
            Add("DeadEnds", "Floor", a.deadEnds, b.deadEnds, false);
            Add("Lost", "Floor", a.lostFloor, b.lostFloor, false);
            Add("Open", "Floor", a.open, b.open, true);
            if (a.walk > 0f || b.walk > 0f) Add("Steps", "Steps", a.walk, b.walk, false);
            if (plan.anyLight && plan.unlitBefore + plan.unlitAfter > 0) Add("Unlit", "Light", plan.unlitBefore, plan.unlitAfter, false);
            return walkRows;
        }

        /// <summary>The pieces left without a conduit in reach as chips: each by its own picture in its material.</summary>
        private static List<PlanningUi.Chip> UnpoweredChips(RearrangePlan plan, List<RearrangePiece> pieces)
        {
            if (unpoweredOf == plan && unpoweredChips != null) return unpoweredChips;
            unpoweredOf = plan;
            unpoweredChips = pieces.Where(p => p.thing != null)
                .Select(p => new PlanningUi.Chip(p.thing.def, p.thing.LabelCap, null, p.Reason, p.thing.Stuff) { foot = UiKit.Soon }).ToList();
            return unpoweredChips;
        }

        /// <summary>What the arranging does for the walking and the floor, in a few lines of now and after (nothing when nothing changes).</summary>
        private static List<(string key, string text)> WalkLines(RearrangePlan plan)
        {
            var lines = new List<(string, string)>();
            var a = plan.before;
            var b = plan.after;
            if (a == null || b == null) return lines;
            string Pair(int now, int after) => now == after ? now.ToString() : "CC_Rearr_Walk_Change".Translate(now, after).Resolve();
            if (a.narrowest > 0 || b.narrowest > 0)
                lines.Add(("Ways", "CC_Rearr_Walk_Ways".Translate(Pair(a.narrowest, b.narrowest), Pair(a.squeezes, b.squeezes)).Resolve()));
            if (a.inWay + b.inWay + a.slowed + b.slowed > 0)
                lines.Add(("InWay", "CC_Rearr_Walk_InWay".Translate(Pair(a.inWay, b.inWay), Pair(a.slowed, b.slowed)).Resolve()));
            lines.Add(("Floor", "CC_Rearr_Walk_Floor".Translate(Pair(a.deadEnds, b.deadEnds), Pair(a.lostFloor, b.lostFloor), Pair(a.open, b.open)).Resolve()));
            if (a.walk > 0f || b.walk > 0f)
                lines.Add(("Steps", "CC_Rearr_Walk_Steps".Translate(Pair(Mathf.RoundToInt(a.walk), Mathf.RoundToInt(b.walk))).Resolve()));
            if (plan.anyLight && plan.unlitBefore + plan.unlitAfter > 0)
                lines.Add(("Light", "CC_Rearr_Walk_Light".Translate(Pair(plan.unlitBefore, plan.unlitAfter)).Resolve()));
            if (!b.doorsJoined) lines.Add(("Cut", "CC_Rearr_Walk_Cut".Translate().Resolve()));
            return lines;
        }

        /// <summary>One piece: its icon and name, where it goes or why it stays; click to look at it.</summary>
        private float Row(float y, float width, RearrangePiece p, Color color, Map map)
        {
            Text.Font = GameFont.Small;
            string name = p.thing?.LabelCap ?? "?";
            string reason = p.Reason;
            Text.Font = GameFont.Tiny;
            float reasonH = Text.CalcHeight(reason, width - 40f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(30f, 22f + reasonH + 4f);
            var r = new Rect(0f, y, width, h);
            UiKit.Card(r, color);
            if (Mouse.IsOver(r)) des.Hover(p);
            if (p.thing != null) Widgets.ThingIcon(new Rect(8f, y + 3f, 24f, 24f), p.thing);
            UiKit.LabelFit(new Rect(40f, y + 2f, width - 48f, 22f), name, UiKit.Ink);
            Text.Font = GameFont.Tiny;
            GUI.color = color;
            Widgets.Label(new Rect(40f, y + 22f, width - 48f, reasonH), reason);
            GUI.color = UiKit.Ink;
            Text.Font = GameFont.Small;
            if (Widgets.ButtonInvisible(r) && p.thing != null)
            {
                var cell = p.Moves ? p.to : p.thing.Position;
                CameraJumper.TryJump(cell, map);
            }
            return h;
        }
    }
}
