using System;
using System.Collections.Generic;
using System.Globalization;

namespace ColonyCouncil
{
    /// <summary>The window "Effects showing now" in parts, as a player thinks of them.</summary>
    public enum PortraitFxGroup
    {
        /// <summary>The weather, the air and the sky's light, under the open sky.</summary>
        Weather,
        /// <summary>A fire, a lamp, the light falling into a room, the dark where they stand, the picture's corners.</summary>
        Light,
        /// <summary>Drawn on the person themselves, masked to their shape (a painted picture only).</summary>
        OnPerson,
        /// <summary>What they go through at the picture's edges, on every portrait of them (PortraitEffects).</summary>
        Edges,
        /// <summary>A painted version of the picture shown in its place: a condition or an expression.</summary>
        Painted
    }

    /// <summary>What they go through at a portrait's edges, each its own switch (<see cref="PortraitEffectLevels"/>).</summary>
    public enum PortraitEdgeFx
    {
        Bleed,
        Hurt,
        Stress,
        Breaking,
        Cold,
        Heat,
        Tired,
        High,
        Hunger,
        Dim
    }

    /// <summary>One reason an effect shows: a translation key and up to two values for it ({A} and {B}).</summary>
    public struct PortraitFxWhy
    {
        public string key, a, b;

        public PortraitFxWhy(string key, string a = null, string b = null)
        {
            this.key = key;
            this.a = a;
            this.b = b;
        }

        public override string ToString() => key + (a != null ? "(" + a + (b != null ? ", " + b : "") + ")" : "");
    }

    /// <summary>One row of the window: an effect drawn on the portrait now, or one that would be but is switched off.</summary>
    public sealed class PortraitFxNowRow
    {
        /// <summary>Its switch's word in the setting (<see cref="PortraitFxNowMath.Keys"/>); a painted row "painted:" or "face:" and the word.</summary>
        public string key;
        public PortraitFxGroup group;
        /// <summary>Which of its versions this person has now (from 0), and how many it has; -1 for an effect drawn one way only.</summary>
        public int version = -1, versions;
        /// <summary>The version is Quiet Wonders' own picture (the one after the effect's own).</summary>
        public bool wonder;
        /// <summary>How strongly it is drawn now (0 to 1), and where it is heading (as it comes in or goes).</summary>
        public float strength, heading;
        /// <summary>Switched off in this colony's settings: not drawn, <see cref="heading"/> what it would be.</summary>
        public bool off;
        public readonly List<PortraitFxWhy> why = new List<PortraitFxWhy>();

        public bool Painted => group == PortraitFxGroup.Painted;

        public override string ToString() => key + " " + strength.ToString("0.00", CultureInfo.InvariantCulture) + (off ? " off" : "");
    }

    /// <summary>
    /// What the large portrait draws on a person now, read from the face engine and the effects of what they go through
    /// while the window "Effects showing now" is open (UI/Faces/PortraitFxNow.cs, FaceEngineFxNow.cs). Plain values only, so
    /// Tools/Tests builds one by hand.
    /// </summary>
    public sealed class PortraitFxNowState
    {
        /// <summary>The setting "The backdrop alive".</summary>
        public bool alive = true;
        /// <summary>The effects round the person (FaceEngineFx) were drawn on the portrait a moment ago (it has a backdrop).</summary>
        public bool sceneDrawn;
        /// <summary>The effects on the person, masked to their shape, were drawn a moment ago (a painted picture).</summary>
        public bool onPersonDrawn;
        /// <summary>Each effect's strength as drawn now (after the switches), and what it would be (before them).</summary>
        public readonly float[] level = new float[PortraitFxMath.Count], target = new float[PortraitFxMath.Count];
        /// <summary>Each effect's version for this person now, and how many it has here (Quiet Wonders' one more where it lends one).</summary>
        public readonly int[] version = new int[PortraitFxMath.Count], versions = new int[PortraitFxMath.Count];
        /// <summary>What the effects were read from (the weather by its def name, the sky, a fire, a room ...).</summary>
        public PortraitFxScene scene;
        /// <summary>The weather's name as the game shows it.</summary>
        public string weatherLabel;
        /// <summary>The game conditions on the map and the world now, by def name, with their names as the game shows them.</summary>
        public readonly Dictionary<string, string> conditions = new Dictionary<string, string>();
        /// <summary>The temperature outdoors as the game writes it (in the player's own unit).</summary>
        public string tempText;
        /// <summary>The map's lightning on the picture now (after its switch, and before it), and the version it flashes in.</summary>
        public float flash, flashWant;
        public int flashVersion;
        /// <summary>The picture's darker corners now and as they would be; the fog or dust over the backdrop; the dark where they stand; a lamp's light on them.</summary>
        public float corners, cornersWant, haze, hazeWant, shade, shadeWant, lamp, lampWant;
        /// <summary>The light where they stand, as the game has it (0 dark to 1 full daylight).</summary>
        public float glow = 1f;
        /// <summary>The strongest fire near them and the lamp lighting them most, by their names as the game shows them.</summary>
        public string fireLabel, lampLabel;
        /// <summary>A hearth painted in the room's backdrop lights them (no lit fire near).</summary>
        public bool paintedHearth;
        /// <summary>How the worst illness shows on their skin (<see cref="PortraitEffectsMath.SickLook"/>).</summary>
        public byte sickLook;

