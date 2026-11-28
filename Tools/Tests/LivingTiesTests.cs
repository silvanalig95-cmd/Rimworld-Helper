using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The living land's ties (docs/design/living-land-ties.md; Source/ColonyCouncil/Nature/Ties*.cs): E1 the gods in the seasons
/// (which god a season's or a year's extreme is read as, the anger, gift or sign, the keeper's reading leaned and eased, the
/// gods drawn near, the rite's answer at first light and who can give it), E2 the council's questions about the land (the
/// field's rest and its ground, the lean year's hunt, the water shared, the herd thinned, the crop for a changing land, the old
/// tree), how wet the season reads with the climate (LandWet), the book's short lines and caps, the defs, lines and words,
/// the save's models, the clock, the Almanac, and the seams in the gods and the land (the gods unseen: no favour shown, no
/// rule told).
/// </summary>
public static class LivingTiesTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the land's ties: " + what);
        }

        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        // ================= E1: a hard season read as a god's temper =================

        var dry = TiesMath.ReadingOf(ExtremeScope.Season, SeasonKind.Dry, YearKind.Ordinary, 2);
        C(dry.Valid && dry.gods[0] == "Helios" && dry.kind == HandKind.Wrath && dry.hard == TiesHard.Drought, "a very dry summer is read as Helios's anger first (the player: \"some say Helios is angry\")");
        var winter = TiesMath.ReadingOf(ExtremeScope.Season, SeasonKind.Cold, YearKind.Ordinary, 4);
        C(winter.Valid && winter.gods.Contains("Selene") && winter.gods.Contains("Hush") && winter.kind == HandKind.Wrath && winter.hard == TiesHard.Winter,
            "a hard winter is read as Hush's or Selene's (the player: \"Selene in a long winter\")");
        C(TiesMath.ReadingOf(ExtremeScope.Year, SeasonKind.Ordinary, YearKind.NoSummer, 2).gods[0] == "Selene"
          && TiesMath.ReadingOf(ExtremeScope.Year, SeasonKind.Ordinary, YearKind.Drought, 1).hard == TiesHard.Drought
          && TiesMath.ReadingOf(ExtremeScope.Year, SeasonKind.Ordinary, YearKind.Floods, 1).hard == TiesHard.Wet, "a year's own extremes: no summer, a dry year, a year of heavy rain");
        C(TiesMath.ReadingOf(ExtremeScope.Season, SeasonKind.Warm, YearKind.Ordinary, 2).kind == HandKind.Wrath
          && TiesMath.ReadingOf(ExtremeScope.Season, SeasonKind.Warm, YearKind.Ordinary, 4).kind == HandKind.Gift
          && TiesMath.ReadingOf(ExtremeScope.Season, SeasonKind.Snowless, YearKind.Ordinary, 4).kind == HandKind.Sign, "a hot summer an anger, a mild winter a gift, a winter without snow a sign");
        C(!TiesMath.ReadingOf(ExtremeScope.Rare, SeasonKind.Ordinary, YearKind.Ordinary, 4).Valid && !TiesMath.ReadingOf(ExtremeScope.Season, SeasonKind.Ordinary, YearKind.Ordinary, 2).Valid,
            "once in a lifetime is the climate's own believer's word (not read twice), and an ordinary season is no one's");
        var tags = new HashSet<string>();
        foreach (ExtremeScope sc in Enum.GetValues(typeof(ExtremeScope)))
        foreach (SeasonKind k in Enum.GetValues(typeof(SeasonKind)))
        foreach (YearKind y in Enum.GetValues(typeof(YearKind)))
        for (int role = 1; role <= 4; role++)
        {
            var r = TiesMath.ReadingOf(sc, k, y, role);
            if (!r.Valid) continue;
            tags.Add(r.tag);
            C(r.gods.All(g => new[] { "Helios", "Selene", "Hush", "Murmur", "Cirrus", "Smoulder" }.Contains(g)), $"{r.tag}: gods of the sky, the sun and moon, the cold, the rain and the mountain only");
        }
        C(tags.SetEquals(TiesMath.Tags), "every reading's tag is in the list the lines are written for, and every listed tag can come");
        C(TiesMath.AsksRite(TiesHard.Drought) && TiesMath.AsksRite(TiesHard.Winter) && !TiesMath.AsksRite(TiesHard.Heat) && !TiesMath.AsksRite(TiesHard.Wet) && !TiesMath.AsksRite(TiesHard.Mild),
            "a rite is asked for in a drought or a long winter only");
        C(TiesMath.Severe(ExtremeScope.Year) && !TiesMath.Severe(ExtremeScope.Season), "a year's extreme is severe, a season's not");

        // The keeper's reading, leaned while the season lasts.
        bool tilt = true;
        for (int truth = 0; truth < GodTemperMath.Steps; truth++)
        {
            tilt &= TiesMath.Tilted(truth, HandKind.Wrath, false, false) == Math.Min(truth, 1);
            tilt &= TiesMath.Tilted(truth, HandKind.Wrath, true, false) == 0;
            tilt &= TiesMath.Tilted(truth, HandKind.Wrath, true, true) == Math.Min(truth, GodTemperMath.Unknown);
            tilt &= TiesMath.Tilted(truth, HandKind.Gift, false, false) == Math.Max(truth, 3);
            tilt &= TiesMath.Tilted(truth, HandKind.Sign, false, false) == truth;
        }
        C(tilt, "taken for an anger the keeper reads it cold (angry in a year's), eased to silent after a rite; a gift warm; a sign as it is");
        C(TiesMath.Tilted(-5, HandKind.Gift, false, false) == 3 && TiesMath.Tilted(99, HandKind.Wrath, false, true) == GodTemperMath.Unknown, "never a step outside the seven");
        C(TiesMath.BandFits(0, HandKind.Wrath) && TiesMath.BandFits(1, HandKind.Wrath) && !TiesMath.BandFits(2, HandKind.Wrath) && TiesMath.BandFits(4, HandKind.Gift)
          && !TiesMath.BandFits(1, HandKind.Gift) && !TiesMath.BandFits(0, HandKind.Sign), "the words name the season only when the reading agrees with it");

        // The gods drawn near in their seasons.
        C(TiesMath.Stir(GodStir.Drought, SeasonKind.Ordinary, false, 2, YearKind.Drought) == 0.9f && TiesMath.Stir(GodStir.Drought, SeasonKind.Dry, true, 2, YearKind.Ordinary) == 0.8f
          && TiesMath.Stir(GodStir.Drought, SeasonKind.Dry, false, 2, YearKind.Ordinary) < 0.5f, "a dry year or a very dry season stirs the drought's gods most");
        C(TiesMath.Stir(GodStir.HardWinter, SeasonKind.Cold, true, 4, YearKind.Ordinary) > TiesMath.Stir(GodStir.HardWinter, SeasonKind.Cold, true, 1, YearKind.Ordinary)
          && TiesMath.Stir(GodStir.HardWinter, SeasonKind.Snowy, true, 4, YearKind.Ordinary) > 0f && TiesMath.Stir(GodStir.Heat, SeasonKind.Warm, true, 2, YearKind.Ordinary) > 0f
          && TiesMath.Stir(GodStir.Heat, SeasonKind.Warm, true, 4, YearKind.Ordinary) == 0f, "a hard winter, deep snow, a hot summer (not a mild winter)");
        bool stirs = true;
        foreach (GodStir s in Enum.GetValues(typeof(GodStir)))
        foreach (SeasonKind k in Enum.GetValues(typeof(SeasonKind)))
        foreach (YearKind y in Enum.GetValues(typeof(YearKind)))
        {
            float st = TiesMath.Stir(s, k, true, 4, y);
            stirs &= st >= 0f && st <= 1f;
            if (s != GodStir.Drought && s != GodStir.HardWinter && s != GodStir.Heat && s != GodStir.Storm) stirs &= st == 0f;
        }
        C(stirs, "every stir 0 to 1, and only the weather's own stirs");

        // A rite's answer at first light.
        C(TiesMath.AnswerChance(false, true, 6, true, false) == 0f && TiesMath.AnswerChance(true, false, 6, true, false) == 0f,
            "no answer from a god people don't hold to keep the rain (or the cold), nor one worship doesn't move (Helios)");
        C(TiesMath.AnswerChance(true, true, 2, false, true) < TiesMath.AnswerChance(true, true, 2, false, false)
          && TiesMath.AnswerChance(true, true, 2, true, false) > TiesMath.AnswerChance(true, true, 2, false, false)
          && TiesMath.AnswerChance(true, true, 5, false, false) > TiesMath.AnswerChance(true, true, 1, false, false), "an offering less than a rite; more for a god near, or one that stands well");
        bool range = true;
        for (int step = 0; step < 7; step++)
        {
            float ch = TiesMath.AnswerChance(true, true, step, step % 2 == 0, step % 3 == 0);
            range &= ch >= 0.05f && ch <= 0.7f;
        }
        C(range, "a rite's answer is never sure: 5% to 70%");
        C(TiesMath.KeepsRain("Murmur") && TiesMath.KeepsRain("Cirrus") && !TiesMath.KeepsRain("Helios") && TiesMath.KeepsCold("Hush") && TiesMath.KeepsCold("Selene"), "who people hold keeps the rain and the cold");

        // ================= How wet the season reads (LandWet) =================

        C(TiesMath.Wet(0.5f, SeasonKind.Ordinary, false, false, YearKind.Ordinary, false) == 0.5f, "an ordinary season reads as the record does");
        C(TiesMath.Wet(0.5f, SeasonKind.Dry, true, false, YearKind.Ordinary, false) < TiesMath.Wet(0.5f, SeasonKind.Dry, false, false, YearKind.Ordinary, false)
          && TiesMath.Wet(0.5f, SeasonKind.Dry, false, false, YearKind.Ordinary, false) < 0.5f && TiesMath.Wet(0.5f, SeasonKind.Wet, true, false, YearKind.Ordinary, false) > 0.6f,
            "a dry season reads drier, a very dry one more so; a wet one wetter");
        C(TiesMath.Wet(0.5f, SeasonKind.Dry, true, true, YearKind.Ordinary, false) == 0.5f, "not where snow is what falls");
        C(LandMath.State(TiesMath.Wet(0.6f, SeasonKind.Ordinary, false, false, YearKind.Drought, false)) == LandWetness.Dry
          && LandMath.State(TiesMath.Wet(0.2f, SeasonKind.Ordinary, false, false, YearKind.Floods, false)) == LandWetness.Wet, "a dry year's seasons a drought, a flood year's a flood");
        C(TiesMath.Wet(0.5f, SeasonKind.Ordinary, false, false, YearKind.Ordinary, true) < 0.5f && TiesMath.Wet(0.02f, SeasonKind.Dry, true, false, YearKind.Ordinary, true) == 0f
          && TiesMath.Wet(0.99f, SeasonKind.Wet, true, false, YearKind.Ordinary, false) == 1f, "the water drawn takes a little off; always 0 to 1");

        // ================= E2: the land's questions =================

        C(TiesMath.FallowCells(0, false) == 0 && TiesMath.FallowCells(10, false) == 4 && TiesMath.FallowCells(80, false) == 20 && TiesMath.FallowCells(400, false) == 30
          && TiesMath.FallowCells(80, true) == 10 && TiesMath.FallowCells(3, false) == 3, "a rested field's ground: a quarter, 4 to 30 cells, half under fodder, never more than there is");
        C(TiesMath.Rested("Soil") == "SoilRich" && TiesMath.Rested("Gravel") == "Soil" && TiesMath.Rested("PackedDirt") == "Soil" && TiesMath.Rested("SoilRich") == null
          && TiesMath.Rested("Sand") == null && TiesMath.Rested("WaterShallow") == null, "a step better: gravel and packed earth to soil, soil to rich soil, nothing else");
        C(TiesMath.FallowAfter >= 4 && TiesMath.FallowMinCells > 0, "a field is asked about after several seasons in use");
        C(TiesMath.Lean(SeasonKind.Ordinary, false, YearKind.NoSummer, 2, 30f) && TiesMath.Lean(SeasonKind.Cold, true, YearKind.Ordinary, 1, 30f)
          && !TiesMath.Lean(SeasonKind.Cold, false, YearKind.Ordinary, 1, 30f) && TiesMath.Lean(SeasonKind.Ordinary, false, YearKind.Ordinary, 4, 3f)
          && !TiesMath.Lean(SeasonKind.Ordinary, false, YearKind.Ordinary, 2, 3f) && !TiesMath.Lean(SeasonKind.Wet, true, YearKind.Floods, 2, 30f), "a lean year: no summer, a dry year, a hard season, a winter short of food");
        C(TiesMath.HardHunt(1) == 2 && TiesMath.HardHunt(9) == 3 && TiesMath.HardHunt(60) == 6 && TiesMath.FewHunt == 2, "a hard hunt a third of the game, 2 to 6 head; the careful one 2");
        C(TiesMath.Thin(4) == 1 && TiesMath.Thin(12) == 3 && TiesMath.Thin(40) == 4, "the herd thinned by a quarter, 1 to 4");
        C(TiesMath.WaterPrice(2) == 50 && TiesMath.WaterPrice(3) == 75 && TiesMath.WaterGoodwillShared > TiesMath.WaterGoodwillPaid && TiesMath.WaterGoodwillRefused < 0,
            "the water: 25 silver a head, more thanks for asking nothing, less for a refusal");
        C(TiesMath.CropWant(TrendKind.GrowShorter) == "quick" && TiesMath.CropWant(TrendKind.Drier) == "hardy" && TiesMath.CropWant(TrendKind.GrowLonger) == "long" && TiesMath.CropWant(TrendKind.Wetter) == "wet",
            "a changing land asks a quick crop, a hardy one, a long one or one for wet ground");
        var crops = new List<(float days, float sensitivity, float yield, bool wet)> { (11f, 1f, 22f, false), (3f, 1f, 6f, true), (5.8f, 0.4f, 11f, false) };
        C(TiesMath.CropFor("quick", crops) == 1 && TiesMath.CropFor("hardy", crops) == 2 && TiesMath.CropFor("long", crops) == 0 && TiesMath.CropFor("wet", crops) == 1
          && TiesMath.CropFor("quick", new List<(float, float, float, bool)>()) == -1, "corn for the long season, rice for the quick and the wet, potatoes for the poor ground");
        C(TiesMath.Old(10f, 15f) && !TiesMath.Old(2f, 0f) && !TiesMath.Old(5f, 30f) && TiesMath.Old(5f, 0f), "an old tree: three years at least, past half its kind's life");
        C(TiesMath.DeadWood(0f) == 10 && TiesMath.DeadWood(150f) == 38, "the dead wood of a kept tree: a quarter of its yield, 10 at least");

        // ================= The book's short lines =================

        var rec = new TiesSeasonRec { home = 7, god = 3, truth = 2, from = 1000, until = -1, year = 5502, quadrum = 1, kind = HandKind.Gift, hard = TiesHard.Mild, severe = true, asked = true,
            tag = "mild", label = "a very | mild winter", by = "Bram" };
        var back = TiesMath.UnpackSeason(TiesMath.Pack(rec));
        C(back != null && back.home == 7 && back.god == 3 && back.truth == 2 && back.from == 1000 && back.until == -1 && back.year == 5502 && back.quadrum == 1 && back.kind == HandKind.Gift
          && back.hard == TiesHard.Mild && back.severe && back.asked && !back.answered && back.tag == "mild" && back.label == "a very / mild winter" && back.by == "Bram",
            "a reading saved and read back (a bar in its words kept out)");
        C(rec.Open(1000) && rec.Open(5000) && !rec.Open(999) && !new TiesSeasonRec { from = 0, until = 10 }.Open(11), "a reading lasts from its start to its end");
        var f = TiesMath.UnpackField(TiesMath.Pack(new TiesFieldRec { home = -3, zone = 12, seasons = 6, rest = 22009, fodder = true, crop = "Plant_Rice" }));
        C(f != null && f.home == -3 && f.zone == 12 && f.seasons == 6 && f.rest == 22009 && f.fodder && !f.asked && f.crop == "Plant_Rice", "a field saved and read back");
        var a = TiesMath.UnpackAnswer(TiesMath.Pack(new TiesAnswerRec { home = 1, god = 4, at = 99, chance = 35, what = "rain" }));
        C(a != null && a.god == 4 && a.at == 99 && a.chance == 35 && a.what == "rain", "a rite's answer saved and read back");
        C(TiesMath.UnpackSeason("nonsense") == null && TiesMath.UnpackField("1|x|2|3|4|5") == null && TiesMath.UnpackAnswer("") == null, "a broken line read as nothing");
        C(TiesMath.PairOf(TiesMath.Pair(-2, "Muffalo"), out int ph, out string pv) && ph == -2 && pv == "Muffalo" && !TiesMath.PairOf("Muffalo", out _, out _), "a home and a value");
        var list = Enumerable.Range(0, 30).Select(i => i.ToString()).ToList();
        TiesMath.Cap(list, TiesMath.MaxKinds);
        C(list.Count == TiesMath.MaxKinds && list[0] == "6", "a list kept to its cap, the oldest let go");
        C(TiesMath.SeasonKey(5502, 3) == 22011, "a season's key");

        // ================= The defs, lines and words =================

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        var code = Directory.GetFiles(Path.Combine(src, "Nature"), "Ties*.cs").ToDictionary(Path.GetFileName, File.ReadAllText);
        string all = string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        var dilemmas = XDocument.Load(Path.Combine(root, "Defs", "DilemmaDefs", "Rimfolk_Ties_Dilemmas.xml")).Root!;
        var defs = dilemmas.Elements("ColonyCouncil.DilemmaDef").ToDictionary(e => (string)e.Element("defName"));
        C(TiesMath.Questions.All(defs.ContainsKey) && defs.Count == TiesMath.Questions.Length && defs.Count >= 7, $"the {defs.Count} questions, the rite and the land's own");
        foreach (var (name, d) in defs)
        {
            string worker = ((string)d.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(Regex.IsMatch(all, @"class " + worker + @"\b"), $"{name}: its worker is in the code");
            var opts = d.Element("options")!.Elements("li").ToList();
            C(opts.Count >= 3, $"{name}: three answers or more");
            foreach (var o in opts)
            {
                var effects = o.Element("effects")?.Elements("li").Select(e => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "")).ToList() ?? new List<string>();
                C(effects.Count > 0 && effects.All(c => Regex.IsMatch(all, @"class " + c + @"\b")), $"{name}, \"{(string)o.Element("label")}\": effects that are in the code");
                C(effects.Any(c => c != "DilemmaEffect_Trust" && c != "DilemmaEffect_Thought" && c != "DilemmaEffect_GodFavour"), $"{name}, \"{(string)o.Element("label")}\": more than a mood, trust or a god's hidden favour");
            }
            C(d.Element("texts")!.Elements("li").Count() >= 3, $"{name}: three openings or more");
            foreach (var t in d.Descendants("li").Select(x => x.Value).Concat(d.Descendants("outcome").Select(x => x.Value)).Concat(d.Descendants("label").Select(x => x.Value)))
            {
                string words = Regex.Replace(t, @"\[[^\]]*\]", "");
                C(!words.Contains('—') && !words.Contains('!'), $"{name}: no dashes or exclamations ({t.Substring(0, Math.Min(30, t.Length))})");
            }
        }
        foreach (var q in new[] { "Rimfolk_Ties_HardSeasonRite", "Rimfolk_Ties_LeanHunt", "Rimfolk_Ties_ShareWater", "Rimfolk_Ties_NewBeast" })
            C((string)defs[q].Element("timely") == "true" && (string)defs[q].Element("answerDays") == "1", $"{q} is asked in its moment, and answered within the day");
        var rite = defs["Rimfolk_Ties_HardSeasonRite"].Element("options")!.Elements("li").ToList();
        C(rite[0].ToString().Contains("DilemmaEffect_ShrineWords") && rite[0].ToString().Contains("DilemmaEffect_TiesRite") && rite[1].ToString().Contains("DilemmaEffect_LesserOffering")
          && rite[2].ToString().Contains("DilemmaEffect_TiesWork") && rite[2].ToString().Contains("DilemmaEffect_WorkParty"),
            "the rite said at the god's place, the offering carried there, or the day put into the work");
        C(!Regex.IsMatch(code["TiesCouncil.cs"], @"class DilemmaEffect_TiesRite : DilemmaEffect\s*\{[^}]*Describe"), "what the gods make of a rite is never on the answer's sheet");

        var pool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Ties_Pools.xml")).Root!.Descendants("li").Select(l => l.Value).ToList();
        string Body(string l) => l.Substring(l.IndexOf(']') + 1).Trim();
        List<string> Tags(string l) => l.Substring(1, l.IndexOf(']') - 1).Split(',').Select(x => x.Trim()).ToList();
        C(pool.All(l => l.StartsWith("[")), "every line is tagged for who says it and when");
        foreach (var t in TiesMath.Tags)
        {
            C(pool.Count(l => Tags(l).Contains(t) && Tags(l).Contains("named") && !Tags(l).Contains("olde") && !Tags(l).Any(x => x.StartsWith("godkey:"))) >= 2, $"{t}: a believer naming the god has lines");
            C(pool.Any(l => Tags(l).Contains(t) && Tags(l).Contains("unnamed")), $"{t}: a believer with no god to name has a line");
            C(pool.Any(l => Tags(l).Contains(t) && Tags(l).Contains("scoff")), $"{t}: a scoffer has an answer");
        }
        C(pool.Any(l => Tags(l).Contains("rainafter")) && pool.Any(l => Tags(l).Contains("coldbroke")), "a believer's word at first light, for rain and for the cold broken");
        C(pool.All(l => !Regex.IsMatch(Body(l).TrimEnd('.', '?'), @"[.!?]\s")), "one sentence each");
        C(pool.All(l => !Body(l).Contains('—') && !Body(l).Contains('!')), "no dashes or exclamations");
        C(pool.Where(l => Tags(l).Contains("scoff") || Tags(l).Contains("unnamed")).All(l => !l.Contains("{GOD")), "a scoffer and one with no god to name never name one");
        C(pool.Where(l => Tags(l).Contains("named")).All(l => l.Contains("{GOD}")), "a believer names the god by their own name for it");
        var godNames = new[] { "Hollin", "Smoulder", "Bellwether", "Morel", "Ennu", "Pip", "Cirrus", "Hush", "Undertow", "Helios", "Selene", "Tamiu", "Murmur", "Ducat", "Revel" };
        C(pool.All(l => !godNames.Any(g => Body(l).Contains(g))), "no line names a god outright: only as the speaker knows it");

        var keyed = new Dictionary<string, string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (var e in XDocument.Load(file).Root!.Elements())
                keyed[e.Name.LocalName] = e.Value;
        var mine = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Ties.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var used = code.Values.SelectMany(t => Regex.Matches(t, "\"(CC_Ties_[A-Za-z_]+)\"").Select(m => m.Groups[1].Value)).Distinct().ToList();
        foreach (var k in used.Where(k => !k.EndsWith("_")))
            C(keyed.ContainsKey(k), $"the words for {k}");
        foreach (var k in new[] { "CC_Ties_Dawn_rain", "CC_Ties_Dawn_cold", "CC_Ties_Belief_rain", "CC_Ties_Belief_cold" })
            C(mine.ContainsKey(k), $"the words for {k}");
        C(mine.Values.All(t => !Regex.IsMatch(t, @"\b(favour|favor|pleased|angry with the colony|wants)\b", RegexOptions.IgnoreCase)), "no word of a god's mind or favour in the part's own words");
        C(!mine["CC_Ties_Dawn_rain"].Contains("{GOD") && !mine["CC_Ties_Dawn_cold"].Contains("{GOD"), "the message at first light names no god and says no why");
        C(mine.ContainsKey("CC_Clock_Pass_RareTies") && mine["CC_Ties_TemperSince"].Contains("{SEASON}"), "the clock's name, and the season in the keeper's reading");

        // ================= The seams =================

        string temper = File.ReadAllText(Path.Combine(src, "Gods", "GodTemper.cs"));
        C(temper.Contains("truth = TiesSeasons.KeeperTruth(g, truth, now, out bool season);") && temper.Contains("if (season) unsure = true;")
          && temper.Contains("TiesSeasons.TemperWords(g, t.tick, band)"), "the keeper's reading leans on the season, said as some say, with the season's words (Gods/GodTemper.cs, marked)");
        C(File.ReadAllText(Path.Combine(src, "Gods", "GodNear.cs")).Contains("v = Math.Max(Read(map, s), TiesSeasons.Stir(map, s));"), "the gods drawn near in their seasons (Gods/GodNear.cs, marked)");
        C(code["TiesSeasons.cs"].Contains("LandClimate.ExtremeBegan += Began;") && code["TiesSeasons.cs"].Contains("LandClimate.ExtremeEnded += Ended;")
          && code["TiesSeasons.cs"].Contains("GodHands.ShowWith(") && code["TiesSeasons.cs"].Contains("x.scope == ExtremeScope.Rare) return;"),
            "the readings come from the climate's own events, through the gods' hands, once in a lifetime left to the climate");
        string wet = File.ReadAllText(Path.Combine(src, "Nature", "LandWet.cs"));
        C(wet.Contains("public static float SeasonWet(Map map)") && wet.Contains("TiesMath.Wet(") && wet.Contains("LandClimate.SeasonNow(map)"), "how wet the season reads takes the climate's own lean (LandWet, the seam the water reads through)");
        C(code.Values.All(t => !Regex.IsMatch(t, @"\.TakeDamage\(|AddHediff\(|HediffMaker")), "the ties hurt nobody");
        C(code.Values.All(t => !t.Contains("SetTerrain(") || t.Contains("map.terrainGrid.SetTerrain(")), "terrain changed only through the game's grid");
        C(code["TiesSeasons.cs"].Contains("GodLore.Believes(") && !Regex.IsMatch(code["TiesSeasons.cs"], @"Tell\.[A-Za-z]+\([^;]*Called\("), "a believer's word is kept as belief; a message never names the god");
        C(Sched.RareTies == 85 && Sched.RareOffsets.Contains(Sched.RareTies) && code["TiesBook.cs"].Contains("Sched.RareTies") && code["TiesBook.cs"].Contains("PassClock.Time(Pass.RareTies)"),
            "the ties' hour on its own slot (85), timed");
        string estimate = File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py"));
        foreach (var fld in new[] { "seasons", "fields", "answers", "temper", "kinds", "kept", "trends", "drawn", "seen" })
            C(estimate.Contains("\"Nature/TiesBook.cs:" + fld + "\"") && code["TiesBook.cs"].Contains("Scribe_Collections.Look(ref " + fld + ", \"" + fld + "\""), "the save's model for " + fld);
        string almanac = File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_Council_Weather.xml"));
        C(almanac.Contains("<heading>The land at the council, and the gods in its seasons</heading>") && almanac.Contains("What the gods make of a rite, an offering or a refusal is never said."),
            "the Almanac's paragraph, the gods unseen in it");
        C(File.Exists(Path.Combine(root, "docs", "design", "living-land-ties.md")), "the design note");
        string playout = File.ReadAllText(Path.Combine(root, "Tools", "playout_audit.py"));
        C(new[] { "DilemmaEffect_TiesWork", "DilemmaEffect_TiesTree", "DilemmaEffect_TiesTreeWords", "DilemmaEffect_TiesFallow", "DilemmaEffect_TiesHunt", "DilemmaEffect_TiesWater",
            "DilemmaEffect_TiesTame", "DilemmaEffect_TiesWatch", "DilemmaEffect_TiesResow", "DilemmaEffect_TiesCrop" }.All(c => playout.Contains("\"" + c + "\"")), "every answer's play-out known to the play-out audit");

        // Every def the ties name in code is in the game or the player's mods.
        var active = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var reader = new StreamReader(gz))
        {
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                var p = line.Split('\t');
                if (p.Length >= 4 && (p[0] == "TerrainDef" || p[0] == "GameConditionDef" || p[0] == "OfficeDef") && OffForNow.Counts(root, p[3], p[2])) active.Add(p[1]);
            }
        }
        foreach (var name in new[] { "Soil", "SoilRich", "Gravel", "PackedDirt", "ColdSnap" })
            C(active.Contains(name), name + " is in the player's game");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
