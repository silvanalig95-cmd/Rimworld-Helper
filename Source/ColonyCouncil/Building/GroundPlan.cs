using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ColonyCouncil
{
    /// <summary>One room on the ground plan: what, where, and why there.</summary>
    public class GroundPlanRoom
    {
        public RoomTemplateDef template;
        public NextStep step;
        public TemplatePlanner.SpotCandidate spot;
        public List<IntVec3> edge = new List<IntVec3>();
        public CellRect rect;
        public IntVec3 mid;
        public Color color;
        public string label;
        /// <summary>No spot was found near the colony for it.</summary>
        public bool nowhere;
    }

    /// <summary>
    /// The ground plan: the rooms the colony should build next (the plan's steps with a room, then the proposals),
    /// each given a spot by the planner's own spot finder with the rooms before it, the rooms being built and the sides
    /// they keep free to grow into kept clear, drawn together on the map with their names. Shows how the base grows if
    /// the plan is followed in order; each room opens in the planner at its spot with one click. Rules in
    /// <see cref="GroundPlanMath"/>.
    /// </summary>
    public static class GroundPlan
    {
        private static Map shownMap;
        private static List<GroundPlanRoom> rooms;
        private static GroundPlanRoom hovered;
        private static int hoveredFrame = -10;

        public static bool Shown => rooms != null && shownMap != null && Find.CurrentMap == shownMap;
        public static List<GroundPlanRoom> Rooms => rooms ?? new List<GroundPlanRoom>();

        /// <summary>The room whose row the mouse is over, drawn in full on the map while the rest fade a little.</summary>
        public static GroundPlanRoom Hovered => Time.frameCount - hoveredFrame < 3 ? hovered : null;

        public static void Hover(GroundPlanRoom r)
        {
            hovered = r;
            hoveredFrame = Time.frameCount;
        }

        /// <summary>Works the plan out for the map and opens its window.</summary>
        public static void Show(Map map)
        {
            if (map == null) return;
            try
            {
                rooms = Compute(map);
                shownMap = map;
            }
            catch (System.Exception e)
            {
                CouncilLog.ErrorOnce("ground plan", e);
                rooms = new List<GroundPlanRoom>();
                shownMap = map;
            }
            Window_GroundPlan.Open();
        }

        public static void Hide()
        {
            rooms = null;
            shownMap = null;
        }

        private static List<GroundPlanRoom> Compute(Map map)
        {
            var result = new List<GroundPlanRoom>();
            // The rooms: each step with a room to build (not one to furnish), one per kind of room.
            var steps = new List<NextStep>();
            var seenTypes = new HashSet<object>();
            foreach (var s in NextSteps.PlanFor(map).Concat(NextSteps.ProposedFor(map)))
            {
                if (s.template == null || s.upgrade || s.Done || s.Dropped) continue;
                object type = (object)RoomTypeDef.Of(s.template) ?? s.template;
                if (!seenTypes.Add(type)) continue;
                steps.Add(s);
            }
            if (steps.Count == 0) return result;
            var order = GroundPlanMath.Order(steps.Select(s => s.Planned).ToList(), steps.Select(s => s.score).ToList());
            // The rooms being built and the sides they keep free to grow into are kept clear (Building/BuildAhead.cs).
            var taken = BuildAhead.KeptGround(map);
            int n = 0;
            foreach (int i in order)
            {
                var step = steps[i];
                var t = step.template;
                if (t.UnavailableReason(map) != null)
                {
                    // The size the step named can't be built yet: the kind's size that can.
                    var type = RoomTypeDef.Of(t);
                    var other = type != null ? RoomMenu.Representative(type, map) : null;
                    if (other == null || other.UnavailableReason(map) != null) continue;
                    t = other;
                }
                var furniture = t.ResolveCached(map, out string reason);
                if (reason != null) continue;
                var room = new GroundPlanRoom { template = t, step = step, label = RoomMenu.Label(t) };
                var rgb = GroundPlanMath.ColorOf(n++);
                room.color = new Color(rgb.r, rgb.g, rgb.b);
                var cfg = RoomPlanConfig.For(t);
                var spots = TemplatePlanner.FindSpots(t, map, furniture, cfg, 1, taken);
                if (spots.Count == 0)
                {
                    room.nowhere = true;
                    result.Add(room);
                    continue;
                }
                room.spot = spots[0];
                TemplateMath.RotatedSize(t.FullWidth, t.FullHeight, room.spot.rot, out int rw, out int rh);
                foreach (var (x, z) in GroundPlanMath.Edge(room.spot.anchor.x, room.spot.anchor.z, rw, rh))
                {
                    var c = new IntVec3(x, 0, z);
                    if (c.InBounds(map)) room.edge.Add(c);
                }
                room.rect = new CellRect(room.spot.anchor.x, room.spot.anchor.z, rw, rh);
                room.mid = new IntVec3(room.spot.anchor.x + rw / 2, 0, room.spot.anchor.z + rh / 2);
                foreach (var (x, z) in GroundPlanMath.Kept(room.spot.anchor.x, room.spot.anchor.z, rw, rh)) taken.Add(new IntVec3(x, 0, z));
                result.Add(room);
            }
            return result;
        }

        /// <summary>Opens the planner on the room, at its spot on the ground plan.</summary>
        public static void PlanHere(GroundPlanRoom r)
        {
            if (r?.template == null || r.spot == null) return;
            Designator_PlanRoom.BeginAt(r.template, r.spot);
        }
    }

    /// <summary>Draws the ground plan on the map while its window is open: each room's outline in its colour, its name in the middle.</summary>
    public class GroundPlanOverlay : MapComponent
    {
        public GroundPlanOverlay(Map map) : base(map) { }

        public override void MapComponentUpdate()
        {
            if (!GroundPlan.Shown || map != Find.CurrentMap) return;
            var hov = GroundPlan.Hovered;
            foreach (var r in GroundPlan.Rooms)
            {
                if (r.edge.Count == 0) continue;
                var c = hov == null || hov == r ? r.color : new Color(r.color.r, r.color.g, r.color.b, 0.4f);
                GenDraw.DrawFieldEdges(r.edge, c);
                if (hov == r) GenDraw.DrawFieldEdges(r.rect.Cells.ToList(), new Color(r.color.r, r.color.g, r.color.b, 0.35f));
            }
        }

        public override void MapComponentOnGUI()
        {
            if (!GroundPlan.Shown || map != Find.CurrentMap) return;
            // A click on a drawn room (not on a window, and with no tool in hand) opens the planner there.
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && Find.DesignatorManager.SelectedDesignator == null
                && Find.WindowStack.GetWindowAt(UI.MousePositionOnUIInverted) == null)
            {
                var cell = UI.MouseCell();
                foreach (var r in GroundPlan.Rooms)
                {
                    if (r.nowhere || !r.rect.Contains(cell)) continue;
                    e.Use();
                    GroundPlan.PlanHere(r);
                    return;
                }
            }
            if (Find.CameraDriver.CurrentZoom > CameraZoomRange.Far) return;
            var hov = GroundPlan.Hovered;
            foreach (var r in GroundPlan.Rooms)
                if (!r.nowhere && r.mid.InBounds(map)) GenMapUI.DrawThingLabel(r.mid.ToVector3Shifted().MapToUIPosition(), r.label, hov == r ? Color.white : r.color);
        }
    }

    /// <summary>
    /// The ground plan's rooms, in order, each with its reasons and a button that opens the planner there. In Rimfolk's
    /// frame (key "GroundPlan"), opening first at the screen's right as before.
    /// </summary>
    public class Window_GroundPlan : FramedWindow
    {
        private Vector2 scroll;
        private float height = 300f;

        private const float Width = 440f, BottomH = 40f;

        public static void Open()
        {
            var existing = Find.WindowStack.WindowOfType<Window_GroundPlan>();
            if (existing != null) return;
            Find.WindowStack.Add(new Window_GroundPlan());
        }

        private static string title;

        protected override string FrameTitle => title ??= "CC_Ground_Title".Translate().Resolve();

        protected override Texture2D FrameIcon => Icons.Plan;

        public Window_GroundPlan() : base("GroundPlan")
        {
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

        public override Vector2 InitialSize => new Vector2(Width, Mathf.Min(520f, UI.screenHeight - 120f));

        protected override bool OwnFirstPlace => true;

        protected override void PlaceUnframed()
        {
            var size = InitialSize;
            windowRect = new Rect(UI.screenWidth - size.x - 20f, 80f, size.x, size.y).Rounded();
        }

        public override void PostClose()
        {
            base.PostClose();
            GroundPlan.Hide();
        }

        protected override void DoFramedContents(Rect inRect)
        {
            var map = Find.CurrentMap;
            if (map == null || !GroundPlan.Shown)
            {
                Close(false);
                return;
            }
            float y = inRect.y;
            // The title, unless the frame has it in its bar.
            if (!TitleInBar)
            {
                UiKit.Icon(new Rect(inRect.x, y + 2f, 24f, 24f), Icons.Plan, UiKit.Gold);
                UiKit.LabelFit(new Rect(inRect.x + 30f, y, inRect.width - 30f, 30f), FrameTitle, UiKit.Ink, GameFont.Medium);
                y += 32f;
            }
            else y += 4f;
            Text.Font = GameFont.Small;
            y += UiKit.Paragraph(inRect.x, y, inRect.width, "CC_Ground_Sub".Translate(), UiKit.Faint) + 6f;

            var rooms = GroundPlan.Rooms;
            var outRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - BottomH - y);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float vy = 0f;
            if (rooms.Count == 0) vy += UiKit.Paragraph(6f, vy, view.width - 12f, "CC_Ground_Empty".Translate(), UiKit.Dim) + 6f;
            int n = 0;
            foreach (var r in rooms) vy += Row(vy, view.width, r, ++n, map) + 4f;
            height = Mathf.Max(vy + 6f, 50f);
            Widgets.EndScrollView();

            float by = inRect.yMax - 30f;
            if (UiKit.Button(new Rect(inRect.x, by, 150f, 30f), "CC_Ground_Again".Translate()))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                GroundPlan.Show(map);
            }
            if (UiKit.Button(new Rect(inRect.xMax - 110f, by, 110f, 30f), "CC_Ground_Close".Translate())) Close(false);
        }

        private static readonly Dictionary<GroundPlanRoom, List<UiKit.PillSpec>> reasonPills = new Dictionary<GroundPlanRoom, List<UiKit.PillSpec>>();

        /// <summary>A room's best reasons as pills, a good one with good's dot and a bad one with sour's (made once a room).</summary>
        private static List<UiKit.PillSpec> ReasonPills(GroundPlanRoom r)
        {
            if (reasonPills.TryGetValue(r, out var list)) return list;
            if (reasonPills.Count > 60) reasonPills.Clear();
            list = new List<UiKit.PillSpec>();
            if (r.spot?.reasons != null)
                foreach (var (text, good) in r.spot.reasons.Take(4))
                    list.Add(new UiKit.PillSpec(text.CapitalizeFirst(), good ? UiKit.Good : UiKit.Sour));
            reasonPills[r] = list;
            return list;
        }

        private static float Row(float y, float width, GroundPlanRoom r, int n, Map map)
        {
            // The room by its plan's own picture in a plate edged in its colour on the map, its place in the order on the
            // plate's corner; why there as pills, each good or bad by its dot (all of them in the tooltip).
            const float plateW = 40f, textX = plateW + 18f;
            float textW = width - 170f - textX;
            Text.Font = GameFont.Small;
            var pills = r.nowhere ? null : ReasonPills(r);
            string why = r.nowhere ? "CC_Ground_NoSpot".Translate().Resolve() : pills.Count == 0 ? SpotText.Line(r.spot, 3) : null;
            float whyH = 0f;
            if (why != null)
            {
                Text.Font = GameFont.Tiny;
                whyH = Text.CalcHeight(why, textW);
                Text.Font = GameFont.Small;
            }
            else whyH = UiKit.Pills(textX, 0f, textW, pills, false);
            float h = Mathf.Max(56f, 28f + whyH + 8f);
            var row = new Rect(0f, y, width, h);
            UiKit.Card(row, r.color);
            if (Mouse.IsOver(row) && !r.nowhere) GroundPlan.Hover(r);
            var plate = new Rect(8f, y + 8f, plateW, plateW);
            PlanningUi.Plate(plate, null, r.template?.Icon, r.color);
            UiKit.CountBadge(plate, n);
            UiKit.LabelFit(new Rect(textX, y + 4f, textW, 24f), r.label, UiKit.Ink);
            if (why != null)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = r.nowhere ? UiKit.Warn : UiKit.Faint;
                Widgets.Label(new Rect(textX, y + 28f, textW, whyH), why);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
            else UiKit.Pills(textX, y + 28f, textW, pills);
            if (r.spot != null)
            {
                var spot = r.spot;
                var reasons = spot.reasons;
                if (reasons != null && reasons.Count > 0)
                    TooltipHandler.TipRegion(new Rect(0f, y, width - 170f, h), string.Join("\n", reasons.Select(x => (x.good ? "+ " : "- ") + x.text)));
                if (UiKit.Button(new Rect(width - 166f, y + 6f, 110f, 26f), "CC_Ground_PlanHere".Translate()))
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    GroundPlan.PlanHere(r);
                }
                if (UiKit.Button(new Rect(width - 52f, y + 6f, 48f, 26f), "CC_Ground_Show".Translate())) CameraJumper.TryJump(r.mid, map);
            }
            return h;
        }
    }
}