        /// <summary>What they go through is drawn on the portrait (the setting, and its effects read for them a moment ago).</summary>
        public bool edgesDrawn;
        /// <summary>What they go through, as read from the game.</summary>
        public PortraitCondition condition = PortraitCondition.Calm;
        /// <summary>The edges' strengths drawn now (after the switches), and as they would be (before them).</summary>
        public PortraitEffectLevels edges, edgesWant;
        /// <summary>The game's names for what they have: the worst illness and its stage, hypothermia, heatstroke, malnutrition, blood loss, alcohol.</summary>
        public string sickLabel, sickStage, coldLabel, coldStage, heatLabel, heatStage, hungerLabel, hungerStage, bloodLabel, bloodStage, drunkLabel, drunkStage;
        /// <summary>The mental break they are in, and the drug they are high on, as the game names them.</summary>
        public string breakLabel, highLabel;

        /// <summary>The painted condition shown in place of their picture, and the painted expression on it ("" none).</summary>
        public string paintedCondition = "", paintedFace = "";
    }

    /// <summary>
    /// "Effects showing now" (the player, 6 December 2026: "it would be good if I can in-game ... when I right-click an image
    /// ... see which visual effects are currently active, so that I can say or see what is active or not, and can better give
    /// feedback on the different options"): the effects drawn on a person's large portrait at this moment, each by its name and
    /// version, its strength, and why in plain words; and a switch for each, kept in this colony's settings
    /// (<c>CouncilSettings.portraitFxOff</c>, the words switched off with commas between, so an effect added later starts on).
    /// The pure rules: the switches' words, which parts each switches off, the rows and their reasons from what was read.
    /// </summary>
    public static class PortraitFxNowMath
    {
        /// <summary>A strength below this is not drawn.</summary>
        public const float Shows = 0.01f;

        /// <summary>A row whose effect has gone stays in the window this long (seconds), so a blink or a flash can be read.</summary>
        public const float LingerSeconds = 3f;

        /// <summary>How often the open window reads the portrait again (seconds).</summary>
        public const float ReadEvery = 0.25f;

        public static readonly int EdgeCount = Enum.GetValues(typeof(PortraitEdgeFx)).Length;

        /// <summary>The light where they stand and a lamp's light, the corners and the haze: lights of the portrait that are no PortraitFx.</summary>
        public const string Lamp = "lamp", Shade = "shade", Corners = "corners", Haze = "haze";

        /// <summary>The words for what they go through at the edges, by <see cref="PortraitEdgeFx"/>.</summary>
        public static string EdgeKey(PortraitEdgeFx e) => "edge" + e.ToString().ToLowerInvariant();

        /// <summary>A scene effect's word: its name in small letters.</summary>
        public static string Key(PortraitFx fx) => fx.ToString().ToLowerInvariant();

        /// <summary>Every switch's word, in the window's order: the weather and sky, light and fire, on the person, at the edges.</summary>
        public static readonly string[] Keys = BuildKeys();

        private static string[] BuildKeys()
        {
            var keys = new List<string>();
            for (var fx = PortraitFx.Rain; fx <= PortraitFx.HeatWave; fx++) keys.Add(Key(fx));
            keys.Add(Key(PortraitFx.Lightning));
            keys.Add(Haze);
            foreach (var fx in new[] { PortraitFx.Firelight, PortraitFx.Embers, PortraitFx.Sparks, PortraitFx.Smoke }) keys.Add(Key(fx));
            keys.Add(Lamp);
            keys.Add(Key(PortraitFx.WindowLight));
            keys.Add(Key(PortraitFx.Motes));
            keys.Add(Shade);
            keys.Add(Corners);
            for (var fx = PortraitFx.Wet; fx <= PortraitFx.Asleep; fx++) keys.Add(Key(fx));
            foreach (PortraitEdgeFx e in Enum.GetValues(typeof(PortraitEdgeFx))) keys.Add(EdgeKey(e));
            return keys.ToArray();
        }

        /// <summary>The part of the window a switch's word belongs to.</summary>
        public static PortraitFxGroup GroupOf(string key)
        {
            if (key == null) return PortraitFxGroup.Weather;
            if (key.StartsWith("painted:", StringComparison.Ordinal) || key.StartsWith("face:", StringComparison.Ordinal)) return PortraitFxGroup.Painted;
            if (key.StartsWith("edge", StringComparison.Ordinal)) return PortraitFxGroup.Edges;
            if (key == Lamp || key == Shade || key == Corners) return PortraitFxGroup.Light;
            if (key == Haze) return PortraitFxGroup.Weather;
            if (!TryFx(key, out var fx)) return PortraitFxGroup.Weather;
            if (PortraitFxMath.OnPerson(fx)) return PortraitFxGroup.OnPerson;
            return fx >= PortraitFx.Firelight && fx <= PortraitFx.Motes ? PortraitFxGroup.Light : PortraitFxGroup.Weather;
        }

        private static readonly Dictionary<string, PortraitFx> byKey = ByKey();

