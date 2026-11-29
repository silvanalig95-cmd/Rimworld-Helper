using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Quiet Wonders' effects for the gods (Source/ColonyCouncil/Gods/QWGodFx.cs, QWGodsMath.cs; the player's picks of 29 November
/// 2026): each god's own effects from its domain in the player's words, every name one of Quiet Wonders' in the player's
/// catalogue and in the shared table, what may show where, the shrine, the offerings, the dead and the festivals, and the
/// seams: every place changed keeps the game's own effect for when Quiet Wonders is off, and the places that showed nothing
/// before show nothing new without it.
/// </summary>
public static class QWGodsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "Quiet Wonders for the gods: " + what);
        }
        // The player's catalogue: Quiet Wonders' effects, active in their mods.
        var qw = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null)
            {
                var x = line.Split('\t');
                if (x.Length > 3 && x[0] == "FleckDef" && x[2] == "choco.quietwonders" && x[3] == "yes") qw.Add(x[1]);
            }
        }
        C(qw.Count >= 60, $"Quiet Wonders' effects are in the player's catalogue ({qw.Count})");

        // ---------------- Every name ----------------
        var all = QWGodsMath.All().ToList();
        C(all.Count >= 25, $"the gods use many of its effects ({all.Count})");
        foreach (var name in all)
        {
            C(qw.Contains(QuietWondersFxMath.DefOf(name)), name + " is one of Quiet Wonders' effects, active in the player's mods");
            C(QuietWondersFxMath.Presets.ContainsKey(name) || name == QWGodsMath.Ring, name + " is made as Quiet Wonders makes it (the shared table)");
        }
        foreach (var kv in QWGodsMath.Own)
        {
            var p = kv.Value;
            string made = QWGodsMath.OwnName(kv.Key);
            C(made != null && qw.Contains(made), $"the own preset {kv.Key} makes one of its effects ({made})");
            C(p.h0 <= p.h1 && p.life0 <= p.life1 && p.life0 > 0f && p.s0 <= p.s1 && p.s0 > 0f && p.a > 0f && p.a <= 1f && p.up0 <= p.up1,
                $"the own preset {kv.Key}: its ranges run low to high, it lives and shows");
        }
        C(QWGodsMath.Own["Ring"].life0 > QuietWondersFxMath.Presets["QW_GlowRing"].life1 && QWGodsMath.Own["Ring"].a < 0.4f,
            "the shrine's ring of light is soft and held a while (the table's flashes for a fifth of a second)");
        C(QWGodsMath.Own["LowMist"].s1 <= QuietWondersFxMath.Presets["QW_Mist"].s1 && QWGodsMath.Own["LowMist"].h1 <= 0.2f, "the mist over the graves lies low");

        // ---------------- Each god's own, from its domain ----------------
        var defs = XDocument.Load(Path.Combine(root, "Defs", "GodDefs", "Rimfolk_Gods.xml")).Root.Elements()
            .Where(e => e.Element("key") != null).ToDictionary(e => (string)e.Element("key"), e => (string)e.Element("domain"));
        C(defs.Count == QWGodsMath.Gods.Length, $"the fifteen gods, as Rimfolk_Gods.xml has them ({defs.Count})");
        for (int i = 0; i < QWGodsMath.Gods.Length; i++)
        {
            string key = QWGodsMath.Gods[i], dom = QWGodsMath.GodDomains[i];
            C(defs.TryGetValue(key, out var d) && d == dom, $"{key}'s domain is {dom}, as its def says ({d})");
            var own = QWGodsMath.Of(key, dom);
            C(own.Count >= 2 && own.All(x => QuietWondersFxMath.Presets.ContainsKey(x)), $"{key} shows effects of its own ({string.Join(", ", own)})");
            var dark = QWGodsMath.Dark(key, dom);
            C(dark.Count >= 2 && dark.All(x => QuietWondersFxMath.Presets.ContainsKey(x)), $"{key}'s wrath shows its own ({string.Join(", ", dark)})");
        }
        bool Has(string god, string dom, params string[] names) => names.All(x => QWGodsMath.Of(god, dom).Contains(x));
        // The player's words: "butterflies, bees and petals (Wild), moths, fireflies and wisps (Night), memory lights and mist
        // (Dead), bubbles, ripples and leaping fish (Waters), embers and sparks (Hearth, Craft), lit rain and swirls (Storm),
        // seeds and pollen (Harvest), soft glows (Healing)".
        C(Has("Hollin", "Wild", "QW_Butterfly", "QW_Bee", "PetalFall"), "the Wild: butterflies, bees and petals (Hollin; falling petals, Quiet Wonders' own floating on water only)");
        C(Has("Selene", "Night", "QW_Moth", "QW_Firefly", "QW_Wisp"), "the Night: moths, fireflies and wisps (Selene)");
        C(Has("Morel", "Dead", "QW_Memory", "QW_Mist") && Has("Mog", "Dead", "QW_Memory", "QW_Mist"), "the Dead: memory lights and mist (Morel, Tamiu)");
        C(Has("Murmur", "Waters", "QW_Bubble", "QW_Ripple", "QW_FishJump"), "the Waters: bubbles, ripples and leaping fish (Murmur)");
        C(Has("Smoulder", "Craft", "QW_Ember", "QW_Spark") && Has(null, "Hearth", "QW_Ember", "QW_Spark"), "the Hearth and the Craft: embers and sparks");
        C(Has("Cirrus", "Storm", "QW_Drip", "QW_Swirl") && !QWGodsMath.Of("Cirrus", "Storm").Contains("QW_LitFlake"),
            "the Storm: rain drops and swirls (Cirrus), never Quiet Wonders' snowflake in a summer storm");
        C(Has(null, "Harvest", "QW_Seed", "QW_Pollen"), "the Harvest: seeds and pollen");
        C(Has(null, "Healing", "QW_Glow"), "Healing: soft glows");
        C(!QWGodsMath.Of("Hush", "Night").Any(x => x == "QW_Moth" || x == "QW_Firefly") && QWGodsMath.Of("Hush", "Night").Contains("QW_SnowBokeh"),
            "Hush, who comes with winter, shows snow, never moths or fireflies");
        C(QWGodsMath.Of("Ducat", "Way").Contains("QW_Glint") && QWGodsMath.Of("Helios", "Hearth").Contains("QW_Glow"), "Ducat glints like gold, Helios glows like the sun");
        var pretty = new[] { "QW_Butterfly", "QW_ButterflyBlue", "QW_ButterflyWhite", "QW_Bee", "QW_Petal", "PetalFall", "QW_Firefly" };
        foreach (var dom in QuietWondersFxMath.Domains)
            C(!QWGodsMath.Dark(null, dom).Any(pretty.Contains), $"a god of the {dom}'s wrath shows no butterflies, bees, petals or fireflies");
        C(QWGodsMath.Domain("Nowhere").Count == 0 && QWGodsMath.Of("Nobody", "Nowhere").Count == 0, "an unknown god shows nothing (the game's own then)");

        // ---------------- Where each may show ----------------
        var wild = QWGodsMath.Domain("Wild");
        C(QWGodsMath.Fit(wild, true, false, false).Count == 0, "no butterflies, bees or petals under a roof (the game's own there)");
        C(QWGodsMath.Fit(wild, false, false, false).Count == wild.Count, "all of them under the open sky");
        var water = QWGodsMath.Domain("Waters");
        var dry = QWGodsMath.Fit(water, false, false, true);
        C(!dry.Contains("QW_Bubble") && !dry.Contains("QW_Ripple") && !dry.Contains("QW_FishJump") && dry.Contains("QW_Drip") && dry.Contains("QW_Splash"),
            "on dry ground the water's sign is drips and a splash, never a fish or a ripple");
        C(QWGodsMath.Fit(water, false, true, true).Contains("QW_FishJump"), "on water a fish may leap");
        C(QWGodsMath.Fit(water, true, true, true).All(x => x != "QW_FishJump"), "never a leaping fish under a roof");
        var night = QWGodsMath.Domain("Night");
        C(!QWGodsMath.Fit(night, false, false, false).Contains("QW_Firefly") && QWGodsMath.Fit(night, false, false, true).Contains("QW_Firefly"), "fireflies after dark only");
        C(QWGodsMath.Fit(QWGodsMath.Of("Hush", "Night"), true, false, true).SequenceEqual(new[] { "QW_Wisp" }), "Hush indoors: a cold light, no snow falling under a roof");
        C(QWGodsMath.Single("QW_Mist") && QWGodsMath.Single("QW_GlowRing") && QWGodsMath.Single("QW_FishJump") && !QWGodsMath.Single("QW_Sparkle"), "the large ones once in a scatter");
        C(QWGodsMath.Tints("QW_Sparkle") && QWGodsMath.Tints("QW_Memory") && QWGodsMath.Tints("QW_Wisp") && !QWGodsMath.Tints("QW_Butterfly") && !QWGodsMath.Tints("QW_Ember")
          && !QWGodsMath.Tints("QW_FishJump") && !QWGodsMath.Tints("QW_SnowBokeh"), "lights take a god's colour; living things, embers and snow keep their own");
        C(QWGodsMath.Count(1) < QWGodsMath.Count(2) && QWGodsMath.Count(2) < QWGodsMath.Count(3) && QWGodsMath.Count(3) <= 10, "a few with a small act, more with a great one, never many");

        // ---------------- Shrines, offerings, the dead, the festivals ----------------
        C(QWGodsMath.ShrineLights.Contains("QW_Wisp") && QWGodsMath.Ring == "QW_GlowRing", "a shrine: a soft ring of light and drifting lights");
        C(QWGodsMath.Burnt.Contains("QW_Ember") && QWGodsMath.Silver.Contains("QW_Glint"), "embers off a burnt offering, glints off silver");
        C(QWGodsMath.Memory == "QW_Memory" && QWGodsMath.Mist == "QW_Mist", "memory lights and low mist over the graves");
        C(QWGodsMath.Feast("Hollin").Contains("PetalFall") && QWGodsMath.Feast("Hollin").Contains("QW_Pollen") && !QWGodsMath.Feast("Hollin").Contains("QW_Petal"), "the Greening: falling petals and pollen");
        C(QWGodsMath.Feast("Smoulder").Contains("QW_Glint"), "the Deep Silver: glints");
        C(QWGodsMath.Feast("Pip").Contains("QW_Moth") && QWGodsMath.Feast("Pip").Contains("QW_Firefly") && QWGodsMath.Feast("Undertow").Contains("QW_Moth")
          && QWGodsMath.LampNight("Pip") && QWGodsMath.LampNight("Undertow") && !QWGodsMath.LampNight("Hush"), "the lamp nights: moths and fireflies at the lamps");
        C(QWGodsMath.Feast("Hush").Contains("QW_SnowBokeh"), "Hush's supper: snow sparkle");
        C(QWGodsMath.Feast("Bellwether").Count > 0 && QWGodsMath.Feast("Morel").Contains("QW_Steam") && QWGodsMath.Feast("Selene").Count == 0,
            "each festival its own: seeds over the long grass, steam off the stew, nothing for Selene's watch");

        // ---------------- The seams ----------------
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Read(string rel) => File.ReadAllText(Path.Combine(src, rel.Replace('/', Path.DirectorySeparatorChar)));
        string fx = Read("Gods/QWGodFx.cs");
        C(fx.Contains("public static bool On => QuietWondersFx.On;") && fx.Contains("QuietWondersFx.Show(") && fx.Contains("QuietWondersFx.ShowWith(")
          && !fx.Contains("map.flecks.CreateFleck"), "everything through the shared helper (its own spawn, the camera's view, the setting)");
        C(!fx.Contains(".Translate(") && !Read("Gods/QWGodsMath.cs").Contains(".Translate("), "no words: an effect names no god");
        C(fx.Contains("return grave == null || !grave.HasCorpse ? 0 :") && fx.Contains("remembered[key] = now + Rand.Range(240, 420);"),
            "memory lights only over a grave that holds someone, every few seconds at most");
        C(fx.Contains("grave.Roofed(map)) return false;"), "the low mist only under the open sky");
        C(fx.Contains("IndexOf(\"Funeral\"") && fx.Contains("rite.selectedTarget.Thing is Building_Grave"), "a game's funeral ends with memory lights at its grave");
        C(!fx.Contains("is JobDriver_VisitGrave") && fx.Contains("(the game's JobDriver_VisitGrave) and its anniversaries it lights itself"),
            "Quiet Wonders lights the game's own grave visits and the anniversaries itself: not done twice");

        // Every place changed keeps the game's own effect for when Quiet Wonders is off.
        var guarded = new (string file, string qw, string fallback)[]
        {
            ("Gods/Touch/GodTouchFx.cs", "if (key == \"Murmur\" && QWGodFx.WaterSigns(", "FleckMaker.WaterSplash("),
            ("Gods/Touch/GodTouchFx.cs", "int own = QWGodFx.God(map, key", "GodFx.Throw(d, at, map"),
            ("Gods/Presence/GodFx.cs", "if (QWGodFx.Domain(map, look.domain, loc, 2, 0.8f, a) == 0)", "Throw(Own(ref spark, OwnSpark)"),
            ("Gods/Presence/GodFx.cs", "QWGodFx.Domain(map, look.domain, loc, 1, 0.6f * body, c.ColorA) > 0))", "Throw(Own(ref mote, OwnMote)"),
            ("Gods/Presence/GodFx.cs", "if (QWGodFx.Scatter(p.Map, QWGodsMath.ShrineLights, loc, 1, 0.15f, c) == 0)", "Throw(holy ?? Own(ref mote, OwnMote)"),
            ("Gods/OnMap/OwnSeven.cs", "|| QWGodFx.Lights(map, loc, c, n, spread, scale) > 0) return;", "GodFx.Throw(mote,"),
            ("Gods/OnMap/OwnSeven.cs", "if (QWGodFx.SnowPuff(map, c.ToVector3Shifted()) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (!QWGodFx.Drift(map, Rand.Bool ? \"QW_Leaf\" : \"QW_Seed\"", "GodFx.Throw("),
            ("Gods/OnMap/GodOmensOwn.cs", "QWGodFx.Scatter(map, QWGodsMath.ShrineLights, at.ToVector3Shifted() + new Vector3(0f, 0f, 0.25f), 12", "GodFx.Throw("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (QWGodFx.Steam(map, v.ToVector3Shifted(), 5) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (QWGodFx.Sparks(map, console.TrueCenter(), 4) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (QWGodFx.WaterSigns(map, at.ToVector3Shifted(), 8, 2.2f) == 0)", "FleckMaker.ThrowDustPuffThick("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (!QuietWondersFx.Show(map, \"QW_Glint\", loc,", "GodFx.Throw("),
            ("Gods/OnMap/GodOmensOwn.cs", "QWGodFx.Drift(map, \"QW_Seed\"", "GodFx.Throw("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (QWGodFx.Glints(map, coin.DrawPos, 2, 0.15f", "FleckMaker.ThrowLightningGlow("),
            ("Gods/OnMap/GodOmensOwn.cs", "if (QWGodFx.SnowPuff(map, c.ToVector3Shifted()) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/GodOmensReview.cs", "if (QWGodFx.Scatter(map, new[] { \"QW_Moth\" }", "GodFx.Throw(mote,"),
            ("Gods/OnMap/GodOmensReview.cs", "if (QWGodFx.WaterSigns(map, at.ToVector3Shifted(), 8, 2.4f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/Worship/Worship.cs", "if (qw > 0) return;", "FleckMaker.Static(cell, map, dark ? FleckDefOf.PsycastAreaEffect : FleckDefOf.Meditating, scale);"),
            ("Gods/Worship/WorshipJobs.cs", "pawn.IsHashIntervalTick(400, delta) && PrayerLight() == 0)", "FleckMaker.ThrowMetaIcon("),
            ("Gods/Worship/WorshipJobs.cs", "QWGodFx.Scatter(pawn.Map, QWGodsMath.ShrineLights, pawn.DrawPos + new Vector3(0f, 0f, 0.5f), 1, 0.2f, Vows.PilgrimGod(pawn)", "FleckMaker.ThrowMetaIcon("),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.SnowSparkle(map, cell.ToVector3Shifted(), 4, 0.4f) == 0)", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.Lights(map, cell.ToVector3Shifted(), Sun, 8, 0.5f, 0.4f) == 0)", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.God(map, g, cell.ToVector3Shifted(), 4, 0.6f) == 0)", "GodFx.Throw("),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.Embers(map, cell.ToVector3Shifted(), 5, 0.4f) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/Worship/OfferingWays.cs", "QuietWondersFx.Scatter(map, \"QW_Pollen\"", "GodFx.Throw("),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.Sparks(map, cell.ToVector3Shifted(), 2) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.Sparks(map, broken.TrueCenter(), 3) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/Worship/OfferingWays.cs", "if (TakenUpStreak(map, cell.ToVector3Shifted()) == 0)", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.Lights(map, cell.ToVector3Shifted(), Silver, 8, 0.5f, 0.35f) == 0)", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.WaterSigns(map, where.ToVector3Shifted(), 4, 1.5f) == 0)", "FleckMaker.WaterRipple("),
            ("Gods/Worship/OfferingWays.cs", "if (QWGodFx.Glints(map, v.DrawPos + new Vector3(0f, 0f, 0.15f), 4, 0.35f, Gold) == 0)", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Presence/GodPresenceShows.cs", "QWGodFx.Drift(map, Rand.Bool ? \"QW_Leaf\" : \"QW_Seed\", cell.ToVector3Shifted(), to", "Throw(c, map, from, Green"),
            ("Gods/Presence/GodPresenceShows.cs", "if (foot.IsValid && QWGodFx.Steam(map, foot.ToVector3Shifted(), 1) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/Presence/GodPresenceShows.cs", "if (ore.IsValid && !QuietWondersFx.Show(map, \"QW_Glint\"", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Presence/GodPresenceShows.cs", "if (calm != null && QWGodFx.Lights(", "Throw(c, map, calm.DrawPos"),
            ("Gods/Presence/GodPresenceShows.cs", "\"QW_Pollen\", at, new Color(Pale.r, Pale.g, Pale.b, 0.8f))", "Throw(c, map, cell.ToVector3Shifted() + new Vector3(Rand.Value"),
            ("Gods/Presence/GodPresenceShows.cs", "if (fire != null && QWGodFx.Embers(", "Throw(c, map, fire.TrueCenter()"),
            ("Gods/Presence/GodPresenceShows.cs", "if (machine != null && QWGodFx.Sparks(map, machine.TrueCenter(), 2) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/Presence/GodPresenceShows.cs", "new[] { \"QW_SnowBokeh\" }, cell.ToVector3Shifted(), 1, 0.5f)", "Throw(c, map, cell.ToVector3Shifted(), Frost"),
            ("Gods/Presence/GodPresenceShows.cs", "if (sleeper != null && QWGodFx.Lights(", "Throw(c, map, sleeper.DrawPos"),
            ("Gods/Presence/GodPresenceShows.cs", "if (water.IsValid && !QuietWondersFx.Show(map, \"QW_Glint\"", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Presence/GodPresenceShows.cs", "if (wet.IsValid && !QuietWondersFx.Show(map, \"QW_Ripple\"", "FleckMaker.WaterRipple("),
            ("Gods/Presence/GodPresenceShows.cs", "if (coins != null && !QuietWondersFx.Show(map, \"QW_Glint\"", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Presence/GodPresenceShows.cs", "QuietWondersFx.Show(map, \"QW_SmokeThread\", curl", "Throw(c, map, curl"),
            ("Gods/Presence/GodPresenceShows.cs", "if (QWGodFx.Steam(map, v.ToVector3Shifted(), 4) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/Presence/GodPresenceShows.cs", "else if (!QuietWondersFx.Show(map, \"QW_Vapor\"", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/Presence/GodPresenceShows.cs", "if (QWGodFx.WaterSigns(map, at.ToVector3Shifted(), 6, 2.2f) == 0)", "FleckMaker.WaterRipple("),
            ("Gods/Presence/GodPresenceShows.cs", "if (QWGodFx.Glints(map, coin.DrawPos, 1, 0.1f, Gold) == 0)", "FleckMaker.ThrowLightningGlow("),
            ("Gods/Presence/GodTrails.cs", "if (QWGodFx.Sparks(map, loc, 1) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/Presence/GodTrails.cs", "if (QWGodFx.WaterSigns(map, loc, 1, 0.3f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/Presence/GodTrails.cs", "if (QWGodFx.SnowPuff(map, loc) == 0)", "GodFx.Throw(GodLookDef.Mote(\"Mote_WhiteIce\")"),
            ("Gods/Presence/GodTrails.cs", "if (QWGodFx.Scatter(map, Petals, loc, 1, 0.3f) == 0)", "GodFx.Throw(GodLookDef.Mote(\"Mote_Flowers\")"),
            ("Gods/Presence/GodTrails.cs", "if (QWGodFx.Lights(map, loc, color, 1, 0.2f, 0.3f) == 0)", "GodFx.Throw(GodFx.MoteDef"),
            ("Gods/Presence/GodTrails.cs", "if (QWGodFx.WaterSigns(map, spring.ToVector3Shifted(), 3, 0.5f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/OnMap/OwnPip.cs", "if (QWGodFx.Sparks(map, t.TrueCenter(), 3) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnPip.cs", "if (QWGodFx.Sparks(t.Map, t.TrueCenter(), 4) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnPip.cs", "if (QWGodFx.Sparks(map, console.TrueCenter(), 5) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnPip.cs", "if (QWGodFx.Sparks(map, term.TrueCenter(), 4) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnPip.cs", "if (QWGodFx.Sparks(turret.Map, turret.TrueCenter(), 2) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnPip.cs", "else if (QWGodFx.Sparks(mended.Map, mended.TrueCenter(), 3) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnSmoulder.cs", "QWGodFx.Steam(map, at.ToVector3Shifted(), 2, 0.4f) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/OwnSmoulder.cs", "QWGodFx.Steam(map, c.ToVector3Shifted(), 1, 0.3f) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/OwnHollin.cs", "if (QWGodFx.God(map, g, c.ToVector3Shifted(), 1, 0.3f) == 0)", "FleckMaker.ThrowDustPuff("),
            ("Gods/OnMap/OwnDucat.cs", "if (QWGodFx.Glints(map, c.ToVector3Shifted(), 1, 0.1f) == 0)", "FleckMaker.ThrowLightningGlow("),
            ("Gods/OnMap/OwnDucat.cs", "if (QWGodFx.Glints(map, v.DrawPos + new Vector3(0f, 0f, 0.15f), 3, 0.3f) == 0)", "FleckMaker.ThrowLightningGlow("),
            ("Gods/OnMap/OwnDucat.cs", "if (QWGodFx.Glints(map, s.coinAt.ToVector3Shifted(), 2, 0.2f", "FleckMaker.ThrowLightningGlow("),
            ("Gods/OnMap/OwnHush.cs", "!QuietWondersFx.Show(map, \"QW_Vapor\"", "FleckMaker.ThrowDustPuffThick("),
            ("Gods/OnMap/OwnRound3.cs", "if (QWGodFx.Scatter(map, Foxfire, at.ToVector3Shifted(), 5, 1.8f, Green) == 0)", "OwnHappenings.Glow(map, at, Green"),
            ("Gods/OnMap/OwnRound3.cs", "if (QWGodFx.Scatter(map, Foxfire, s.foxAt.ToVector3Shifted(), 2, 1.8f, Green) == 0)", "OwnHappenings.Glow(map, s.foxAt"),
            ("Gods/OnMap/OwnRound3.cs", "if (QWGodFx.Sparks(map, piece.TrueCenter(), 2) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnRound3.cs", "QWGodFx.Sparks(map, piece.TrueCenter(), 1) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnRound3.cs", "if (QWGodFx.WaterSigns(map, c.ToVector3Shifted(), 2, 0.5f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/OnMap/OwnRound8.cs", "if (QWGodFx.WaterSigns(map, c.ToVector3Shifted(), 2, 0.4f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/OnMap/OwnRound8.cs", "if (QWGodFx.SnowPuff(map, c.ToVector3Shifted()) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/OwnMurmur.cs", "if (QWGodFx.WaterSigns(map, c0.ToVector3Shifted(), 2, 0.3f) == 0)", "FleckMaker.ThrowDustPuffThick("),
            ("Gods/OnMap/OwnFeasts.cs", "if (QWGodFx.Feast(map, \"Hollin\", c.ToVector3Shifted(), 2, 0.5f) == 0)", "OwnHappenings.Glow(map, c, Green"),
            ("Gods/OnMap/OwnFeasts.cs", "if (QWGodFx.Feast(map, \"Smoulder\", at.ToVector3Shifted(), 5, 0.5f) == 0)", "FleckMaker.ThrowAirPuffUp("),
            ("Gods/OnMap/OwnFeasts.cs", "if (QWGodFx.Steam(p.Map, stove.TrueCenter(), 3, 0.3f) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnFeasts.cs", "if (QWGodFx.Sparks(p.Map, t.TrueCenter(), 2) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/OwnFeasts.cs", "QWGodFx.Steam(pawn.Map, at, 1, 0.3f)) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/Between/BetweenSmoulder.cs", "if (QWGodFx.God(map, g, loc, 5, 0.6f) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/Between/BetweenMurmur.cs", "if (QWGodFx.WaterSigns(map, s.b.DrawPos, 4, 0.6f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/OnMap/Between/BetweenMurmur.cs", "QWGodFx.WaterSigns(map, s.a.DrawPos, 3, 0.6f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/OnMap/Between/BetweenPip.cs", "if (QWGodFx.Sparks(map, loc, 4) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/OnMap/Between/BetweenHollin.cs", "if (QWGodFx.God(map, g, c.ToVector3Shifted(), 1, 0.3f) == 0)", "FleckMaker.ThrowDustPuff("),
            ("Gods/OnMap/GodGifts.cs", "if (QWGodFx.God(map, god, at.ToVector3Shifted(), 4, 1f) == 0)", "FleckMaker.ThrowLightningGlow("),
            ("Gods/OnMap/GodGifts.cs", "QWGodFx.God(p.Map, god, p.DrawPos, 3, 0.5f) == 0)", "FleckMaker.ThrowLightningGlow("),
            ("Gods/World/GodHealth.cs", "if (QWGodFx.Domain(map, \"Healing\", p.DrawPos, 3, 0.4f, g.colour) == 0)", "FleckMaker.ThrowMetaIcon("),
            ("Gods/World/GodVoid.cs", "QWGodFx.God(map, g, p.DrawPos, 3, 0.6f, true) == 0)", "FleckMaker.ThrowMetaIcon("),
            ("Gods/World/GodWorldGifts.cs", "QWGodFx.God(map, g, p.DrawPos, 3, 0.6f) == 0)", "FleckMaker.ThrowMetaIcon("),
            ("Gods/World/GodWorldGifts.cs", "QWGodFx.God(p.Map, r, p.DrawPos, 3, 0.6f) == 0)", "FleckMaker.ThrowMetaIcon("),
            ("Gods/World/GodPeoples.cs", "if (QWGodFx.Scatter(map, QWGodsMath.ShrineLights, d.pawn.DrawPos", "FleckMaker.ThrowMetaIcon("),
            ("Gods/Saints/SaintsPlaces.cs", "QWGodFx.Shrine(p.Map, t.TrueCenter()", "FleckMaker.ThrowMetaIcon("),
            ("Gods/Among/MurmurFishers.cs", "if (QWGodFx.WaterSigns(map, at.ToVector3Shifted(), 3, 0.5f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/Touch/GodTouchEffects.cs", "if (QWGodFx.WaterSigns(map, x.ToVector3Shifted(), 1, 0.3f) == 0)", "FleckMaker.WaterSplash("),
            ("Gods/Belief/PawnGodsActs.cs", "if (QWGodFx.Sparks(map, at.ToVector3Shifted(), 2) == 0)", "FleckMaker.ThrowMicroSparks("),
            ("Gods/Belief/PawnGodsActs.cs", "if (!QuietWondersFx.Show(map, \"QW_Splash\"", "FleckMaker.WaterSplash("),
            ("Gods/Belief/PawnGodsActs.cs", "if (QWGodFx.Scatter(map, QWGodsMath.ShrineLights, pawn.DrawPos", "FleckMaker.ThrowMetaIcon(")
        };
        var cache = new Dictionary<string, string>();
        foreach (var (file, q, fallback) in guarded)
        {
            if (!cache.TryGetValue(file, out var code)) cache[file] = code = Read(file);
            int i = code.IndexOf(q, StringComparison.Ordinal);
            int f = i < 0 ? -1 : code.IndexOf(fallback, i, StringComparison.Ordinal);
            C(i >= 0 && f > i && f - i < 900, $"{file}: Quiet Wonders' own ({q.Trim()}), the game's own after it when it shows nothing ({fallback})");
        }

        // Where nothing showed before, Quiet Wonders' alone (nothing new without it).
        var added = new (string file, string q)[]
        {
            ("Gods/Worship/Offerings.cs", "QWGodFx.Laid(lying, shrine, o.kind == OfferingKind.Silver);"),
            ("Gods/GodDeeds.cs", "QWGodFx.Eulogy(dead);"),
            ("Gods/Worship/GodRites.cs", "QWGodFx.Funeral(__instance);"),
            ("Touches/VisualTouches.cs", "QWGodFx.Remembering(map, cell);"),
            ("Gods/OnMap/OwnHush.cs", "QWGodFx.Memory(map, grave.TrueCenter(), 2, 0.4f);"),
            ("Gods/OnMap/MogsWays.cs", "QWGodFx.GraveMist(map, g.Position);"),
            ("Gods/OnMap/MogsWays.cs", "QWGodFx.Memory(map, p.DrawPos, 2, 0.3f);"),
            ("Gods/OnMap/MogsWays.cs", "QWGodFx.Memory(corpse.Map, corpse.DrawPos, 1, 0.3f);"),
            ("Gods/Presence/GodPresenceShows.cs", "QWGodFx.GraveMist(map, grave.Position);"),
            ("Gods/World/GodHealth.cs", "QWGodFx.Glints(map, at.ToVector3Shifted(), 3, 0.3f);"),
            ("Gods/OnMap/OwnFeasts.cs", "OwnHappenings.Safe(\"a festival's look\", () => Look(s, s.map));")
        };
        foreach (var (file, q) in added)
        {
            if (!cache.TryGetValue(file, out var code)) cache[file] = code = Read(file);
            C(code.Contains(q), $"{file}: {q} (nothing showed there before; nothing new without Quiet Wonders)");
        }

        // Every use of the gods' helper anywhere in the mod is one of the guarded or the added places.
        var known = guarded.Select(g => g.qw).Concat(added.Select(a => a.q)).ToList();
        foreach (var path in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            string rel = path.Substring(src.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
            if (rel == "Gods/QWGodFx.cs" || rel == "Gods/QWGodsMath.cs") continue;
            var lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i];
                if (!l.Contains("QWGodFx.") || l.TrimStart().StartsWith("//") || l.TrimStart().StartsWith("///")) continue;
                bool ok = l.Contains("== 0") || l.Contains("> 0") || l.Contains("QWGodFx.On") || l.Contains("!QWGodFx.") || l.Contains("int qw") || l.Contains("qw +=")
                          || l.Contains("QWGodFx.Feast(map, \"Hollin\", (s.thing") || l.Contains("QWGodFx.Feast(map, \"Bellwether\"") || l.Contains("QWGodFx.Feast(map, s.god")
                          || l.Contains("QWGodFx.Feast(map, \"Hush\", s.at") || l.Contains("QWGodFx.Memory(map, grave.TrueCenter(), 1, 0.4f)")
                          || l.Contains("QWGodFx.Memory(map, g.TrueCenter(), 1, 0.3f)") || l.Contains("return cell.IsValid && QWGodFx.Drift")
                          || l.Contains("return cell.IsValid ? QWGodFx.Scatter") || known.Any(k => l.Contains(k.Trim()))
                          // The prayer's light (WorshipJobs.PrayerLight), whose answer the job checks before the game's own.
                          || l.Contains("if (t != null && t.Spawned) return QWGodFx.Shrine(") || l.Contains("return QWGodFx.Scatter(pawn.Map, QWGodsMath.ShrineLights");
                C(ok, $"{rel}:{i + 1} uses Quiet Wonders' effects only with the game's own after it, or where nothing showed before");
            }
        }
        C(Read("Gods/Presence/GodPresenceShows.cs").Contains("if (!QWGodFx.On) return false;") && Read("Gods/Presence/GodPresenceShows.cs").Contains("if (!QWGodFx.On || !Rand.Chance(0.1f)) return;"),
            "over the land a few at a time: the presence's own now and then, the mist over a grave rarely");
        C(Read("Gods/OnMap/OwnFeasts.cs").Contains("if (s.god != \"Hush\" && map.mapTemperature.OutdoorTemp < 5f) return;"), "no butterflies or moths at a festival in the cold");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
