using ColonyCouncil;

/// <summary>
/// The large portrait's effects near the person and on them (the player's pick of 5 December 2026: a fire's light with its
/// embers, sparks and smoke; the light falling into a room and the dust in it; wet, snow settled on them, the light of the
/// fire and the low sun on their edges, and what they go through; "different kind of animations and angles and intervals
/// and patterns" between the versions). The pure rules: what each should be, how quickly it comes and goes, the numbers
/// the versions draw with and that they differ in motion, not only in colour; the person's shape read from a picture; and
/// the seams in the game.
/// </summary>
public static class PortraitFxNearTests
{
    private static PortraitFxScene In(bool room = false, float sun = 1f, float fire = 0f, float big = 0f, float rain = 0f, float snow = 0f, bool open = false) =>
        new PortraitFxScene
        {
            open = open, room = room, skyIn = room, sun = sun, hour = 13f, fire = fire, fireBig = big, rain = rain, snow = snow, weather = open ? "Rain" : null, conditions = new HashSet<string>()
        };

    private static float L(float[] t, PortraitFx fx) => t[(int)fx];

    // ---------------- As the proposals page drew them (the player, 6 December 2026) ----------------

    /// <summary>
    /// The player, 6 December 2026: "Please ensure all the effects are really shown exactly the way as in the preview as
    /// much as you can ... the lighting, how it's only part of the body that's then kind of highlighted". The light on the
    /// person, from one side across them, added as light adds; and wet, snow, frost, sickness, bleeding and sleep by the
    /// page's own numbers.
    /// </summary>
    private static void AsOnThePage(string root, Action<bool, string> C)
    {
        // A person from column 10 to 29 of 40, ten rows.
        int w = 40, h = 10;
        var px = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        for (int x = 10; x < 30; x++)
        {
            int i = (y * w + x) * 4;
            px[i] = 100;
            px[i + 1] = 80;
            px[i + 2] = 60;
            px[i + 3] = 255;
        }
        PortraitPersonMath.Extent(px, w, h, out float left, out float right);
        C(Math.Abs(left - 0.25f) < 1e-4f && Math.Abs(right - 0.75f) < 1e-4f, "how far across the person reaches, from their own pixels");
        PortraitPersonMath.Extent(new byte[w * h * 4], w, h, out float l0, out float r0);
        C(l0 == 0f && r0 == 1f, "nobody there: the whole width");
        float span = right - left;
        C(Math.Abs(PortraitPersonMath.Across(left + 0.03f * span, left, right, true) - 1f) < 1e-4f
          && PortraitPersonMath.Across(left + 0.40f * span, left, right, true) < 1e-4f
          && Math.Abs(PortraitPersonMath.Across(left + 0.215f * span, left, right, true) - 0.5f) < 1e-3f,
            "a light from the left: full at their edge, half way at a fifth of the way across, gone at 40%, as the page's gradient");
        C(Math.Abs(PortraitPersonMath.Across(right - 0.1f * span, left, right, false) - PortraitPersonMath.Across(left + 0.1f * span, left, right, true)) < 1e-4f,
            "from the right the same, mirrored");
        var lit = PortraitPersonMath.Lit(px, w, h, left, right, true, 255, 160, 80, PortraitPersonMath.FireLight);
        int near = (5 * w + 10) * 4, far = (5 * w + 28) * 4, none = (5 * w + 2) * 4;
        C(lit[near + 3] == 255 && lit[near] == 253 && lit[near + 1] == 176 && lit[near + 2] == 108, "the near edge lit: its own colour with the light added");
        C(lit[far + 3] == 0 && lit[none + 3] == 0, "the far side and the air untouched");
        // Laid over the picture at a strength, it adds that much of the light where the light reaches: as the page's 'lighter'.
        int mid = (5 * w + 14) * 4;
        float g = PortraitPersonMath.Across((14 + 0.5f) / w, left, right, true), strength = 0.7f;
        float drawn = lit[mid + 3] / 255f * strength;
        float red = px[mid] * (1f - drawn) + lit[mid] * drawn, wanted = px[mid] + strength * g * 255f * PortraitPersonMath.FireLight;
        C(g > 0.2f && g < 0.9f && Math.Abs(red - wanted) < 1.5f, "the lit picture over the person adds the light by its reach and strength, as light adds");
        PortraitPersonMath.SunLight(0, true, out byte dr, out byte dg, out byte db);
        PortraitPersonMath.SunLight(0, false, out byte er, out byte eg, out byte eb);
        PortraitPersonMath.MoonColour(0, out byte mr, out byte mg, out byte mb);
        C(dr == 255 && dg == 200 && db == 150 && er == 255 && eg == 140 && eb == 70 && mr == 140 && mg == 170 && mb == 255,
            "the page's colours: dawn's pale gold, dusk's deep orange, the moon's blue");
        C(PortraitPersonMath.FireLight == 0.6f && PortraitPersonMath.DawnLight == 0.45f && PortraitPersonMath.DuskLight == 0.5f && PortraitPersonMath.MoonLight == 0.45f && PortraitPersonMath.NightOnPerson == 0.35f,
            "the page's strengths: the hearth 0.6, dawn 0.45, dusk 0.5, the night 0.45 over its blue at 0.35");

        // The head's oval: the person near the head, nothing far below it.
        int mw = 40, mh = 50;
        var a = new float[mw * mh];
        for (int i = 0; i < a.Length; i++) a[i] = 1f;
        var head = PortraitPersonMath.Head(a, mw, mh, 0.5f, 0.3f, 0.3f);
        C(head[(int)((1f - 0.3f) * mh) * mw + mw / 2] > 0.95f && head[2 * mw + mw / 2] == 0f, "the face's oval where the head is, none at the foot");

        // Asleep, the breath slower and deeper; awake as before.
        float most = 0f, mostAwake = 0f;
        for (int i = 0; i < 600; i++)
        {
            most = Math.Max(most, FacePoseMath.Breath(i * 0.01f * FacePoseMath.SleepBreathSeconds, 7, 1f));
            mostAwake = Math.Max(mostAwake, FacePoseMath.Breath(i * 0.01f * FacePoseMath.BreathSeconds, 7, 0f));
        }
        C(Math.Abs(most - (1f + FacePoseMath.SleepBreathDepth)) < 1e-3f && Math.Abs(mostAwake - (1f + FacePoseMath.BreathDepth)) < 1e-3f
          && FacePoseMath.SleepBreathSeconds > FacePoseMath.BreathSeconds && FacePoseMath.SleepBreathDepth > FacePoseMath.BreathDepth,
            "asleep the breath slower and deeper, awake as it was");

        // A closed room is dark by day: the light falls in only where the sky reaches it.
        var closed = In(room: true, sun: 1f);
        closed.skyIn = false;
        C(L(PortraitFxMath.Targets(closed), PortraitFx.WindowLight) == 0f && L(PortraitFxMath.Targets(In(room: true, sun: 1f)), PortraitFx.WindowLight) > 0.5f,
            "light falling into a room by day only where part of it is open to the sky");

        string near2 = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "Faces", "FaceEngineFxNear.cs"));
        string Block(string fx)
        {
            int i = near2.IndexOf("FxEach(v, PortraitFx." + fx + ", (ver, a) =>", StringComparison.Ordinal);
            int j = near2.IndexOf("FxEach(v, PortraitFx.", i + 10, StringComparison.Ordinal);
            return i < 0 ? "" : near2.Substring(i, (j < 0 ? near2.Length : j) - i);
        }
        string sun = Block("SunRim"), moon = Block("MoonRim"), fire = near2.Substring(near2.IndexOf("// A fire's, flickering", StringComparison.Ordinal), 700);
        C(sun.Contains("Light(morning,") && !sun.Contains("m.sideL") && !sun.Contains("m.rimL") && moon.Contains("Light(") && moon.Contains("Mask(m.body, FxPaint(20, 30, 70), PortraitPersonMath.NightOnPerson") && !moon.Contains("m.rimL")
          && fire.Contains("Light(true,") && fire.Contains("Light(false,") && !fire.Contains("Mask("),
            "the sun's, the moon's and a fire's light across the person as light adds, no longer a coloured film on their edges");
        C(near2.Contains("FxLit(m, fromLeft, r, g, bl, k)") && near2.Contains("PortraitPersonMath.Lit(px, w, h, left, right, fromLeft, r, g, b, k)") && near2.Contains("PortraitStore.Run("),
            "the lit person made once on a worker and kept with their picture");
        string wet = Block("Wet"), cap = Block("SnowCap"), frozen = Block("Frozen"), sick = Block("Sick"), bleed = Block("Bleeding"), sleep = Block("Asleep");
        C(wet.Contains("Slant(m.body, FxPaint(190, 215, 255), 0.22f * bands, mid)") && wet.Contains("i < 5"), "wet: five slanting bands of sheen at the page's 0.22");
        C(cap.Contains("layers") && cap.Contains("-i * step"), "snow lying thicker as it builds up");
        C(frozen.Contains("Mask(m.top, ice, 0.95f") && frozen.Contains("Mask(m.rimL, ice, 0.95f") && frozen.Contains("Mask(m.rimR, ice, 0.95f"), "frost white on every edge at the page's 0.95");
        // The player, 6 December 2026: "I don't want the green [sickness] effect anymore"; pale skin, fever and chills on the skin only.
        C(sick == "" && !near2.Contains("fxSickTints") && !near2.Contains("new Color32(150, 185, 120, 255)") && near2.Contains("FxSkin(m, PortraitPersonMath.SkinFever)")
          && near2.Contains("FxSkin(m, PortraitPersonMath.SkinPale)") && near2.Contains("FxSkin(m, PortraitPersonMath.SkinChills)") && near2.Contains("PortraitEffectsMath.ChillShare(t, p.thingIDNumber)"),
            "sick: no green; the skin pale, flushed or cold by the illness, malaria's by turns");
        C(bleed.Contains("Wound(m, n.blood, bv, a)") && near2.Contains("PortraitFxSprites.Line") && near2.Contains("fxBleedRun"), "bleeding: a cut, the blood running from it and a stain");
        // The player, 6 December 2026: "I want a darker room at night to replace what is now, and I want the sleep to replace what is now".
        string fx = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "Faces", "FaceEngineFx.cs"));
        C(sleep == "" && !near2.Contains("fxSleepTints") && near2.Contains("PortraitFxMath.DarkOn(n.shade, v.level[(int)PortraitFx.Asleep])") && near2.Contains("FxDarkCopy(m)")
          && near2.Contains("PortraitFxSprites.EdgesDark") && fx.Contains("PortraitFxMath.Corners(BackdropAliveOn, lv) * FxEdges(local, v)") && !near2.Contains("GUI.DrawTexture(at, BaseContent.WhiteTex)"),
            "dark and asleep: the person's own colours darkened and the edges sinking into the dark, no colour laid over the whole picture");
        C(near2.Contains("FxLitAbove(m, r, g, bl, PortraitPersonMath.LampAbove)") && near2.Contains("Light(n.lampSide < 0f, r, g, bl, PortraitPersonMath.LampLight")
          && near2.Contains("FxLamp(map, pos, n, ref s);") && near2.Contains("FxLampGlow(local, n)") && near2.Contains("n.fireHighTo = high"),
            "a lit lamp's light across the person from its side or from above, its glow on the wall; a torch's from its height");
        C(near2.Contains("LitMost") && near2.Contains("litUsed") && near2.Contains("litFailed"), "the made copies kept few per person, the oldest let go");
    }

    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "portrait effects near and on the person: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.Exists(Path.Combine(src, rel)) ? File.ReadAllText(Path.Combine(src, rel)) : "";

        // ---------------- What each should be ----------------
        var campfire = PortraitFxMath.Targets(In(fire: 0.8f, big: 1f));
        C(Math.Abs(L(campfire, PortraitFx.Firelight) - 0.8f) < 0.001f && Math.Abs(L(campfire, PortraitFx.Embers) - 0.8f) < 0.001f,
            "a campfire near: its light and its embers by its strength");
        C(L(campfire, PortraitFx.Sparks) > 0.7f && L(campfire, PortraitFx.Smoke) > 0.5f, "a big fire's sparks and smoke");
        var torch = PortraitFxMath.Targets(In(fire: 0.6f, big: 0f));
        C(L(torch, PortraitFx.Firelight) > 0.5f && L(torch, PortraitFx.Sparks) == 0f && L(torch, PortraitFx.Smoke) == 0f && L(torch, PortraitFx.Embers) < L(torch, PortraitFx.Firelight),
            "a torch: its light and a few embers, no sparks or smoke");
        C(PortraitFxMath.Targets(In(fire: 0.03f, big: 1f)).All(x => x == 0f), "no fire near (or one too far to light them): nothing of a fire's");
        C(L(PortraitFxMath.Targets(In(fire: 0.8f, big: 1f, rain: 1f, open: true)), PortraitFx.Sparks) < L(PortraitFxMath.Targets(In(fire: 0.8f, big: 1f, open: true)), PortraitFx.Sparks),
            "rain puts a fire's sparks down in the open");
        var day = PortraitFxMath.Targets(In(room: true, sun: 1f));
        C(L(day, PortraitFx.WindowLight) > 0.5f && L(day, PortraitFx.Motes) > 0.4f, "a room by day: the light falling in, and dust in it");
        C(L(PortraitFxMath.Targets(In(room: true, sun: 1f, rain: 1f)), PortraitFx.WindowLight) < L(day, PortraitFx.WindowLight), "a greyer light in on a rainy day");
        C(L(PortraitFxMath.Targets(In(room: true, sun: 0.1f)), PortraitFx.WindowLight) == 0f && L(PortraitFxMath.Targets(In(room: false, sun: 1f)), PortraitFx.WindowLight) == 0f,
            "no light falling in at night, and none outside a room");
        C(L(PortraitFxMath.Targets(In(room: true, sun: 0.1f, fire: 0.6f)), PortraitFx.Motes) > 0f, "dust in a fire's light in a room at night");
        var on = new PortraitFxScene { wet = 0.7f, snowOn = 0.4f, cold = 0.5f, sick = 0.3f, heat = 0.2f, bleed = 0.9f, asleep = 1f, conditions = new HashSet<string>() };
        var person = PortraitFxMath.Targets(on);
        C(L(person, PortraitFx.Wet) == 0.7f && L(person, PortraitFx.SnowCap) == 0.4f, "wet and snow on them by how wet and how snowed on");
        C(L(person, PortraitFx.Frozen) == 0.5f && L(person, PortraitFx.Sick) == 0.3f && L(person, PortraitFx.Hot) == 0.2f && L(person, PortraitFx.Bleeding) == 0.9f && L(person, PortraitFx.Asleep) == 1f,
            "freezing, sick, too hot, bleeding and asleep by what they go through");
        var over = new PortraitFxScene { wet = 3f, bleed = -1f, conditions = new HashSet<string>() };
        C(L(PortraitFxMath.Targets(over), PortraitFx.Wet) == 1f && L(PortraitFxMath.Targets(over), PortraitFx.Bleeding) == 0f, "held between nothing and full");
        C(PortraitFxMath.OnPerson(PortraitFx.Wet) && PortraitFxMath.OnPerson(PortraitFx.SnowCap) && PortraitFxMath.OnPerson(PortraitFx.SunRim) && PortraitFxMath.OnPerson(PortraitFx.Asleep)
          && !PortraitFxMath.OnPerson(PortraitFx.Firelight) && !PortraitFxMath.OnPerson(PortraitFx.Motes) && !PortraitFxMath.OnPerson(PortraitFx.Rain),
            "what is on the person drawn on them; the fire, the room and the weather around them");

        // ---------------- Coming and going ----------------
        PortraitFxMath.InOut(PortraitFx.Wet, out float wetIn, out float wetOut);
        PortraitFxMath.InOut(PortraitFx.Firelight, out float fireIn, out _);
        PortraitFxMath.InOut(PortraitFx.WindowLight, out float windowIn, out _);
        C(wetOut > 2f * wetIn, "wet comes on quickly and dries off slowly");
        C(fireIn < windowIn, "a fire's light comes as they step near it, the day's light into a room slowly");
        C(PortraitFxMath.ByWeather(PortraitFx.Wet) && PortraitFxMath.ByWeather(PortraitFx.SnowCap) && !PortraitFxMath.ByWeather(PortraitFx.Firelight), "wet and snow's versions by the spell of weather, the rest by the day");

        // ---------------- Snow settling and melting, drying off ----------------
        C(PortraitFxMath.SnowOn(0.2f, 1f, -5f, 0) == 0.2f, "no time, no change");
        C(PortraitFxMath.SnowOn(0f, 1f, -5f, 750) > 0.4f && PortraitFxMath.SnowOn(0f, 1f, -5f, 1600) == 1f, "out in a heavy fall it builds up in about half an hour of the game's");
        C(PortraitFxMath.SnowOn(0f, 0.2f, -5f, 750) < PortraitFxMath.SnowOn(0f, 1f, -5f, 750), "a light fall settles more slowly");
        C(PortraitFxMath.SnowOn(0.6f, 0f, -5f, 5000) == 0.6f, "in the cold it stays");
        C(PortraitFxMath.SnowOn(0.6f, 0f, 20f, 300) < PortraitFxMath.SnowOn(0.6f, 0f, 3f, 300) && PortraitFxMath.SnowOn(0.6f, 0f, 3f, 300) < 0.6f, "in the warm it melts, quicker the warmer");
        C(PortraitFxMath.SnowOn(0f, 1f, 10f, 750) == 0f, "snow falling in the warm does not settle");
        C(PortraitFxMath.WetFrom(false, 0, 1000) == 0f && PortraitFxMath.WetFrom(true, 0, 1000) == 1f && Math.Abs(PortraitFxMath.WetFrom(true, 1000, 1000) - 0.2f) < 0.001f
          && PortraitFxMath.WetFrom(true, 500, 1000) < 1f, "soaking wet when new, drying to damp as the game's \"Soaking wet\" wears off");

        // ---------------- The versions differ in how they move ----------------
        var rhythms = new HashSet<string>();
        bool flickerOk = true;
        for (int v = 0; v < 5; v++)
        {
            var row = Enumerable.Range(0, 400).Select(i => PortraitFxMath.FireFlicker(v, i * 0.05f, 9)).ToList();
            flickerOk &= row.All(f => f >= 0.3f && f <= 1f) && row.Max() - row.Min() > 0.05f;
            // How often it turns (its rhythm) and how far it swings: what the eye reads as a different fire.
            int turns = 0;
            for (int i = 2; i < row.Count; i++)
                if ((row[i] - row[i - 1]) * (row[i - 1] - row[i - 2]) < 0f) turns++;
            rhythms.Add(turns / 10 + "|" + ((row.Max() - row.Min()) * 10f).ToString("0"));
        }
        C(flickerOk, "a fire's light never goes out or past full, and always moves");
        C(rhythms.Count == 5, "five fires with their own rhythm or swing (" + string.Join(" ", rhythms) + ")");
        var fireColours = new HashSet<string>();
        for (int v = 0; v < 5; v++)
        {
            PortraitFxMath.FireColour(v, out byte r, out byte g, out byte b);
            fireColours.Add(r + "," + g + "," + b);
        }
        C(fireColours.Count == 5, "five colours of a fire");
        var shafts = new HashSet<string>();
        bool shaftOk = true;
        for (int v = 0; v < 6; v++)
        {
            PortraitFxMath.Shafts(v, out int side, out int count, out float width, out float slant, out float strength);
            shaftOk &= (side == -1 || side == 1) && count >= 0 && width > 0f && width <= 1f && slant >= 0f && slant < 60f && strength > 0f && strength <= 0.2f;
            shafts.Add(side + "|" + count + "|" + width.ToString("0.00") + "|" + slant.ToString("0"));
        }
        C(shaftOk, "the light into a room soft and slanted, never a glare");
        C(shafts.Count == 6, "six ways the light falls in: by side, number, width and angle");
        var drips = new HashSet<string>();
        bool dripOk = true;
        for (int v = 0; v < 5; v++)
        {
            PortraitFxMath.Drip(v, out float gather, out float size, out float perSecond);
            dripOk &= gather > 0f && size > 0f && size < 0.02f && perSecond > 0f;
            drips.Add(gather.ToString("0.00") + "|" + perSecond.ToString("0.0"));
        }
        C(dripOk && drips.Count == 5, "five ways drops gather and fall: how long they hang and how often");

        // ---------------- The person's shape ----------------
        // A test picture, rows from the foot: a body from the foot to row 70, a neck, a round head above (its lower part
        // wider than the neck, so its underside faces down).
        const int W = 96, H = 128;
        var px = new byte[W * H * 4];
        bool Inside(int x, int y) => y < 70 && x >= 24 && x < 72 || y >= 70 && y < 82 && x >= 42 && x < 54 || (x - 48) * (x - 48) + (y - 98) * (y - 98) <= 18 * 18;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            if (Inside(x, y))
                for (int c = 0; c < 4; c++) px[(y * W + x) * 4 + c] = 255;
        float headV = 1f - 98f / H;
        var m = PortraitPersonMath.Masks(px, W, H, 0.5f, headV, 36f / H, 5);
        C(m != null && m.w == W && m.h == H && m.body.Length == W * H && m.top.Length == W * H && m.cap.Length == W * H, "masks at the picture's size when it is small");
        if (m != null)
        {
            byte At(byte[] mask, int x, int y) => mask[y * W + x];
            C(At(m.body, 48, 40) == 255 && At(m.body, 5, 40) == 0 && At(m.body, 48, 124) == 0, "the body inside the person, nothing outside");
            C(At(m.top, 48, 115) > 100 && At(m.top, 30, 69) > 100 && At(m.top, 48, 40) < 10, "the edges facing up: the head's crown and the shoulders, not the middle");
            C(At(m.rimL, 25, 40) > 100 && At(m.rimL, 70, 40) < 30 && At(m.rimR, 70, 40) > 100 && At(m.rimR, 25, 40) < 30, "the edges facing left and right, each on its own side");
            C(At(m.cap, 48, 118) > 50 && At(m.cap, 48, 125) == 0 && At(m.cap, 48, 40) == 0, "snow lying just above the crown, not high above it or on the middle");
            C(At(m.cap, 47, 81) < 20, "no snow on the neck's steep sides");
            C(At(m.cap, 48, 117) > 200 && At(m.cap, 30, 71) > 150, "the snow a solid band on the crown and the shoulders, as the preview page's, not a glow");
            C(m.sideL != null && m.sideR != null && At(m.sideL, 27, 40) > 150 && At(m.sideL, 66, 40) < 20 && At(m.sideR, 68, 40) > 150 && At(m.sideR, 29, 40) < 20
              && At(m.sideL, 33, 40) > 40 && At(m.sideL, 33, 40) < At(m.sideL, 27, 40), "lit broadly from each side: strongest at that edge, fading inward");
            C(At(m.sideL, 33, 98) > 100 && At(m.sideL, 5, 40) == 0, "the head lit by its own edge, nothing outside the person");
            var runs = Enumerable.Range(0, m.runs.Length / 2).Select(i => (u: m.runs[2 * i], v: m.runs[2 * i + 1])).ToList();
            C(runs.Count >= 6 && runs.All(r => Inside((int)(r.u * W), (int)((1f - r.v) * H))), "places for drops to run down them, inside the person");
            var tops = Enumerable.Range(0, m.tops.Length / 2).Select(i => (u: m.tops[2 * i], v: m.tops[2 * i + 1])).ToList();
            C(tops.Any(t => Math.Abs(t.u - 0.5f) < 0.05f && t.v < 0.12f) && tops.Any(t => t.u < 0.4f && Math.Abs(t.v - (1f - 70f / H)) < 0.03f),
                "the highest points: the crown and the shoulders");
            var dr = Enumerable.Range(0, m.drips.Length / 2).Select(i => (u: m.drips[2 * i], v: m.drips[2 * i + 1])).ToList();
            C(dr.Count > 0 && dr.All(d => d.v > headV && d.v < 1f - 70f / H), "drops gather under the head's overhang, never at the picture's foot");
            var face = Enumerable.Range(0, m.face.Length / 2).Select(i => (u: m.face[2 * i], v: m.face[2 * i + 1])).ToList();
            C(face.Count >= 6 && face.All(f => Math.Abs(f.u * W - 48f) <= 18f && Math.Abs((1f - f.v) * H - 98f) <= 18f), "points on the head, inside it");
            var again = PortraitPersonMath.Masks(px, W, H, 0.5f, headV, 36f / H, 5);
            var other = PortraitPersonMath.Masks(px, W, H, 0.5f, headV, 36f / H, 6);
            C(again != null && again.cap.SequenceEqual(m.cap) && other != null && !other.cap.SequenceEqual(m.cap), "the same picture the same way; another person's snow lies otherwise");
            var white = PortraitPersonMath.White(m.top);
            C(white.Length == m.top.Length * 4 && white[0] == 255 && white[3] == m.top[0], "a mask as white of its strength");
        }
        // A large picture read down to the masks' width.
        var big = new byte[768 * 1024 * 4];
        for (int y = 0; y < 600; y++)
        for (int x = 200; x < 568; x++)
            big[(y * 768 + x) * 4 + 3] = 255;
        var mb = PortraitPersonMath.Masks(big, 768, 1024, 0.5f, 0.3f, 0.2f, 1);
        C(mb != null && mb.w == 192 && mb.h == 256 && mb.body[100 * 192 + 96] == 255 && mb.body[100 * 192 + 10] == 0, "a large picture read down to " + PortraitPersonMath.MaskWidth + " across");
        C(PortraitPersonMath.Masks(null!, 64, 64, 0.5f, 0.3f, 0.2f, 1) == null && PortraitPersonMath.Masks(new byte[16], 64, 64, 0.5f, 0.3f, 0.2f, 1) == null
          && PortraitPersonMath.Masks(new byte[4 * 4 * 4], 4, 4, 0.5f, 0.3f, 0.2f, 1) == null, "none for a picture too small or not whole");
        var lie = PortraitPersonMath.Lie(120, 3);
        float jump = Enumerable.Range(1, lie.Length - 1).Max(i => Math.Abs(lie[i] - lie[i - 1]));
        C(lie.All(x => x >= 0f && x <= 1f) && lie.Max() - lie.Min() > 0.2f && jump < 0.1f, "the snow's lie uneven and smooth along the width");

        // ---------------- The seams ----------------
        string near = Read("UI/Faces/FaceEngineFxNear.cs"), stage = Read("UI/Faces/FaceEngineStage.cs"), effects = Read("UI/Faces/PortraitEffects.cs"), alive = Read("UI/Faces/FaceEngineAlive.cs");
        C(near.Contains("GetFirstMemoryOfDef(ThoughtDefOf.SoakingWet)") && near.Contains("PortraitFxMath.WetFrom("), "wet from the game's own \"Soaking wet\", drying as it wears off");
        C(near.Contains("CompFireOverlay") && near.Contains("fuel != null && !fuel.HasFuel") && near.Contains("flick != null && !flick.SwitchIsOn") && near.Contains("t is Fire f"),
            "a lit fire from the game's own fires: a fuelled, switched-on hearth, campfire, brazier or torch, or a fire burning loose");
        C(near.Contains("there = open ? at == null || at.PsychologicallyOutdoors : at == room"), "only a fire in the same room, or in the open with them");
        C(near.Contains("n.glow = SkyLight.LightAt(p);") && near.Contains("GenTemperature.GetTemperatureForCell(pos, map)") && near.Contains("PortraitFxMath.SnowOn("),
            "the light where they stand and the warmth there, for the snow settling and melting");
        C(near.Contains("PortraitEffects.OnPersonLevelsFor(p)") && effects.Contains("public static void DrawnOnPerson(Pawn p)") && effects.Contains("held.onPersonFrame"),
            "what they go through drawn on a painted person, and then not again over the portrait's edge");
        C(near.Contains("BloodDef?.graphicData?.color"), "blood in their own blood's colour");
        C(!near.Contains("Rand.") && !near.Contains("new Color("), "the effects' chance of their own; the colours from the tokens");
        C(stage.Contains("PortraitPersonMath.Masks(personPx") && stage.Contains("FxOnPerson(at, uv, s, p);") && stage.Contains("s.masks?.Destroy()"),
            "the person's shape read on the worker with the picture, drawn on with it, let go with it");
        C(stage.Contains("BackFade") && stage.Contains("backShown"), "a new backdrop for the light blends over the old one");
        C(alive.Contains("FxRead(p, now ?? where, look.hearth)") && !alive.Contains("aliveHearth") && near.Contains("paintedHearth && s.room"),
            "the old hearth glow replaced by the fire's light, a hearth painted in the backdrop lighting them low");
        C(alive.Contains("fxNears.Clear();") && alive.Contains("backShown.Clear();"), "let go with the faces");

        // ---------------- The light under rain clouds, the rain's strength, the effects live (5 December 2026) ----------------
        // The player: "just because I guess someone is outside during day doesn't mean they immediately are also in the sun".
        C(PortraitFxMath.SkyCut(1f, 1f, 0f, 0f, 0f) == 0f, "a clear sky takes nothing from the light");
        float rainCut = PortraitFxMath.SkyCut(0.8f, 1f, 0f, 0f, 0f);
        C(Math.Abs(rainCut - 0.2f) < 0.001f, "the game's grey sky in rain takes a fifth of the light (its sky colour against a clear sky's)");
        float daRain = PortraitFxMath.SkyCut(0.8f, 1f, 0.88f, 0.45f * 0.7f, 0f);
        C(daRain > 0.4f && daRain < 0.5f, "with Dynamic Atmosphere's rain clouds (88% cover, 45% dark at its 70%) a little under half: " + daRain.ToString("0.00"));
        C(PortraitFxMath.SkyCut(0.8f, 1f, 0.88f, 0.45f * 0.7f * 0.7f, 0f) < daRain, "lighter clouds (Rimfolk's setting) take less");
        C(PortraitFxMath.SkyCut(0.1f, 1f, 1f, 1f, 1f) <= 0.85f && PortraitFxMath.SkyCut(1f, 0f, 0f, 0f, 0f) == 0f, "never more than 0.85, nothing where the clear sky is unknown");
        float under = PortraitFxMath.LightAt(1f, 0f, true, daRain);
        C(under < 0.6f && under > 0.5f && PortraitPictureMath.LightStep(under) == 1, "out in that rain by day the light is a dusk's, and the backdrop takes the dusk step: " + under.ToString("0.00"));
        C(PortraitFxMath.LightAt(1f, 0f, false, daRain) == 1f, "a roofed room keeps its own light");
        C(PortraitFxMath.LightAt(1f, 0.9f, true, daRain) == 0.9f, "a lamp beside them keeps its light under the clouds");
        C(PortraitFxMath.LightAt(1f, 0f, true, 0f) == 1f && PortraitPictureMath.LightStep(1f) == 0, "full daylight under a clear sky");
        C(PortraitFxMath.Shade(1f) == 0f && PortraitFxMath.Shade(under) > 0.08f && PortraitFxMath.Shade(0f) > PortraitFxMath.Shade(under)
          && Math.Abs(PortraitFxMath.Shade(0f) - PortraitFxMath.ShadeMost) < 0.001f, "the shade: none in daylight, some under rain clouds, most in the dark");
        // Night without light looks like night on the person: darker than the backdrop's darkest step (drawn at 52%), their
        // own colours taken down rather than a colour laid over them.
        PortraitPersonMath.DarkColour(128, 128, 128, out byte dgr, out byte dgg, out byte dgb);
        C(PortraitFxMath.ShadeMost == 1f && dgr < 0.52f * 128 && dgg < 0.52f * 128 && dgb < 0.52f * 128 && dgb > dgr, "in full dark a mid grey falls below the backdrop's darkest step, a little blue: " + dgr + "," + dgg + "," + dgb);
        PortraitPersonMath.DarkColour(64, 64, 64, out byte dlo, out _, out _);
        PortraitPersonMath.DarkColour(230, 230, 230, out byte dhi, out _, out _);
        C(dlo / 64f < dhi / 230f && dhi > 100, "the dark parts darkened most, the light parts keep some light: " + dlo + " " + dhi);
        var darkPx = PortraitPersonMath.Dark(new byte[] { 200, 150, 120, 255, 10, 10, 10, 0 }, 2, 1);
        C(darkPx[3] == 255 && darkPx[7] == 0 && darkPx[0] < 200, "the dark copy keeps the picture's outline");
        C(PortraitFxMath.DarkOn(0.3f, 0f) == 0.3f && Math.Abs(PortraitFxMath.DarkOn(0f, 1f) - PortraitFxMath.SleepDark) < 0.001f && PortraitFxMath.DarkOn(0.9f, 1f) == 0.9f,
            "asleep the light is lowered at least to sleep's, darker where the room is darker");
        C(PortraitFxMath.EdgeShade(0f) == 0f && PortraitFxMath.EdgeShade(0.2f) == 0f && PortraitFxMath.EdgeShade(0.642f) > 0.5f && PortraitFxMath.EdgeShade(1f) <= 0.95f
          && PortraitFxMath.EdgeShade(0.8f) > PortraitFxMath.EdgeShade(0.5f), "the face clear, the edges sinking into the dark, never quite black");
        C(PortraitFxMath.LampReach(0f, 12f) == 1f && PortraitFxMath.LampReach(12f, 12f) == 0f && PortraitFxMath.LampReach(6f, 12f) > 0.4f && PortraitFxMath.LampReach(0f, 1f) == 0f,
            "a lamp's light strongest beside it, gone at its glow's edge; a faint glow none");
        C(!PortraitFxMath.FireUpHigh("Campfire", 1f) && !PortraitFxMath.FireUpHigh("Hearth", 0.5f) && !PortraitFxMath.FireUpHigh("FirePit", 0.5f) && PortraitFxMath.FireUpHigh("TorchLamp", 0.5f)
          && PortraitFxMath.FireUpHigh("TorchWallLamp", 0.5f), "a torch burns at a height, a campfire and a hearth on the floor");
        var lit = new PortraitFxScene { room = true, lamp = 0.8f, conditions = new HashSet<string>() };
        float litMotes = PortraitFxMath.Targets(lit)[(int)PortraitFx.Motes];
        C(litMotes >= 0.2f && litMotes <= 0.4f && PortraitFxMath.Targets(new PortraitFxScene { room = true, conditions = new HashSet<string>() })[(int)PortraitFx.Motes] < litMotes,
            "dust in a lamp's light in a room: " + litMotes);

        // Sickness on the skin only: a head of skin with hair above and clothes below.
        {
            int sw = 40, sh = 60;
            var skin = new byte[sw * sh * 4];
            void Put(int x, int y, byte r, byte g, byte b) { int i = (y * sw + x) * 4; skin[i] = r; skin[i + 1] = g; skin[i + 2] = b; skin[i + 3] = 255; }
            // Rows from the foot: y 0 at the bottom. Head 6 to 34 across, 34 to 54 up; hair above 50; clothes below 34.
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                {
                    if (y < 34 && x >= 4 && x < 36) Put(x, y, 40, 60, 140);
                    else if (y >= 34 && y < 50 && x >= 8 && x < 32) Put(x, y, 205, 160, 130);
                    else if (y >= 50 && y < 57 && x >= 8 && x < 32) Put(x, y, 70, 45, 30);
                }
            float hu = 0.5f, hv = 1f - 44f / sh, hs = 16f / sh;
            C(PortraitPersonMath.SkinRef(skin, sw, sh, hu, hv, hs, out byte kr, out byte kg, out byte kb) && Math.Abs(kr - 205) <= 8 && Math.Abs(kg - 160) <= 8,
                "the skin's colour read from the middle of the face");
            int At(int x, int y) => (y * sw + x) * 4;
            var fever = PortraitPersonMath.Skin(skin, sw, sh, hu, hv, hs, PortraitPersonMath.SkinFever);
            var pale = PortraitPersonMath.Skin(skin, sw, sh, hu, hv, hs, PortraitPersonMath.SkinPale);
            var cold = PortraitPersonMath.Skin(skin, sw, sh, hu, hv, hs, PortraitPersonMath.SkinChills);
            int face = At(20, 42), shirt = At(20, 20), hair = At(20, 53);
            C(fever != null && fever[face + 3] > 200 && fever[shirt + 3] == 0 && fever[hair + 3] == 0, "only the skin is changed, not the clothes or the hair");
            C(fever[face] >= 205 && fever[face + 1] < 160, "fever: the face flushed: " + fever[face] + "," + fever[face + 1] + "," + fever[face + 2]);
            int Sat(byte[] a, int i) => Math.Max(a[i], Math.Max(a[i + 1], a[i + 2])) - Math.Min(a[i], Math.Min(a[i + 1], a[i + 2]));
            C(pale != null && Sat(pale, face) < Sat(skin, face) && pale[face + 1] >= 160, "pale: the face's colour drawn out of it: " + pale[face] + "," + pale[face + 1] + "," + pale[face + 2]);
            C(cold != null && cold[face + 2] > skin[face + 2] && Sat(cold, face) < Sat(skin, face), "chills: the face pale and cold: " + cold[face] + "," + cold[face + 1] + "," + cold[face + 2]);
            C(PortraitPersonMath.Skin(new byte[sw * sh * 4], sw, sh, hu, hv, hs, PortraitPersonMath.SkinFever) == null, "no face found, nothing changed");
            var above = PortraitPersonMath.LitAbove(skin, sw, sh, 255, 240, 215, PortraitPersonMath.LampAbove);
            C(above[hair + 3] > 100 && above[shirt + 3] == 0 && above[hair] > skin[hair], "a lamp overhead lights the top of the head, not the feet");
        }
        C(PortraitEffectsMath.SickLook("Malaria", "malaria") == PortraitEffectsMath.SickBoth && PortraitEffectsMath.SickLook("Flu", "flu") == PortraitEffectsMath.SickFever
          && PortraitEffectsMath.SickLook("Plague", "plague") == PortraitEffectsMath.SickFever && PortraitEffectsMath.SickLook("WoundInfection", "infection") == PortraitEffectsMath.SickFever
          && PortraitEffectsMath.SickLook("FoodPoisoning", "food poisoning") == PortraitEffectsMath.SickPale && PortraitEffectsMath.SickLook("GutWorms", "gut worms") == PortraitEffectsMath.SickPale,
            "each illness its own look: the flu, the plague and an infection flushed, malaria by turns, food poisoning and worms pale");
        {
            bool chills = false, feverOn = false, inRange = true, shivers = false, still = false, calm = true;
            for (int i = 0; i < 400; i++)
            {
                float c = PortraitEffectsMath.ChillShare(i * 0.1f, 3);
                inRange &= c >= 0f && c <= 1f;
                chills |= c >= 0.99f;
                feverOn |= c <= 0.01f;
                float sv = PortraitEffectsMath.Shiver(i * 0.05f, 3);
                calm &= Math.Abs(sv) <= 0.0036f;
                shivers |= Math.Abs(sv) > 0.001f;
                still |= sv == 0f;
            }
            C(inRange && chills && feverOn, "malaria: chills and fever by turns within forty seconds");
            C(calm && shivers && still, "a shiver now and then, small, still between");
            var e0 = new PortraitEffectLevels();
            PortraitEffectsMath.Shake(e0, 0f, 0.3f, 0, out _, out float dx0);
            PortraitEffectsMath.Shake(e0, 1f, 0.3f, 0, out _, out float dx1);
            C(dx0 == 0f && dx1 != 0f && Math.Abs(dx1 - PortraitEffectsMath.Shiver(0.3f, 0)) < 1e-6f, "the chills shake them, the calm and well stay still");
        }
        C(PortraitFxMath.SunThrough(0f) == 1f && PortraitFxMath.SunThrough(0.08f) == 1f && PortraitFxMath.SunThrough(daRain) == 0f, "no direct sun through rain clouds; a few passing clouds keep it");
        var dusk = new PortraitFxScene { open = true, weather = "Clear", sun = 0.4f, temp = 15f, season = 1, conditions = new HashSet<string>() };
        float lowClear = PortraitFxMath.Targets(dusk)[(int)PortraitFx.LowSun];
        dusk.skyCut = daRain;
        C(lowClear > 0.9f && PortraitFxMath.Targets(dusk)[(int)PortraitFx.LowSun] == 0f && PortraitFxMath.Targets(dusk)[(int)PortraitFx.SunRim] == 0f,
            "no low sun or rim of sunlight on them under dark clouds");
        var room = new PortraitFxScene { room = true, skyIn = true, sun = 1f, conditions = new HashSet<string>() };
        float window = PortraitFxMath.Targets(room)[(int)PortraitFx.WindowLight];
        room.skyCut = daRain;
        C(window > 0.7f && PortraitFxMath.Targets(room)[(int)PortraitFx.WindowLight] < window * 0.6f, "less daylight through a window under dark clouds");
        // The player: "the rain is like pouring down a lot. And in the image, it looks more like a light drizzle".
        C(PortraitFxMath.RainLevel(1f, "Rain") >= 0.85f && PortraitFxMath.RainLevel(1f, "TorrentialRain") == 1f && PortraitFxMath.RainLevel(1f, "RainyThunderstorm") == 1f
          && PortraitFxMath.RainLevel(0.5f, "RG_Drizzle") < 0.5f && PortraitFxMath.RainLevel(0f, "Clear") == 0f,
            "every rain at rate 1 strong (torrential rain and a thunderstorm full), a drizzle at 0.5 light");
        C(PortraitFxMath.Targets(new PortraitFxScene { open = true, weather = "Rain", rain = 1f, sun = 1f, conditions = new HashSet<string>() })[(int)PortraitFx.Rain] >= 0.85f,
            "the game's ordinary rain drawn strong");
        C(PortraitFxMath.RainVersion(3, 0.85f) != 3 && PortraitFxMath.RainVersion(3, 1f) != 3 && PortraitFxMath.RainVersion(0, 1f) != 0,
            "no near-upright drizzle in a downpour, no fine even rain in a torrential one");
        C(PortraitFxMath.RainVersion(1, 0.4f) == 3 && PortraitFxMath.RainVersion(5, 0.4f) == 3 && PortraitFxMath.RainVersion(2, 0.4f) == 2,
            "no heavy streaks or sheets in a drizzle");
        C(Enumerable.Range(0, 6).All(v => PortraitFxMath.RainVersion(v, 0.85f) >= 0 && PortraitFxMath.RainVersion(v, 0.85f) < 6), "always one of rain's own versions");
        string sky = Read("UI/Faces/SkyLight.cs"), fx = Read("UI/Faces/FaceEngineFx.cs"), backdropsCode = Read("UI/Faces/Backdrops.cs");
        C(sky.Contains("Worker.CurSkyTarget(map)") && sky.Contains("WeatherDefOf.Clear") && sky.Contains("wm.TransitionLerpFactor"),
            "the weather's sky colour against a clear sky's at the same hour, through a change of weather");
        C(sky.Contains("\"DynamicAtmosphere.MapComponent_Atmosphere\"") && sky.Contains("\"cloudDarkness\"") && sky.Contains("\"mapShadowStrength\"")
          && sky.Contains("SkyIndoors.CloudShare") && sky.Contains("map == Find.CurrentMap"), "Dynamic Atmosphere's clouds by name, at the strength it and Rimfolk draw them");
        C(sky.Contains("GroundGlowAt(pos, false, true)") && sky.Contains("map.roofGrid.Roofed(pos)"), "the lamps' light kept, a roof keeps the game's light");
        C(stage.Contains("PortraitPictureMath.LightStep(SkyLight.LightAt(p), -1)") && stage.Contains("PortraitPictureMath.LightStep(SkyLight.LightAt(p), look.step)"),
            "the backdrop's step of light from the light as drawn");
        C(near.Contains("PortraitFxMath.Shade(n.glow)") && near.Contains("s.skyCut = SkyLight.CutAt(map);"), "the shade and the sun's effects from it");
        C(fx.Contains("PortraitFxMath.RainVersion(ver, v.target[i])"), "the rain's version chosen for how hard it rains");
        // The player: "If the pawn walks into rain, it should start raining immediately ... I still want that for the backdrops".
        C(stage.Contains("LookAlive(p, look.where, fresh ? look.where : Backdrops.WhereNow(p), look);") && backdropsCode.Contains("public static BackdropWhere WhereNow(Pawn p)"),
            "the effects read where they are now every two seconds, the backdrop kept");
        C(alive.Contains("now != null && now.place == BackdropPlace.Room"), "a hearth painted in the backdrop lights them only while they are in a room");
        AsOnThePage(root, C);
        return n;
    }
}