        private static Dictionary<string, PortraitFx> ByKey()
        {
            var d = new Dictionary<string, PortraitFx>();
            foreach (PortraitFx fx in Enum.GetValues(typeof(PortraitFx))) d[Key(fx)] = fx;
            return d;
        }

        /// <summary>The scene effect a word names.</summary>
        public static bool TryFx(string key, out PortraitFx fx) => byKey.TryGetValue(key ?? "", out fx);

        /// <summary>The name's translation key: "CC_FxNow_Name_" and the word.</summary>
        public static string NameKey(string key) => "CC_FxNow_Name_" + key;

        /// <summary>What it draws, for its tooltip: "CC_FxNow_What_" and the word.</summary>
        public static string WhatKey(string key) => "CC_FxNow_What_" + key;

        /// <summary>The window's heading for a part: "CC_FxNow_Group_" and its name.</summary>
        public static string GroupKey(PortraitFxGroup g) => "CC_FxNow_Group_" + g;

        // ---------------- The switches ----------------

        /// <summary>Whether the setting's words switch <paramref name="key"/> off.</summary>
        public static bool IsOff(string offWords, string key) => SettingsWordsMath.Has(offWords, key);

        /// <summary>The setting with an effect switched on or off, the words in the window's order (any it does not know kept after them).</summary>
        public static string Switched(string offWords, string key, bool on) => SettingsWordsMath.Switched(offWords, key, on, true, Keys);

        /// <summary>The effects switched off, in the window's order (words a later Rimfolk wrote left out).</summary>
        public static List<string> OffKeys(string offWords)
        {
            var words = new HashSet<string>(SettingsWordsMath.Words(offWords));
            var list = new List<string>();
            foreach (var k in Keys)
                if (words.Contains(k))
                    list.Add(k);
            return list;
        }

        /// <summary>
        /// What the setting switches off, for the drawing: each scene effect by <see cref="PortraitFx"/>
        /// (<paramref name="scene"/>), each edge by <see cref="PortraitEdgeFx"/> (<paramref name="edge"/>), the lamp's light, the
        /// dark where they stand, the corners and the haze. Returns whether anything is off.
        /// </summary>
        public static bool Flags(string offWords, bool[] scene, bool[] edge, out bool lamp, out bool shade, out bool corners, out bool haze)
        {
            var words = new HashSet<string>(SettingsWordsMath.Words(offWords));
            bool any = false;
            for (int i = 0; i < scene.Length && i < PortraitFxMath.Count; i++) any |= scene[i] = words.Contains(Key((PortraitFx)i));
            for (int i = 0; i < edge.Length && i < EdgeCount; i++) any |= edge[i] = words.Contains(EdgeKey((PortraitEdgeFx)i));
            lamp = words.Contains(Lamp);
            shade = words.Contains(Shade);
            corners = words.Contains(Corners);
            haze = words.Contains(Haze);
            return any || lamp || shade || corners || haze;
        }

        /// <summary>The edges' strengths with those switched off at nothing (asleep, drawn only on the person, is not an edge).</summary>
        public static PortraitEffectLevels MaskEdges(PortraitEffectLevels e, bool[] edge)
        {
            if (edge == null) return e;
            bool Off(PortraitEdgeFx x) => (int)x < edge.Length && edge[(int)x];
            if (Off(PortraitEdgeFx.Bleed)) e.bleed = 0f;
            if (Off(PortraitEdgeFx.Hurt)) e.hurt = 0f;
            if (Off(PortraitEdgeFx.Stress)) e.stress = 0f;
            if (Off(PortraitEdgeFx.Breaking)) e.breaking = 0f;
            if (Off(PortraitEdgeFx.Cold)) e.cold = 0f;
            if (Off(PortraitEdgeFx.Heat)) e.heat = 0f;
            if (Off(PortraitEdgeFx.Tired)) e.tired = 0f;
            if (Off(PortraitEdgeFx.High)) e.high = 0f;
            if (Off(PortraitEdgeFx.Hunger)) e.hunger = 0f;
            if (Off(PortraitEdgeFx.Dim)) e.dim = 0f;
            return e;
        }

        /// <summary>One edge's strength in a set of levels.</summary>
        public static float EdgeLevel(PortraitEffectLevels e, PortraitEdgeFx x)
        {
            switch (x)
            {
                case PortraitEdgeFx.Bleed: return e.bleed;
                case PortraitEdgeFx.Hurt: return e.hurt;
                case PortraitEdgeFx.Stress: return e.stress;
                case PortraitEdgeFx.Breaking: return e.breaking;
                case PortraitEdgeFx.Cold: return e.cold;
                case PortraitEdgeFx.Heat: return e.heat;
                case PortraitEdgeFx.Tired: return e.tired;
                case PortraitEdgeFx.High: return e.high;
                case PortraitEdgeFx.Hunger: return e.hunger;
                default: return e.dim;
            }
        }

        // ---------------- Where the weathers and conditions come from ----------------

