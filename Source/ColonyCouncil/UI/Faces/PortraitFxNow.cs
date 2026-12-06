using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// The large portrait's effects switched off from the window "Effects showing now" (<c>CouncilSettings.portraitFxOff</c>,
    /// carried in the save with the colony's other settings), read again only when the setting changes: the drawing asks it
    /// each frame, so it answers from what it keeps.
    /// </summary>
    public static class PortraitFxOff
    {
        private static string from;
        private static readonly bool[] scene = new bool[PortraitFxMath.Count], edge = new bool[PortraitFxNowMath.EdgeCount];
        private static bool any, lamp, shade, corners, haze;

        private static void Read()
        {
            string s = ColonyCouncilMod.Settings?.portraitFxOff ?? "";
            if ((object)s == from) return;
            from = s;
            any = PortraitFxNowMath.Flags(s, scene, edge, out lamp, out shade, out corners, out haze);
        }

        /// <summary>Each scene effect switched off, by <see cref="PortraitFx"/>. Shared: not to be changed.</summary>
        public static bool[] SceneFlags
        {
            get
            {
                Read();
                return scene;
            }
        }

        public static bool Scene(PortraitFx fx)
        {
            Read();
            return any && scene[(int)fx];
        }

        /// <summary>A lamp's light on them.</summary>
        public static bool Lamp
        {
            get
            {
                Read();
                return lamp;
            }
        }

        /// <summary>The dark where they stand, on them and at the picture's edges.</summary>
        public static bool Shade
        {
            get
            {
                Read();
                return shade;
            }
        }

        /// <summary>The picture's darker corners.</summary>
        public static bool Corners
        {
            get
            {
                Read();
                return corners;
            }
        }

        /// <summary>The fog or dust over the backdrop.</summary>
        public static bool Haze
        {
            get
            {
                Read();
                return haze;
            }
        }

        /// <summary>What they go through at the portrait's edges, those switched off at nothing.</summary>
        public static PortraitEffectLevels Edges(PortraitEffectLevels e)
        {
            Read();
            return any ? PortraitFxNowMath.MaskEdges(e, edge) : e;
        }
    }

    /// <summary>
    /// "Effects showing now" (docs/HANDOFF.md, "see which portrait effects are on, and the sick tint", 6 December 2026; the
    /// player: "it would be good if I can in-game ... when I right-click an image ... see which visual effects are currently
    /// active, so that I can say or see what is active or not, and can better give feedback on the different options"). From
    /// the large portrait's right-click menu and the settings' Portraits section. It follows the person the large portrait
    /// shows and lists each effect drawn on it at this moment, in four parts (the weather and sky, light and fire, on the
    /// person, what they go through) and the painted versions shown: a swatch in the effect's own colour with its glyph (a
    /// fire's and a lamp's own icon from the game), its name and version, a bar of its strength with a mark where it is
    /// heading, a pill saying whether it is on, coming in, going, just ended or off, and why in plain words. Each has a switch
    /// that turns it off for this colony (<see cref="PortraitFxOff"/>). Read four times a second while open, from what the
    /// drawing keeps (FaceEngineFxNow.cs, <see cref="PortraitEffects.NowOf"/>): the effects do no more work for it, and
    /// nothing while it is closed. An effect that has just gone stays a few seconds, so a blink or a flash can be read.
    /// </summary>
    public class Window_PortraitFxNow : FramedWindow
    {
        private Pawn pawn;
        private Vector2 scroll;
        private float height = 600f, builtAt = -100f;
        private readonly List<Shown> rows = new List<Shown>();
        private readonly List<Shown> offRows = new List<Shown>();
        private readonly Dictionary<string, Shown> seen = new Dictionary<string, Shown>();
        private int showing, off;
        private bool edgesOn, alive, sceneDrawn, onPersonDrawn, anyPortrait;
        private ThingDef fireDef, lampDef;

        private const float RowPad = 6f, Tile = 28f, BarW = 84f, SwitchW = 40f;

        /// <summary>A row as the window draws it: the effect and its words, made when read, not each frame.</summary>
        private sealed class Shown
        {
            public PortraitFxNowRow row;
            public float seenAt;
            public bool gone;
            public string name, version, why, tip, pill, pillTip;
            public Color colour, bar, pillColour;
            public Texture2D glyph;
        }

        public Window_PortraitFxNow() : base("PortraitFxNow")
        {
            doCloseX = true;
            draggable = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            forcePause = false;
        }

        public override Vector2 InitialSize => new Vector2(Mathf.Min(500f, UI.screenWidth - 40f), Mathf.Min(640f, UI.screenHeight - 40f));

        protected override string FrameTitle => "CC_FxNow_Title".Translate().Resolve();

        protected override Texture2D FrameIcon => WeatherCharts.Daylight;

        protected override bool OwnFirstPlace => true;

        /// <summary>The first time: beside the large portrait, on its right, where it shows.</summary>
        protected override void PlaceUnframed()
        {
            base.PlaceUnframed();
            if (!InspectPortrait.Showing(out var r) || r.width <= 0f) return;
            var size = InitialSize;
            float x = r.xMax + 12f;
            if (x + size.x > UI.screenWidth - 8f) x = Mathf.Max(8f, r.x - size.x - 12f);
            float y = Mathf.Clamp(r.yMax - size.y, 8f, Mathf.Max(8f, UI.screenHeight - size.y - 8f));
            windowRect = new Rect(x, y, size.x, size.y);
        }

        /// <summary>The window (one at a time: one already open is brought back).</summary>
        public static void Open()
        {
            foreach (var w in Find.WindowStack.Windows.OfType<Window_PortraitFxNow>().ToList()) w.Close(false);
            Find.WindowStack.Add(new Window_PortraitFxNow());
        }

        public override void WindowOnGUI()
        {
            if (Event.current.type == EventType.Layout && Time.realtimeSinceStartup >= builtAt + PortraitFxNowMath.ReadEvery) Build();
            base.WindowOnGUI();
        }

        // ---------------- What it shows ----------------

        private void Build()
        {
            float now = Time.realtimeSinceStartup;
            builtAt = now;
            try
            {
                var p = InspectPortrait.ShownPawn;
                anyPortrait = p != null;
                if (p == null) return;
                if (p != pawn)
                {
                    pawn = p;
                    seen.Clear();
                }
                var st = new PortraitFxNowState();
                FaceEngine.FxNowOf(p, st);
                FaceEngine.FxLightsOf(p, out fireDef, out lampDef);
                st.edgesDrawn = PortraitEffects.NowOf(p, out st.condition, out st.edgesWant, out st.edges, out st.paintedCondition);
                st.paintedFace = FaceEngine.FaceNow(p) ?? "";
                ReadHealth(p, st);
                alive = st.alive;
                sceneDrawn = st.sceneDrawn;
                onPersonDrawn = st.onPersonDrawn;
                edgesOn = PortraitEffects.On(true);
                string offWords = ColonyCouncilMod.Settings?.portraitFxOff ?? "";
                foreach (var row in PortraitFxNowMath.Rows(st, offWords))
                {
                    var s = Make(row);
                    s.seenAt = now;
                    seen[row.key] = s;
                }
                // Those gone a moment ago stay a little, at nothing.
                rows.Clear();
                foreach (var kv in seen.ToList())
                {
                    var s = kv.Value;
                    if (s.seenAt < now - 0.01f)
                    {
                        if (now - s.seenAt > PortraitFxNowMath.LingerSeconds)
                        {
                            seen.Remove(kv.Key);
                            continue;
                        }
                        if (!s.gone)
                        {
                            s.gone = true;
                            s.row.strength = s.row.heading = 0f;
                            Pill(s);
                        }
                    }
                    rows.Add(s);
                }
                rows.Sort((a, b) => Order(a.row.key).CompareTo(Order(b.row.key)));
                showing = rows.Count(s => !s.gone && !s.row.off);
                // The effects switched off that do not show now, to switch them on again.
                offRows.Clear();
                foreach (string k in PortraitFxNowMath.OffKeys(offWords))
                    if (!seen.ContainsKey(k))
                        offRows.Add(Make(new PortraitFxNowRow { key = k, group = PortraitFxNowMath.GroupOf(k), off = true }));
                off = PortraitFxNowMath.OffKeys(offWords).Count;
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: reading the effects showing now", e);
            }
        }

        private static int Order(string key)
        {
            int i = Array.IndexOf(PortraitFxNowMath.Keys, key);
            if (i >= 0) return i;
            return PortraitFxNowMath.Keys.Length + (key.StartsWith("face:", StringComparison.Ordinal) ? 1 : 0);
        }

        /// <summary>The worst illness and the game's names for what they have, as their portrait's effects read them (PortraitEffects.ConditionOf).</summary>
        private static void ReadHealth(Pawn p, PortraitFxNowState st)
        {
            st.breakLabel = p.MentalState?.def?.label;
            var hs = p.health?.hediffSet;
            if (hs == null) return;
            float worst = -1f;
            foreach (var h in hs.hediffs)
            {
                var d = h?.def;
                if (d == null) continue;
                if (d == HediffDefOf.BloodLoss) Name(h, out st.bloodLabel, out st.bloodStage);
                else if (d == HediffDefOf.Hypothermia) Name(h, out st.coldLabel, out st.coldStage);
                else if (d == HediffDefOf.Heatstroke) Name(h, out st.heatLabel, out st.heatStage);
                else if (d == HediffDefOf.Malnutrition) Name(h, out st.hungerLabel, out st.hungerStage);
                else if (h is Hediff_Alcohol) Name(h, out st.drunkLabel, out st.drunkStage);
                else if (h is Hediff_High || !d.isBad && d.defName.EndsWith("High", StringComparison.OrdinalIgnoreCase)) st.highLabel = h.LabelBase;
                else if (d.makesSickThought || d == HediffDefOf.WoundInfection)
                {
                    float most = d.lethalSeverity > 0f ? d.lethalSeverity : d.maxSeverity > 0f && d.maxSeverity < 100f ? d.maxSeverity : 1f;
                    float share = Mathf.Clamp01(h.Severity / most);
                    if (share < worst) continue;
                    worst = share;
                    Name(h, out st.sickLabel, out st.sickStage);
                }
            }
        }

        private static void Name(Hediff h, out string label, out string stage)
        {
            label = h.LabelBase;
            stage = h.CurStage?.label;
        }

        /// <summary>A row's words, colours and glyph.</summary>
        private Shown Make(PortraitFxNowRow row)
        {
            var s = new Shown { row = row };
            string key = row.key;
            if (row.Painted)
            {
                bool face = key.StartsWith("face:", StringComparison.Ordinal);
                string word = key.Substring(key.IndexOf(':') + 1);
                s.name = ((face ? "CC_PortraitAbout_Face_" : "CC_PortraitAbout_Cond_") + word).Translate().Resolve();
                s.tip = (face ? "CC_FxNow_What_face" : "CC_FxNow_What_painted").Translate().Resolve() + "\n\n" + "CC_FxNow_PaintedSwitchTip".Translate().Resolve();
            }
            else
            {
                s.name = PortraitFxNowMath.NameKey(key).Translate().Resolve();
                s.tip = PortraitFxNowMath.WhatKey(key).Translate().Resolve();
            }
            if (row.version >= 0 && row.versions > 0)
                s.version = (row.wonder ? "CC_FxNow_VersionWonder" : "CC_FxNow_Version").Translate(PortraitFxNowMath.ShownVersion(row.version), row.versions).Resolve();
            var parts = new List<string>();
            foreach (var w in row.why) parts.Add(w.key.Translate((w.a ?? "").Named("A"), (w.b ?? "").Named("B")).Resolve());
            s.why = string.Join("; ", parts);
            PortraitFxNowMath.Swatch(key, out byte r, out byte g, out byte b);
            s.colour = new Color32(r, g, b, 255);
            PortraitFxNowMath.Readable(r, g, b, 0.45f, out byte br, out byte bg, out byte bb);
            s.bar = new Color32(br, bg, bb, 255);
            string glyph = PortraitFxNowMath.Glyph(key);
            if (glyph != null) s.glyph = Glyph(glyph);
            Pill(s);
            return s;
        }

        /// <summary>The pill's word: on, coming in, going, just ended, or off.</summary>
        private static void Pill(Shown s)
        {
            var row = s.row;
            string word;
            if (row.off)
            {
                word = "Off";
                s.pillColour = UiKit.Sour;
            }
            else if (s.gone || row.strength < PortraitFxNowMath.Shows)
            {
                word = s.gone ? "Gone" : "Coming";
                s.pillColour = s.gone ? UiKit.Dim : UiKit.Cool;
            }
            else if (row.heading > row.strength + 0.05f)
            {
                word = "Coming";
                s.pillColour = UiKit.Cool;
            }
            else if (row.heading < row.strength - 0.05f)
            {
                word = "Going";
                s.pillColour = UiKit.Soon;
            }
            else
            {
                word = "On";
                s.pillColour = UiKit.Warm;
            }
            s.pill = ("CC_FxNow_Pill_" + word).Translate().Resolve();
            s.pillTip = ("CC_FxNow_PillTip_" + word).Translate().Resolve();
        }

        private static readonly Dictionary<string, Texture2D> glyphs = new Dictionary<string, Texture2D>();

        private static Texture2D Glyph(string name)
        {
            if (!glyphs.TryGetValue(name, out var tex)) glyphs[name] = tex = ContentFinder<Texture2D>.Get("ColonyCouncil/Icons/" + name, false);
            return tex;
        }

        /// <summary>An effect switched on or off for this colony: the window's own setting, or a painted version's in the settings.</summary>
        private void Flip(string key, bool on)
        {
            var s = ColonyCouncilMod.Settings;
            if (s == null) return;
            string word = key.Substring(key.IndexOf(':') + 1);
            if (key.StartsWith("painted:", StringComparison.Ordinal))
                s.portraitPaintedConditionsOn = SettingsWordsMath.Switched(s.portraitPaintedConditionsOn, word, on, false, PortraitLifeMath.Conditions);
            else if (key.StartsWith("face:", StringComparison.Ordinal))
                s.portraitPaintedFacesOff = SettingsWordsMath.Switched(s.portraitPaintedFacesOff, word, on, true, PortraitLifeMath.Faces);
            else s.portraitFxOff = PortraitFxNowMath.Switched(s.portraitFxOff, key, on);
            s.Write();
            builtAt = -100f;
        }

        // ---------------- Drawing ----------------

        protected override void DoFramedContents(Rect inRect)
        {
            float top = UiKit.DialogHeader(new Rect(inRect.x, inRect.y, inRect.width - (TitleInBar ? 0f : 24f), UiKit.HeaderHeight), TitleInBar, WeatherCharts.Daylight,
                FrameTitle, "CC_FxNow_Intro".Translate().Resolve());
            var outRect = new Rect(inRect.x, inRect.y + top, inRect.width, inRect.height - top);
            var view = new Rect(0f, 0f, outRect.width - 16f, height);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            float y;
            try
            {
                y = Body(view.width);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("portraits: drawing the effects showing now", e);
                y = 100f;
            }
            finally
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
            height = Mathf.Max(y + 10f, 100f);
            Widgets.EndScrollView();
        }

        private float Body(float w)
        {
            float y = 0f;
            if (!anyPortrait || pawn == null)
            {
                y += UiKit.EmptyState(0f, y, w, Icons.ColonistCard, "CC_FxNow_NoOne".Translate().Resolve(), 140f);
                y += OffList(w, y + 8f);
                return y;
            }
            y += Person(w, y);
            if (!alive) y += Note(w, y, "CC_FxNow_Note_AliveOff");
            else if (!sceneDrawn) y += Note(w, y, "CC_FxNow_Note_NoBackdrop");
            else if (!onPersonDrawn) y += Note(w, y, "CC_FxNow_Note_NoPainted");
            if (!edgesOn) y += Note(w, y, "CC_FxNow_Note_EdgesOff");
            if (rows.Count == 0) y += UiKit.EmptyState(0f, y + 4f, w, WeatherCharts.Sun, "CC_FxNow_Nothing".Translate().Resolve(), 110f) + 4f;
            foreach (PortraitFxGroup g in Enum.GetValues(typeof(PortraitFxGroup)))
            {
                int n = 0;
                foreach (var s in rows)
                    if (s.row.group == g)
                        n++;
                if (n == 0) continue;
                y += 6f;
                string right = g == PortraitFxGroup.Edges
                    ? (ColonyCouncilMod.Settings?.portraitEffects == PortraitEffectsMode.Everywhere ? "CC_FxNow_Right_Everywhere" : "CC_FxNow_Right_Large").Translate().Resolve()
                    : null;
                y += UiKit.SectionTitle(0f, y, w, PortraitFxNowMath.GroupKey(g).Translate().Resolve(), n, GroupIcon(g), null, right);
                foreach (var s in rows)
                    if (s.row.group == g)
                        y += Row(0f, y, w, s);
            }
            y += OffList(w, y + 6f);
            return y;
        }

        /// <summary>Who it is: their portrait, their name, and how many effects show and are switched off.</summary>
        private float Person(float w, float y)
        {
            const float side = 40f;
            UiKit.Portrait(new Rect(0f, y, side, side), pawn, UiKit.Edge);
            float px = w;
            string offWord = "CC_FxNow_CountOff".Translate(off).Resolve(), showWord = "CC_FxNow_CountShowing".Translate(showing).Resolve();
            px -= UiKit.PillWidth(offWord, null, off > 0 ? UiKit.Sour : UiKit.Dim);
            UiKit.Pill(px, y + (side - UiKit.PillHeight) / 2f, offWord, off > 0 ? UiKit.Sour : UiKit.Dim, null, "CC_FxNow_CountOffTip".Translate().Resolve());
            px -= 6f + UiKit.PillWidth(showWord, null, UiKit.Warm);
            UiKit.Pill(px, y + (side - UiKit.PillHeight) / 2f, showWord, UiKit.Warm, null, "CC_FxNow_CountShowingTip".Translate().Resolve());
            float nx = side + 10f;
            UiKit.LabelFit(new Rect(nx, y + 2f, Mathf.Max(0f, px - nx - 8f), 22f), pawn.LabelShortCap, UiKit.Ink);
            UiKit.LabelFit(new Rect(nx, y + 21f, Mathf.Max(0f, px - nx - 8f), 18f), "CC_FxNow_Sub".Translate().Resolve(), UiKit.Faint, GameFont.Tiny);
            return side + 8f;
        }

        private static float Note(float w, float y, string key)
        {
            var r = new Rect(0f, y, w, 0f);
            Text.Font = GameFont.Tiny;
            string text = key.Translate().Resolve();
            r.height = Text.CalcHeight(text, w - 30f) + 8f;
            UiKit.RoundBox(r, UiKit.WithAlpha(UiKit.Soon, 0.08f), UiKit.WithAlpha(UiKit.Soon, 0.4f), SkinMath.RadiusSmall);
            UiKit.Icon(new Rect(6f, y + 5f, 14f, 14f), Icons.Warning, UiKit.Soon);
            GUI.color = UiKit.Faint;
            Widgets.Label(new Rect(24f, y + 4f, w - 30f, r.height - 4f), text);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            return r.height + 6f;
        }

        private static Texture2D GroupIcon(PortraitFxGroup g)
        {
            switch (g)
            {
                case PortraitFxGroup.Weather: return WeatherCharts.Cloud;
                case PortraitFxGroup.Light: return WeatherCharts.FireOut;
                case PortraitFxGroup.OnPerson: return WeatherCharts.Drop;
                case PortraitFxGroup.Edges: return Glyph("Vitals");
                default: return Icons.ColonistCard;
            }
        }

        /// <summary>
        /// One effect: its swatch, name and version, on the right its strength as a bar with a mark where it is heading, its
        /// pill and its switch; under them why, in quiet words. Returns its height.
        /// </summary>
        private float Row(float x, float y, float w, Shown s)
        {
            var row = s.row;
            bool dim = row.off || s.gone;
            float textX = x + Tile + 10f;
            // Why, wrapped under the name.
            Text.Font = GameFont.Tiny;
            float whyH = s.why.NullOrEmpty() ? 0f : Text.CalcHeight(s.why, w - (textX - x) - 4f);
            Text.Font = GameFont.Small;
            float h = Mathf.Max(Tile + 2f * RowPad, 26f + whyH + RowPad);
            var all = new Rect(x, y, w, h);
            UiKit.RowHover(all);
            // The swatch: the effect's colour, its glyph, or the game's icon of the fire or lamp lighting them.
            var tile = new Rect(x + 2f, y + RowPad, Tile, Tile);
            UiKit.RoundBox(tile, UiKit.WithAlpha(s.colour, dim ? 0.12f : 0.22f), UiKit.WithAlpha(s.bar, dim ? 0.35f : 0.8f), SkinMath.RadiusSmall);
            var def = row.key == PortraitFxNowMath.Lamp ? lampDef : PortraitFxNowMath.ThingIcon(row.key) ? fireDef : null;
            if (def != null) Widgets.DefIcon(tile.ContractedBy(3f), def, null, 1f, null, false, dim ? UiKit.WithAlpha(Color.white, 0.45f) : (Color?)null);
            else if (s.glyph != null) UiKit.Icon(tile.ContractedBy(5f), s.glyph, UiKit.WithAlpha(s.bar, dim ? 0.5f : 1f));
            else UiKit.DiscFill(tile.ContractedBy(8f), UiKit.WithAlpha(s.bar, dim ? 0.5f : 1f));
            // On the right: the switch, the pill, the bar.
            float right = x + w;
            var sw = new Rect(right - SwitchW, y + RowPad, SwitchW, 22f);
            bool on = !row.off;
            if (row.Painted) on = true;
            if (UiKit.Toggle(sw, "", ref on, row.off ? "CC_FxNow_SwitchOffTip".Translate().Resolve() : "CC_FxNow_SwitchOnTip".Translate().Resolve()))
                Flip(row.key, on);
            right = sw.x - 6f;
            float pw = UiKit.PillWidth(s.pill, null, s.pillColour);
            UiKit.Pill(right - pw, y + RowPad + (22f - UiKit.PillHeight) / 2f, s.pill, s.pillColour, null, s.pillTip);
            right -= pw + 8f;
            var barR = new Rect(right - BarW, y + RowPad + 7f, BarW, 8f);
            UiKit.Bar(barR, row.strength, s.bar);
            if (row.heading > 0.005f && Mathf.Abs(row.heading - row.strength) > 0.02f)
            {
                float hx = barR.x + 1f + (barR.width - 2f) * Mathf.Clamp01(row.heading);
                Widgets.DrawBoxSolid(new Rect(hx - 1f, barR.y - 3f, 2f, barR.height + 6f), UiKit.WithAlpha(UiKit.Ink, 0.75f));
            }
            UiKit.LabelFit(new Rect(barR.x, barR.yMax, barR.width, 14f), PortraitFxNowMath.Num(row.strength), dim ? UiKit.Dim : UiKit.Faint, GameFont.Tiny,
                TextAnchor.UpperRight);
            TooltipHandler.TipRegion(barR.ExpandedBy(2f, 6f), "CC_FxNow_StrengthTip".Translate(PortraitFxNowMath.Num(row.strength), PortraitFxNowMath.Num(row.heading)).Resolve());
            right = barR.x - 8f;
            // The name and the version.
            Text.Font = GameFont.Small;
            float nameW = Mathf.Min(UiKit.KeptWidth(s.name, GameFont.Small) + 4f, Mathf.Max(40f, right - textX));
            UiKit.LabelFit(new Rect(textX, y + RowPad, nameW, 22f), s.name, dim ? UiKit.Dim : UiKit.Ink);
            if (!s.version.NullOrEmpty() && right - (textX + nameW + 6f) > 40f)
                UiKit.Pill(textX + nameW + 6f, y + RowPad + (22f - UiKit.PillHeight) / 2f, s.version, row.wonder ? UiKit.Gold : UiKit.Faint, null,
                    "CC_FxNow_VersionTip".Translate().Resolve(), right - (textX + nameW + 6f));
            if (whyH > 0f)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = dim ? UiKit.Dim : UiKit.Faint;
                Widgets.Label(new Rect(textX, y + RowPad + 22f, w - (textX - x) - 4f, whyH), s.why);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
            TooltipHandler.TipRegion(new Rect(x, y, Mathf.Max(0f, right - x), h), s.tip);
            return h;
        }

        /// <summary>The effects switched off that do not show now, each with its switch to draw it again.</summary>
        private float OffList(float w, float y)
        {
            if (offRows.Count == 0) return 0f;
            float start = y;
            y += UiKit.SectionTitle(0f, y, w, "CC_FxNow_Group_Off".Translate().Resolve(), offRows.Count, Glyph("Warning"), UiKit.Sour);
            foreach (var s in offRows) y += Row(0f, y, w, s);
            return y - start;
        }
    }
}
