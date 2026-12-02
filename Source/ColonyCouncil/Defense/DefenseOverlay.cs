using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The defense survey drawn on the map: the ways raiders walk in from the edge (red), the narrow places on them
    /// (yellow, with their width and the share of raids that pass; blue, "covered by the south-west pass", where a gate or
    /// a defense line holds one already), the side each open one faces (an orange arrow), and where the gate line would
    /// go (gold). Drawn only while the Defenses page is open, while a defense is being planned, or
    /// while the player has the overlay switched on; it draws the survey already made and never works one out itself.
    /// The defense line last shown from the page is drawn too: its span and gate, the kill zone, the firing positions and
    /// turrets (green where they see the gate, red where they don't, each with its line of sight), the way round with the gate
    /// shut (red, where it crosses the line marked), and what raiders would shelter behind in the field (orange).
    /// </summary>
    public class DefenseOverlay : MapComponent
    {
        /// <summary>The player's switch on the Defenses page, remembered between sessions.</summary>
        public static bool Show
        {
            get => show ??= PageMemory.GetBool("defenses.overlay", false);
            set
            {
                show = value;
                PageMemory.SetBool("defenses.overlay", value);
            }
        }

        private static bool? show;
        /// <summary>A defense plan is selected.</summary>
        public static bool planning;
        private static int pageFrame = -10;

        /// <summary>The Defenses page was drawn this frame.</summary>
        public static void PageDrawn() => pageFrame = Time.frameCount;

        public static bool Showing => Show || planning || Time.frameCount - pageFrame < 3;

        private DefenseSurvey drawn;
        private readonly List<List<Vector3>> ways = new List<List<Vector3>>();
        private readonly List<List<IntVec3>> gaps = new List<List<IntVec3>>();
        private readonly List<(Vector3 from, Vector3 to)> arrows = new List<(Vector3, Vector3)>();
        private readonly List<List<IntVec3>> lines = new List<List<IntVec3>>();
        private readonly List<(IntVec3 cell, string text, bool held)> labels = new List<(IntVec3, string, bool)>();
        private int labelsLines = -1;

        /// <summary>The selected line's name over its gate, worked out again only when the line, the lines or the survey change (not each frame).</summary>
        private DefenseLine namedLine;
        private DefenseSurvey namedWith;
        private int namedLines = -1;
        private string namedText;

        private DefenseLineReview drawnLine;
        private readonly List<IntVec3> lineSpan = new List<IntVec3>(), lineGate = new List<IntVec3>(), lineZone = new List<IntVec3>(),
            lineSees = new List<IntVec3>(), lineBlind = new List<IntVec3>(), lineShelter = new List<IntVec3>(), lineCross = new List<IntVec3>();
        private readonly List<(Vector3 from, Vector3 to, bool sees)> sights = new List<(Vector3, Vector3, bool)>();
        private readonly List<Vector3> leakWay = new List<Vector3>();

        private static readonly Color SpanColor = new Color(1f, 0.82f, 0.3f);
        private static readonly Color GateColor = new Color(1f, 1f, 1f, 0.95f);
        private static readonly Color ZoneColor = new Color(1f, 0.55f, 0.45f, 0.35f);
        private static readonly Color SeesColor = new Color(0.45f, 0.95f, 0.45f);
        private static readonly Color BlindColor = new Color(1f, 0.35f, 0.3f);
        private static readonly Color ShelterColor = new Color(1f, 0.6f, 0.2f);
        private static readonly Color CrossColor = new Color(1f, 0.25f, 0.6f);

        private static readonly Color GapColor = new Color(1f, 0.9f, 0.3f);
        private static readonly Color HeldColor = new Color(0.45f, 0.75f, 1f);
        private static readonly Color LineColor = new Color(1f, 0.78f, 0.35f, 0.9f);

        public DefenseOverlay(Map map) : base(map)
        {
        }

        public override void MapComponentUpdate()
        {
            if (!Showing || map != Find.CurrentMap) return;
            // With the switch on and the page closed, the survey is kept fresh now and then (it works itself out at most
            // once a game hour, and only when the colony's buildings have changed a lot or something changed near a line).
            if (Time.frameCount % 300 == 0) DefenseSurvey.For(map);
            var s = DefenseSurvey.Kept(map);
            if (s?.result == null) return;
            // A line made or moved: the gaps it holds are labelled with it.
            int linesNow = LinesStamp();
            if (s != drawn || linesNow != labelsLines) Prepare(s);
            foreach (var way in ways)
                for (int i = 1; i < way.Count; i++) GenDraw.DrawLineBetween(way[i - 1], way[i], SimpleColor.Red, 0.12f);
            for (int i = 0; i < gaps.Count; i++)
            {
                bool held = i < s.chokes.Count && (s.chokes[i].gated || s.chokes[i].coveredBy >= 0);
                GenDraw.DrawFieldEdges(gaps[i], held ? HeldColor : GapColor);
            }
            foreach (var line in lines) GenDraw.DrawFieldEdges(line, LineColor);
            foreach (var (from, to) in arrows) GenDraw.DrawLineBetween(from, to, SimpleColor.Orange, 0.3f);
            DrawLine();
        }

        /// <summary>The selected defense line's parts, from its review (worked out again now and then while shown).</summary>
        private void DrawLine()
        {
            var line = DefenseLines.Selected(map);
            if (line == null) return;
            if (Time.frameCount % 300 == 150) DefenseLineReview.For(map, line);
            var r = DefenseLineReview.Kept(map, line);
            if (r?.f == null) return;
            if (r != drawnLine) PrepareLine(r);
            if (lineZone.Count > 0) GenDraw.DrawFieldEdges(lineZone, ZoneColor);
            if (lineSpan.Count > 0) GenDraw.DrawFieldEdges(lineSpan, SpanColor);
            GenDraw.DrawFieldEdges(lineGate, GateColor);
            if (lineShelter.Count > 0) GenDraw.DrawFieldEdges(lineShelter, ShelterColor);
            if (lineSees.Count > 0) GenDraw.DrawFieldEdges(lineSees, SeesColor);
            if (lineBlind.Count > 0) GenDraw.DrawFieldEdges(lineBlind, BlindColor);
            foreach (var (from, to, sees) in sights) GenDraw.DrawLineBetween(from, to, sees ? SimpleColor.Green : SimpleColor.Red, 0.08f);
            for (int i = 1; i < leakWay.Count; i++) GenDraw.DrawLineBetween(leakWay[i - 1], leakWay[i], SimpleColor.Magenta, 0.15f);
            if (lineCross.Count > 0) GenDraw.DrawFieldEdges(lineCross, CrossColor);
        }

        private void PrepareLine(DefenseLineReview r)
        {
            drawnLine = r;
            var f = r.f;
            lineSpan.Clear();
            lineGate.Clear();
            lineZone.Clear();
            lineSees.Clear();
            lineBlind.Clear();
            lineShelter.Clear();
            lineCross.Clear();
            sights.Clear();
            leakWay.Clear();
            lineSpan.AddRange(f.span.Where(c => c.InBounds(map)));
            if (f.gate.InBounds(map)) lineGate.Add(f.gate);
            lineZone.AddRange(f.zone.Concat(f.front));
            var target = f.inner.InBounds(map) ? f.inner : f.gate;
            foreach (var p in f.firing.Take(16).Concat(f.turretSight.Take(8)))
            {
                (p.sees ? lineSees : lineBlind).Add(p.cell);
                // A turret in front of the wall is read against the cell in front of the gate.
                var to = p.turret != null && r.line.Ahead(p.cell) > 0 && (f.gate + f.outward).InBounds(map) ? f.gate + f.outward : target;
                sights.Add((p.cell.ToVector3Shifted(), to.ToVector3Shifted(), p.sees));
            }
            lineShelter.AddRange(f.shelter.Where(t => t.Spawned).Select(t => t.Position).Distinct());
            if (f.Leaks && f.leak.path.Count > 0)
            {
                var path = f.leak.path;
                for (int i = 0; i < path.Count; i += 3) leakWay.Add(f.Cell(path[i]).ToVector3Shifted());
                leakWay.Add(f.Cell(path[path.Count - 1]).ToVector3Shifted());
                var cross = f.Cell(f.leak.cross);
                if (cross.IsValid && cross.InBounds(map)) lineCross.Add(cross);
            }
        }

        public override void MapComponentOnGUI()
        {
            if (!Showing || map != Find.CurrentMap || drawn == null || drawn != DefenseSurvey.Kept(map)) return;
            if (Find.CameraDriver.CurrentZoom > CameraZoomRange.Far) return;
            var selectedLine = DefenseLines.Selected(map);
            if (selectedLine != null && drawnLine?.line == selectedLine && selectedLine.gate.InBounds(map))
            {
                if (namedText == null || namedLine != selectedLine || namedWith != drawn || namedLines != labelsLines)
                {
                    namedText = DefenseLineReview.NameOf(selectedLine, map);
                    namedLine = selectedLine;
                    namedWith = drawn;
                    namedLines = labelsLines;
                }
                GenMapUI.DrawThingLabel((selectedLine.gate - selectedLine.Outward * 2).ToVector3Shifted().MapToUIPosition(), namedText, SpanColor);
            }
            foreach (var (cell, text, held) in labels)
                GenMapUI.DrawThingLabel(cell.ToVector3Shifted().MapToUIPosition(), text, held ? HeldColor : GapColor);
        }

        private int LinesStamp()
        {
            var comp = DefenseLines.Of(map);
            if (comp == null) return 0;
            int h = comp.lines.Count;
            foreach (var l in comp.lines) h = h * 31 + l.id * 7 + l.gate.x * 13 + l.gate.z + (l.name?.GetHashCode() ?? 0);
            return h;
        }

        /// <summary>Works out what to draw for a survey, once: the ways in thinned to every fourth cell, the gaps, the arrows, the gate lines.</summary>
        private void Prepare(DefenseSurvey s)
        {
            drawn = s;
            labelsLines = LinesStamp();
            ways.Clear();
            gaps.Clear();
            arrows.Clear();
            lines.Clear();
            labels.Clear();
            var r = s.result;
            int w = r.w;
            foreach (var way in r.shown)
            {
                var pts = new List<Vector3>();
                for (int i = 0; i < way.cells.Count; i += 4)
                {
                    int c = way.cells[i];
                    pts.Add(new IntVec3(c % w, 0, c / w).ToVector3Shifted());
                }
                int last = way.cells[way.cells.Count - 1];
                pts.Add(new IntVec3(last % w, 0, last / w).ToVector3Shifted());
                ways.Add(pts);
            }
            var gate = DefDatabase<DefenseTemplateDef>.GetNamedSilentFail("Rimfolk_Defense_Gate");
            int gateW = gate?.GridFor(map, DefensePlanConfig.For(gate)).W ?? 0;
            foreach (var info in s.chokes)
            {
                var c = info.c;
                gaps.Add(c.span.Select(i => new IntVec3(i % w, 0, i / w)).ToList());
                var outward = info.Outward;
                // A gap a line holds already is shown as that line's, not as a new one to make a line for.
                var holder = s.CoveringLine(info);
                if (holder != null)
                {
                    labels.Add((info.cell + outward * 2, "CC_Def_MapCovered".Translate(DefenseLineReview.NameOf(holder, map)).Resolve(), true));
                    continue;
                }
                arrows.Add((info.cell.ToVector3Shifted(), (info.cell + outward * 5).ToVector3Shifted()));
                labels.Add((info.cell + outward * 2, "CC_Def_MapLabel".Translate(c.width, Mathf.RoundToInt(c.share * 10f)).Resolve(), false));
                // Where a gate's wall line would cross the gap.
                if (!info.gated && gate != null)
                {
                    var side = outward.RotatedBy(Rot4.East);
                    var line = new List<IntVec3>();
                    int half = Mathf.Max(gateW, c.width + 2) / 2;
                    for (int k = -half; k <= half; k++)
                    {
                        var cell = info.cell + side * k;
                        if (cell.InBounds(map)) line.Add(cell);
                    }
                    lines.Add(line);
                }
            }
            if (s.chokes.Count == 0 && s.approach.IsValid)
            {
                var outward = IntVec3.North.RotatedBy(new Rot4(s.approachFacing));
                arrows.Add((s.approach.ToVector3Shifted(), (s.approach + outward * 5).ToVector3Shifted()));
                labels.Add((s.approach + outward * 2, "CC_Def_MapOpen".Translate(), false));
            }
        }
    }
}