        /// <summary>
        /// The weathers (words in their def names) and the game conditions (def names) that bring an effect, as
        /// <see cref="PortraitFxMath.Targets"/> reads them: for the reasons the window gives. Empty for one that comes from the
        /// rain's or snow's rate, the season, the hour or the person.
        /// </summary>
        public static void Sources(PortraitFx fx, out string[] weathers, out string[] conditions)
        {
            weathers = None;
            conditions = None;
            switch (fx)
            {
                case PortraitFx.Whiteout:
                    weathers = new[] { "whiteout", "blizzard" };
                    conditions = new[] { "VEE_Whiteout" };
                    return;
                case PortraitFx.Hail:
                    weathers = new[] { "hail" };
                    conditions = new[] { "Council_Hail" };
                    return;
                case PortraitFx.Hurricane:
                    weathers = new[] { "hurricane" };
                    conditions = new[] { "VEE_RagingWind" };
                    return;
                case PortraitFx.PetalStorm:
                    weathers = new[] { "petalstorm" };
                    return;
                case PortraitFx.Rainbow:
                    weathers = new[] { "rainbow" };
                    conditions = new[] { "DoubleRainbow" };
                    return;
                case PortraitFx.AshRain:
                    weathers = new[] { "volcanicash" };
                    return;
                case PortraitFx.PsychicRain:
                    weathers = new[] { "psychicrain", "psychicstorm" };
                    conditions = new[] { "PsychicRain" };
                    return;
                case PortraitFx.HealingRain:
                    weathers = new[] { "healingrain", "fertilerains" };
                    conditions = new[] { "VEE_FertileRainsGameCondition" };
                    return;
                case PortraitFx.Darkness:
                    weathers = new[] { "unnaturaldarkness", "longnight", "forsaken" };
                    conditions = new[] { "UnnaturalDarkness", "VEE_LongNight" };
                    return;
                case PortraitFx.Fireflies:
                    conditions = new[] { "Council_Fireflies" };
                    return;
                case PortraitFx.Dust:
                    weathers = new[] { "dust", "sand" };
                    return;
                case PortraitFx.Aurora:
                    conditions = new[] { "Aurora" };
                    return;
                case PortraitFx.Eclipse:
                    conditions = new[] { "Eclipse", "AA_Eclipse", "SunBlocker", "DarkenedSkies" };
                    return;
                case PortraitFx.Toxic:
                    weathers = new[] { "toxicdust", "toxrain", "toxicrain" };
                    conditions = new[] { "ToxicFallout", "NuclearFallout", "RadioactiveFallout", "NoxiousHaze" };
                    return;
                case PortraitFx.HeatWave:
                    weathers = new[] { "swelter" };
                    conditions = new[] { "HeatWave", "AB_VolcanicHeatWave", "UnnaturalHeat", "HeatVentHeat", "VEE_Scorch" };
                    return;
            }
        }

        private static readonly string[] None = new string[0];

        // ---------------- The rows ----------------

        /// <summary>
        /// The window's rows for what was read, in its order: each effect drawn now or switched off while it would be drawn,
        /// with its version, its strength now and where it is heading, and why. The effects round the person only where the
        /// portrait was drawn with them, those on the person only on a painted picture, the edges only where they are drawn.
        /// </summary>
        public static List<PortraitFxNowRow> Rows(PortraitFxNowState st, string offWords)
        {
            var rows = new List<PortraitFxNowRow>();
            if (st == null) return rows;
            var off = new HashSet<string>(SettingsWordsMath.Words(offWords));
            foreach (var key in Keys)
            {
                var row = RowOf(st, key, off.Contains(key));
                if (row != null) rows.Add(row);
            }
            if (!string.IsNullOrEmpty(st.paintedCondition))
            {
                var r = new PortraitFxNowRow { key = "painted:" + st.paintedCondition, group = PortraitFxGroup.Painted, strength = 1f, heading = 1f };
                r.why.Add(new PortraitFxWhy("CC_PortraitAbout_CondWhen_" + st.paintedCondition));
                rows.Add(r);
            }
            if (!string.IsNullOrEmpty(st.paintedFace))
            {
                var r = new PortraitFxNowRow { key = "face:" + st.paintedFace, group = PortraitFxGroup.Painted, strength = 1f, heading = 1f };
                r.why.Add(new PortraitFxWhy("CC_PortraitAbout_FaceWhen_" + st.paintedFace));
                rows.Add(r);
            }
            return rows;
        }

        /// <summary>One effect's row, or null where it is not drawn and would not be.</summary>
        private static PortraitFxNowRow RowOf(PortraitFxNowState st, string key, bool off)
        {
            var group = GroupOf(key);
            float now, want;
            int version = -1, versions = 0;
            bool wonder = false;
            if (group == PortraitFxGroup.Edges)
            {
                if (!st.edgesDrawn) return null;
                var x = EdgeOf(key);
                now = EdgeLevel(st.edges, x);
                want = EdgeLevel(st.edgesWant, x);
            }
            else if (key == Lamp || key == Shade || key == Corners || key == Haze)
            {
                if (!st.sceneDrawn) return null;
                now = key == Lamp ? st.lamp : key == Shade ? st.shade : key == Corners ? st.corners : st.haze;
                want = key == Lamp ? st.lampWant : key == Shade ? st.shadeWant : key == Corners ? st.cornersWant : st.hazeWant;
            }
            else if (TryFx(key, out var fx))
            {
                if (!st.sceneDrawn || PortraitFxMath.OnPerson(fx) && !st.onPersonDrawn) return null;
                if (fx == PortraitFx.Lightning)
                {
                    now = st.flash;
                    want = st.flashWant;
                    version = st.flashVersion;
                    versions = PortraitFxMath.Versions(fx);
                }
                else
                {
                    now = st.level[(int)fx];
                    want = st.target[(int)fx];
                    if (HasVersions(fx))
                    {
                        version = st.version[(int)fx];
                        versions = Math.Max(st.versions[(int)fx], PortraitFxMath.Versions(fx));
                        wonder = version >= PortraitFxMath.Versions(fx);
                    }
                }
            }
            else return null;
            if (off) now = 0f;
            if (now < Shows && want < Shows) return null;
            var row = new PortraitFxNowRow
            {
                key = key, group = group, strength = Clamp01(now), heading = Clamp01(want), off = off, version = version, versions = versions, wonder = wonder
            };
            Why(st, key, row.why);
            return row;
        }

        /// <summary>Whether an effect is drawn in versions of its own (sleep is drawn one way: the person and the edges darker, the breath slower).</summary>
        public static bool HasVersions(PortraitFx fx) => fx != PortraitFx.Asleep;

        /// <summary>The edge a word names.</summary>
        public static PortraitEdgeFx EdgeOf(string key)
        {
            foreach (PortraitEdgeFx e in Enum.GetValues(typeof(PortraitEdgeFx)))
                if (EdgeKey(e) == key)
                    return e;
            return PortraitEdgeFx.Dim;
        }

        // ---------------- Why each shows ----------------

        /// <summary>The reasons an effect shows, in plain words, from what was read.</summary>
        public static void Why(PortraitFxNowState st, string key, List<PortraitFxWhy> why)
        {
            var s = st.scene;
            if (key.StartsWith("edge", StringComparison.Ordinal))
            {
                EdgeWhy(st, EdgeOf(key), why);
                return;
            }
            switch (key)
            {
                case Lamp:
                    why.Add(Lit(st.lampLabel, "CC_FxNow_Why_LampSome"));
                    why.Add(new PortraitFxWhy(s.room ? "CC_FxNow_Why_InRoom" : "CC_FxNow_Why_Outdoors"));
                    return;
                case Shade:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_LightAt", Num(st.glow)));
                    why.Add(new PortraitFxWhy(s.room ? "CC_FxNow_Why_InRoom" : "CC_FxNow_Why_Outdoors"));
                    return;
                case Corners:
                    why.Add(new PortraitFxWhy(st.alive ? "CC_FxNow_Why_Always" : "CC_FxNow_Why_HeavyWeather"));
                    return;
                case Haze:
                    why.Add(Weather(st));
                    return;
            }
            if (!TryFx(key, out var fx)) return;
            switch (fx)
            {
                case PortraitFx.Rain:
                    why.Add(Weather(st));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_RainRate", Num(s.rain)));
                    return;
                case PortraitFx.Snow:
                    why.Add(Weather(st));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_SnowRate", Num(s.snow)));
                    return;
                case PortraitFx.Whiteout:
                    Named(st, fx, why);
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_SnowRate", Num(s.snow)));
                    if (s.wind > 1f) why.Add(new PortraitFxWhy("CC_FxNow_Why_Wind", Num(s.wind)));
                    return;
                case PortraitFx.Hurricane:
                    Named(st, fx, why);
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Wind", Num(s.wind)));
                    return;
                case PortraitFx.Lightning:
                    why.Add(Weather(st));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Flash"));
                    return;
                case PortraitFx.Leaves:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Autumn", s.trees.ToString(CultureInfo.InvariantCulture)));
                    return;
                case PortraitFx.Petals:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Spring", (s.trees + s.flowers).ToString(CultureInfo.InvariantCulture)));
                    return;
                case PortraitFx.Fireflies:
                    if (!Conditions(st, fx, why)) why.Add(new PortraitFxWhy("CC_FxNow_Why_WarmNight"));
                    return;
                case PortraitFx.Moths:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_LightNight"));
                    return;
                case PortraitFx.Dust:
                    if (!Named(st, fx, why, false))
                    {
                        why.Add(new PortraitFxWhy("CC_FxNow_Why_DryWind"));
                        why.Add(new PortraitFxWhy("CC_FxNow_Why_Wind", Num(s.wind)));
                    }
                    return;
                case PortraitFx.CloudShadows:
                    why.Add(Weather(st));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Day"));
                    return;
                case PortraitFx.LowSun:
                case PortraitFx.SunRim:
                    why.Add(new PortraitFxWhy(PortraitFxMath.Morning(s.hour) ? "CC_FxNow_Why_Dawn" : "CC_FxNow_Why_Dusk"));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Hour", Hour(s.hour)));
                    return;
                case PortraitFx.Moonlight:
                case PortraitFx.MoonRim:
                    why.Add(new PortraitFxWhy(MoonKey(s.moon)));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Hour", Hour(s.hour)));
                    return;
                case PortraitFx.Aurora:
                    if (!Conditions(st, fx, why)) why.Add(new PortraitFxWhy("CC_FxNow_Why_FarNorth"));
                    return;
                case PortraitFx.HeatWave:
                    if (!Named(st, fx, why, false)) why.Add(new PortraitFxWhy("CC_FxNow_Why_Hot", st.tempText ?? Num(s.temp)));
                    return;
                case PortraitFx.Firelight:
                case PortraitFx.Embers:
                    if (st.paintedHearth) why.Add(new PortraitFxWhy("CC_FxNow_Why_Hearth"));
                    else
                    {
                        why.Add(Lit(st.fireLabel));
                        why.Add(new PortraitFxWhy(s.room ? "CC_FxNow_Why_InRoom" : "CC_FxNow_Why_Outdoors"));
                    }
                    return;
                case PortraitFx.Sparks:
                case PortraitFx.Smoke:
                    why.Add(Lit(st.fireLabel));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_FireBig"));
                    return;
                case PortraitFx.WindowLight:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_RoofOpen"));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_SunAt", Num(s.sun)));
                    return;
                case PortraitFx.Motes:
                    why.Add(new PortraitFxWhy(st.target[(int)PortraitFx.WindowLight] > Shows ? "CC_FxNow_Why_InDaylight"
                        : st.target[(int)PortraitFx.Firelight] > 0.3f ? "CC_FxNow_Why_InFirelight" : "CC_FxNow_Why_InLamplight"));
                    return;
                case PortraitFx.Wet:
                    if (s.wet > Shows) why.Add(new PortraitFxWhy("CC_FxNow_Why_Soaking"));
                    if (s.open && s.rain > 0.15f) why.Add(new PortraitFxWhy("CC_FxNow_Why_OutInRain"));
                    if (why.Count == 0) why.Add(new PortraitFxWhy("CC_FxNow_Why_Drying"));
                    return;
                case PortraitFx.SnowCap:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_SnowOn"));
                    return;
                case PortraitFx.Frozen:
                    why.Add(Hediff(st.coldLabel, st.coldStage, "CC_FxNow_Why_Cold"));
                    return;
                case PortraitFx.Sick:
                    why.Add(Hediff(st.sickLabel, st.sickStage, "CC_FxNow_Why_Ill"));
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_ShowsAs_" + Math.Min((int)st.sickLook, 3)));
                    return;
                case PortraitFx.Hot:
                    why.Add(Hediff(st.heatLabel, st.heatStage, "CC_FxNow_Why_Heat"));
                    return;
                case PortraitFx.Bleeding:
                    Bleeding(st, why);
                    return;
                case PortraitFx.Asleep:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Asleep"));
                    return;
                default:
                    Named(st, fx, why);
                    return;
            }
        }

        private static void EdgeWhy(PortraitFxNowState st, PortraitEdgeFx x, List<PortraitFxWhy> why)
        {
            var c = st.condition;
            switch (x)
            {
                case PortraitEdgeFx.Bleed:
                    Bleeding(st, why);
                    return;
                case PortraitEdgeFx.Hurt:
                    if (c.pain > 0.15f) why.Add(new PortraitFxWhy("CC_FxNow_Why_Pain", Pct(c.pain)));
                    if (c.health < 0.8f) why.Add(new PortraitFxWhy("CC_FxNow_Why_Health", Pct(c.health)));
                    return;
                case PortraitEdgeFx.Stress:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Mood", Pct(c.mood), Pct(c.minor)));
                    return;
                case PortraitEdgeFx.Breaking:
                    why.Add(string.IsNullOrEmpty(st.breakLabel) ? new PortraitFxWhy("CC_FxNow_Why_Breaking") : new PortraitFxWhy("CC_FxNow_Why_BreakingIn", st.breakLabel));
                    return;
                case PortraitEdgeFx.Cold:
                    why.Add(Hediff(st.coldLabel, st.coldStage, "CC_FxNow_Why_Cold"));
                    return;
                case PortraitEdgeFx.Heat:
                    why.Add(Hediff(st.heatLabel, st.heatStage, "CC_FxNow_Why_Heat"));
                    return;
                case PortraitEdgeFx.Tired:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Rest", Pct(c.rest)));
                    return;
                case PortraitEdgeFx.High:
                    if (c.drunk > 0.01f) why.Add(Hediff(st.drunkLabel, st.drunkStage, "CC_FxNow_Why_Drunk"));
                    if (c.high) why.Add(string.IsNullOrEmpty(st.highLabel) ? new PortraitFxWhy("CC_FxNow_Why_High") : new PortraitFxWhy("CC_FxNow_Why_Named", st.highLabel));
                    if (why.Count == 0) why.Add(new PortraitFxWhy("CC_FxNow_Why_High"));
                    return;
                case PortraitEdgeFx.Hunger:
                    why.Add(Hediff(st.hungerLabel, st.hungerStage, "CC_FxNow_Why_Hungry"));
                    return;
                default:
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Unconscious"));
                    return;
            }
        }

        /// <summary>Bleeding: the game's rate as a share of their blood a day, and the blood already lost.</summary>
        private static void Bleeding(PortraitFxNowState st, List<PortraitFxWhy> why)
        {
            var c = st.condition;
            if (c.bleed > 0.001f) why.Add(new PortraitFxWhy("CC_FxNow_Why_Bleeding", Pct(c.bleed)));
            if (!string.IsNullOrEmpty(st.bloodLabel)) why.Add(Hediff(st.bloodLabel, st.bloodStage, "CC_FxNow_Why_BloodLost"));
            if (why.Count == 0) why.Add(new PortraitFxWhy("CC_FxNow_Why_BloodLost"));
        }

        /// <summary>A health condition by the game's name and stage ("malaria, minor"), or a plain word where the game gave none.</summary>
        private static PortraitFxWhy Hediff(string label, string stage, string fallback)
        {
            if (string.IsNullOrEmpty(label)) return new PortraitFxWhy(fallback);
            return string.IsNullOrEmpty(stage) ? new PortraitFxWhy("CC_FxNow_Why_Named", label) : new PortraitFxWhy("CC_FxNow_Why_NamedStage", label, stage);
        }

        /// <summary>A fire or lamp lit near them, by its name.</summary>
        private static PortraitFxWhy Lit(string label, string none = "CC_FxNow_Why_LitSome") => string.IsNullOrEmpty(label) ? new PortraitFxWhy(none) : new PortraitFxWhy("CC_FxNow_Why_Lit", label);

        private static PortraitFxWhy Weather(PortraitFxNowState st) =>
            new PortraitFxWhy("CC_FxNow_Why_Weather", string.IsNullOrEmpty(st.weatherLabel) ? st.scene.weather ?? "" : st.weatherLabel);

        /// <summary>
        /// The weather by name where its def name brings the effect (<paramref name="weatherFirst"/>: the weather's name even
        /// where it does not), then each game condition that brings it. Returns whether any was named.
        /// </summary>
        private static bool Named(PortraitFxNowState st, PortraitFx fx, List<PortraitFxWhy> why, bool weatherFirst = true)
        {
            Sources(fx, out var weathers, out _);
            string w = (st.scene.weather ?? "").ToLowerInvariant();
            bool named = false;
            foreach (var word in weathers)
                if (w.Contains(word))
                {
                    why.Add(Weather(st));
                    named = true;
                    break;
                }
            named |= Conditions(st, fx, why);
            if (!named && weatherFirst)
            {
                why.Add(Weather(st));
                named = true;
            }
            return named;
        }

        /// <summary>Each game condition now that brings the effect, by its name. Returns whether there was one.</summary>
        private static bool Conditions(PortraitFxNowState st, PortraitFx fx, List<PortraitFxWhy> why)
        {
            Sources(fx, out _, out var conditions);
            bool any = false;
            foreach (var c in conditions)
                if (st.conditions.TryGetValue(c, out string label))
                {
                    why.Add(new PortraitFxWhy("CC_FxNow_Why_Condition", string.IsNullOrEmpty(label) ? c : label));
                    any = true;
                }
            return any;
        }

        /// <summary>The moon by its face tonight (GodsOnMapMath.MoonLight: 0.4 thin, 0.7 half, 1 full).</summary>
        public static string MoonKey(float moon) => moon >= 0.9f ? "CC_FxNow_Why_MoonFull" : moon >= 0.55f ? "CC_FxNow_Why_MoonHalf" : "CC_FxNow_Why_MoonThin";

        /// <summary>An hour of the day as a clock shows it ("18:40").</summary>
        public static string Hour(float hour)
        {
            if (float.IsNaN(hour)) hour = 0f;
            int minutes = (int)Math.Round(Math.Max(0f, Math.Min(23.99f, hour)) * 60f);
            if (minutes >= 24 * 60) minutes = 24 * 60 - 1;
            return (minutes / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (minutes % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>A strength or a rate with one figure after the point ("0.6").</summary>
        public static string Num(float v) => (float.IsNaN(v) ? 0f : v).ToString("0.0", CultureInfo.InvariantCulture);

        /// <summary>A share as a percentage ("40%").</summary>
        public static string Pct(float v) => Math.Round((float.IsNaN(v) ? 0f : v) * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : float.IsNaN(v) ? 0f : v;

        // ---------------- How each row looks ----------------

        /// <summary>
        /// The colour a row's swatch and bar are drawn in: each effect's own paint, as the face engine draws it (the rain's
        /// blue-grey, a fire's orange, frost's white, the blood's red, the dark's navy).
        /// </summary>
        public static void Swatch(string key, out byte r, out byte g, out byte b)
        {
            uint c = SwatchRgb(key);
            r = (byte)(c >> 16);
            g = (byte)(c >> 8);
            b = (byte)c;
        }

        private static uint SwatchRgb(string key)
        {
            switch (key)
            {
                case "rain": return 0x96B4DC;
                case "snow": return 0xF0F5FF;
                case "whiteout": return 0xE1E8F0;
                case "hail": return 0xC8D7E6;
                case "hurricane": return 0x6E825A;
                case "petalstorm": return 0xF096BE;
                case "rainbow": return 0xC8AAFF;
                case "ashrain": return 0x8C7A68;
                case "psychicrain": return 0xA06EFF;
                case "healingrain": return 0x78FFA0;
                case "darkness": return 0x2A2A44;
                case "leaves": return 0xC87832;
                case "petals": return 0xFFBED2;
                case "fireflies": return 0xDCFF78;
                case "moths": return 0xC8BEAA;
                case "dust": return 0xC8AA70;
                case "cloudshadows": return 0x5A6478;
                case "lowsun": return 0xFFBE6E;
                case "moonlight": return 0x8CAAFF;
                case "aurora": return 0x5AFFA0;
                case "eclipse": return 0xFFAB59;
                case "toxic": return 0xB2C752;
                case "heatwave": return 0xFFC878;
                case "lightning": return 0xEBDBFF;
                case Haze: return 0xC8CDD2;
                case "firelight": return 0xFF9E4D;
                case "embers": return 0xFF7828;
                case "sparks": return 0xFFECAA;
                case "smoke": return 0x78787F;
                case Lamp: return 0xFFF0D7;
                case "windowlight": return 0xFFF6DE;
                case "motes": return 0xE6DCBE;
                case Shade: return 0x1C2030;
                case Corners: return 0x18181C;
                case "wet": return 0x5A78AA;
                case "snowcap": return 0xFAFCFF;
                case "sunrim": return 0xFFC896;
                case "moonrim": return 0x8CAAFF;
                case "frozen": return 0xE2F0FF;
                case "sick": return 0xE1D7BE;
                case "hot": return 0xE66040;
                case "bleeding": return 0x96080A;
                case "asleep": return 0x28325A;
                case "edgebleed": return 0x96080A;
                case "edgehurt": return 0xAF1614;
                case "edgestress": return 0x3C3A42;
                case "edgebreaking": return 0x50061A;
                case "edgecold": return 0xE2F0FF;
                case "edgeheat": return 0xFF8A28;
                case "edgetired": return 0x464050;
                case "edgehigh": return 0xFF5CC8;
                case "edgehunger": return 0xECE5D4;
                case "edgedim": return 0x303038;
                default: return key != null && key.StartsWith("face:", StringComparison.Ordinal) ? 0xD9C9A3u : 0xB8A47Eu;
            }
        }

        /// <summary>
        /// The glyph drawn in a row's swatch (Rimfolk's icons, Textures/ColonyCouncil/Icons), or null for a plain disc of its
        /// colour. A fire's and a lamp's rows show the game's own icon of the fire or the lamp instead, where it is known.
        /// </summary>
        public static string Glyph(string key)
        {
            switch (key)
            {
                case "rain":
                case "psychicrain":
                    return "WxRain";
                case "snow":
                case "whiteout":
                case "snowcap":
                    return "WxSnow";
                case "hail": return "WxHail";
                case "hurricane": return "WxTornado";
                case "petalstorm":
                case "leaves":
                case "dust":
                    return "WxWind";
                case "healingrain":
                case "petals":
                    return "WxSprout";
                case "darkness":
                case "moonlight":
                case "moonrim":
                case "asleep":
                    return "WxMoon";
                case "cloudshadows": return "WxCloud";
                case "lowsun":
                case "windowlight":
                case "rainbow":
                    return "WxDaylight";
                case "sunrim":
                case "eclipse":
                    return "WxSun";
                case "toxic":
                case "ashrain":
                case "smoke":
                case Haze:
                    return "WxFog";
                case "heatwave": return "WxHeat";
                case "lightning": return "WxStorm";
                case "firelight":
                case "embers":
                case "sparks":
                    return "WxFireOut";
                case "wet":
                case "bleeding":
                case "edgebleed":
                    return "WxDrop";
                case "frozen":
                case "edgecold":
                    return "WxCold";
                case "hot":
                case "edgeheat":
                    return "WxHot";
                case "sick":
                case "edgehurt":
                case "edgedim":
                    return "Vitals";
                case "edgestress": return "Strain";
                case "edgebreaking": return "Warning";
                case "edgehunger": return "CatFood";
                case "edgehigh": return "Heart";
                case "edgetired": return "DayOff";
                default: return key != null && (key.StartsWith("painted:", StringComparison.Ordinal) || key.StartsWith("face:", StringComparison.Ordinal)) ? "ColonistCard" : null;
            }
        }

        /// <summary>Whether a row's swatch shows the game's icon of what lights them (a fire's rows, the lamp's), where one is known.</summary>
        public static bool ThingIcon(string key) => key == Lamp || key == "firelight" || key == "embers" || key == "sparks" || key == "smoke";

        /// <summary>
        /// A colour light enough to read as a bar on the window's dark ground: one darker than <paramref name="least"/> (its
        /// lightness, 0 to 1) is drawn that much lighter, toward white.
        /// </summary>
        public static void Readable(byte r, byte g, byte b, float least, out byte rr, out byte rg, out byte rb)
        {
            float l = Lightness(r, g, b);
            float k = l >= least ? 0f : Math.Min(1f, (least - l) / Math.Max(0.01f, 1f - l));
            rr = (byte)Math.Round(r + (255 - r) * k);
            rg = (byte)Math.Round(g + (255 - g) * k);
            rb = (byte)Math.Round(b + (255 - b) * k);
        }

        /// <summary>A colour's lightness as the eye sees it (0 black to 1 white).</summary>
        public static float Lightness(byte r, byte g, byte b) => (0.2126f * r + 0.7152f * g + 0.0722f * b) / 255f;

        /// <summary>The words "version 2 of 6" are built from these: the version from 1, as many as it has.</summary>
        public static int ShownVersion(int version) => version + 1;
    }
}
