using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The land's animals and the words matched to the map (docs/content-B3-proposals.md, R1 and R2): the rut, the seals at the
/// fishing ground, the crows in the young crop, the fishing run's bear and the bear's den pick the land's own animal by its
/// part (Nature/LandRolesMath.cs, WildLife.LandKind), the names of before as the fallback; the first snow comes only with snow
/// on the map, the winter's first, and not within a day of the weather talk's or the calendar's telling; the rut names its
/// deer and hunts that kind alone; the birds come back only as the wild's flock does, named by kind, seen in the air only
/// with Quiet Wonders. The animals are checked against the player's active mods (docs/player-mods/races.tsv).
/// </summary>
public static class LandRolesTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the land's animals: " + what);
        }

        // ================= The animals, as the game reads them from their races =================
        // defName, label, body, size, predator, eats plants, eats meat, flies, goes to the water. Read from the player's mods'
        // own defs; size, label and predator are checked against the catalogue below.
        LandAnimal A(string def, string label, string body, float size, bool predator, bool plants, bool meat, bool flies, bool water) =>
            new LandAnimal { defName = def, label = label, body = body, size = size, predator = predator, eatsPlants = plants, eatsMeat = meat, flies = flies, water = water };
        var animals = new Dictionary<string, LandAnimal>();
        void Add(LandAnimal a) => animals[a.defName] = a;
        const string Hooves = "QuadrupedAnimalWithHooves", Paws = "QuadrupedAnimalWithPaws";
        Add(A("Deer", "deer", Hooves, 1.2f, false, true, false, false, false));
        Add(A("Elk", "elk", Hooves, 2.1f, false, true, false, false, false));
        Add(A("Caribou", "caribou", Hooves, 1.0f, false, true, false, false, false));
        Add(A("Moose", "moose", Hooves, 2.5f, false, true, false, false, false));
        Add(A("DevDesigner_AncientDeer", "ancient deer", Hooves, 2.7f, false, true, false, false, false));
        Add(A("VAEWaste_Wastedeer", "wastedeer", "VAEWaste_Wasteffalo_Body", 1.2f, false, true, false, false, false));
        Add(A("AA_Gigantelope", "gigantelope", Hooves, 2f, false, true, false, false, false));
        Add(A("pphhyy_SanguineDeer", "Sanguine Deer", Hooves, 1.2f, true, false, true, false, false));
        Add(A("Muffalo", "muffalo", Hooves, 2.4f, false, true, false, false, false));
        Add(A("Boomalope", "boomalope", "QuadrupedAnimalWithHoovesAndHump", 2f, false, true, false, false, false));
        Add(A("Ibex", "ibex", Hooves, 1f, false, true, false, false, false));
        Add(A("Seal", "seal", "Pinniped", 0.8f, false, false, true, false, true));
        Add(A("SeaLion", "sea lion", "Pinniped", 1.2f, false, false, true, false, true));
        Add(A("Walrus", "walrus", "PinnipedWithTusks", 2f, false, false, true, false, true));
        Add(A("Otter", "otter", Paws, 0.4f, false, true, true, false, true));
        Add(A("SeaOtter", "sea otter", Paws, 0.4f, false, true, true, false, true));
        Add(A("ColossusToad", "colossus toad", Paws, 0.8f, false, true, true, false, true));
        Add(A("StoneCrab", "stone crab", "Crab", 0.3f, false, true, true, false, true));
        Add(A("SeaTurtle", "sea turtle", "TurtleLike", 0.5f, false, true, true, false, true));
        Add(A("Alligator", "alligator", "QuadrupedAnimalWithClawsTailAndJowl", 1.5f, true, false, true, false, true));
        Add(A("Hippo", "hippo", Hooves, 2.8f, false, true, false, false, true));
        Add(A("Crow", "crow", "Bird", 0.15f, false, true, true, true, false));
        Add(A("Goose", "goose", "Bird", 0.6f, false, true, false, true, false));
        Add(A("AEXP_WildGoose", "wild goose", "Bird", 0.3f, false, true, false, false, false));
        Add(A("Sparrow", "sparrow", "Bird", 0.12f, false, true, false, true, false));
        Add(A("Bluebird", "bluebird", "Bird", 0.15f, false, true, false, true, false));
        Add(A("Quail", "quail", "Bird", 0.25f, false, true, false, true, false));
        Add(A("VAERoy_Pheasant", "pheasant", "Bird", 0.3f, false, true, false, false, false));
        Add(A("Duck", "duck", "Bird", 0.3f, false, true, false, true, true));
        Add(A("Heron", "heron", "Bird", 0.6f, false, true, true, true, true));
        Add(A("Swan", "swan", "Bird", 0.6f, false, true, false, true, true));
        Add(A("Emu", "emu", "Bird", 0.6f, false, true, false, false, false));
        Add(A("Cassowary", "cassowary", "Bird", 0.6f, false, true, false, false, false));
        Add(A("Ostrich", "ostrich", "Bird", 1f, false, true, false, false, false));
        Add(A("Vulture", "vulture", "Bird", 0.6f, false, false, true, false, false));
        Add(A("Bear_Grizzly", "grizzly bear", Paws, 2.15f, true, true, true, false, false));
        Add(A("Bear_Polar", "polar bear", Paws, 2.15f, true, true, true, false, false));
        Add(A("AEXP_BlackBear", "black bear", Paws, 1.9f, true, true, true, false, false));
        Add(A("ShortfacedBear", "Short-faced bear", Paws, 4.5f, true, true, true, false, false));
        Add(A("VAEWaste_Toxbear", "toxbear", Paws, 4f, true, true, true, false, false));
        Add(A("GR_Boomabear", "boomabear", "QuadrupedAnimalWithHoovesAndHump", 2.5f, false, true, false, false, false));
        Add(A("GR_Catbear", "catbear", "QuadrupedAnimalWithPawsAndTail", 0.4f, true, false, true, false, false));
        Add(A("TM_SpiritBearR", "spirit bear", Paws, 1f, false, false, true, false, false));
        Add(A("Wolf_Timber", "timber wolf", "QuadrupedAnimalWithPawsAndTail", 0.85f, true, false, true, false, false));

        var roles = new Dictionary<LandRole, (string[] yes, string[] no)>
        {
            [LandRole.Deer] = (new[] { "Deer", "Elk", "Caribou", "Moose", "DevDesigner_AncientDeer", "VAEWaste_Wastedeer", "AA_Gigantelope" },
                new[] { "pphhyy_SanguineDeer", "Muffalo", "Boomalope", "Ibex", "Seal", "Crow", "Bear_Grizzly" }),
            [LandRole.Shore] = (new[] { "Seal", "SeaLion", "Walrus", "Otter", "SeaOtter" },
                new[] { "ColossusToad", "StoneCrab", "SeaTurtle", "Alligator", "Hippo", "Duck", "Heron" }),
            [LandRole.FieldBird] = (new[] { "Crow", "Goose", "AEXP_WildGoose", "Sparrow", "Bluebird", "Quail", "VAERoy_Pheasant" },
                new[] { "Duck", "Heron", "Swan", "Emu", "Cassowary", "Ostrich", "Vulture", "Deer" }),
            [LandRole.Bear] = (new[] { "Bear_Grizzly", "Bear_Polar", "AEXP_BlackBear", "ShortfacedBear", "VAEWaste_Toxbear" },
                new[] { "GR_Boomabear", "GR_Catbear", "TM_SpiritBearR", "Wolf_Timber", "Elk" }),
        };
        foreach (var kv in roles)
        {
            foreach (var d in kv.Value.yes) C(LandRolesMath.Fits(animals[d], kv.Key), $"{d} is a {kv.Key} of the land");
            foreach (var d in kv.Value.no) C(!LandRolesMath.Fits(animals[d], kv.Key), $"{d} is no {kv.Key}");
        }
        C(Enum.GetValues(typeof(LandRole)).Cast<LandRole>().All(r => roles.ContainsKey(r)), "every part is tried");
        C(roles[LandRole.Deer].yes.All(d => !LandRolesMath.Fits(animals[d], LandRole.Bear) && !LandRolesMath.Fits(animals[d], LandRole.Shore))
          && roles[LandRole.Bear].yes.All(d => !LandRolesMath.Fits(animals[d], LandRole.Deer)), "no animal plays two parts");
        C(LandRolesMath.Named(animals["VAEWaste_Wastedeer"], LandRolesMath.DeerWords) && LandRolesMath.Named(animals["AA_Gigantelope"], LandRolesMath.DeerWords)
          && LandRolesMath.Named(animals["VAEWaste_Toxbear"], "bear") && !LandRolesMath.Named(animals["Muffalo"], LandRolesMath.DeerWords),
            "a name's word ending in deer, antelope or bear counts (wastedeer, gigantelope, toxbear)");
        C(LandRolesMath.Fits(animals["DevDesigner_AncientDeer"], LandRole.Deer) && animals["DevDesigner_AncientDeer"].size > PlayHuntMax,
            "the ancient deer may be the rut's, though too big for the hunt (its answer is then greyed out)");

        // ================= Against the player's mods =================
        string cat = Path.Combine(root, "docs", "player-mods");
        var races = new Dictionary<string, string[]>();
        foreach (var line in File.ReadAllLines(Path.Combine(cat, "races.tsv")).Skip(1))
        {
            var f = line.Split('\t');
            if (f.Length > 7 && f[2] == "yes") races[f[0]] = f;
        }
        var kinds = new HashSet<string>();
        foreach (var line in File.ReadAllLines(Path.Combine(cat, "pawnkinds.tsv")).Skip(1))
        {
            var f = line.Split('\t');
            if (f.Length > 2 && f[2] == "yes") kinds.Add(f[0]);
        }
        foreach (var a in animals.Values)
        {
            bool active = races.TryGetValue(a.defName, out var row);
            C(active, $"{a.defName} is an animal of the player's active mods or the game");
            if (!active) continue;
            float size = float.Parse(row[5], System.Globalization.CultureInfo.InvariantCulture);
            C(Math.Abs(size - a.size) < 0.01f && string.Equals(row[3], a.label, StringComparison.Ordinal) && (row[7] == "true") == a.predator,
                $"{a.defName}: its size, name and hunting as the catalogue has them");
            bool meat = row[6].Contains("Carnivore") || row[6].Contains("Omnivore");
            C(meat == a.eatsMeat, $"{a.defName}: what it eats as the catalogue has it");
        }
        var fallbacks = new[]
        {
            LandRolesMath.Fallback(LandRole.Deer, false, false, false), LandRolesMath.Fallback(LandRole.Shore, false, true, false),
            LandRolesMath.Fallback(LandRole.Shore, false, true, true), LandRolesMath.Fallback(LandRole.Shore, false, false, false),
            LandRolesMath.Fallback(LandRole.FieldBird, false, false, false), LandRolesMath.Fallback(LandRole.Bear, true, false, false),
            LandRolesMath.Fallback(LandRole.Bear, false, false, false)
        };
        foreach (var name in fallbacks.SelectMany(x => x).Distinct())
            C(races.ContainsKey(name) && kinds.Contains(name), $"the fallback {name} is a pawn kind of the player's active mods or the game");

        // ================= The names of before, kept as the fallback in their order =================
        C(fallbacks[0].SequenceEqual(new[] { "Elk", "Deer", "Caribou" }), "the rut: elk, deer, caribou, as its hunt had them");
        C(fallbacks[1].SequenceEqual(new[] { "Seal", "SeaLion" }) && fallbacks[2].SequenceEqual(new[] { "SeaLion", "Seal" }) && fallbacks[3].SequenceEqual(new[] { "Otter" })
          && Math.Abs(LandRolesMath.SeaLionFirstChance - 0.35f) < 0.001f, "the seals: at the sea the seal, the sea lion first one time in three; inland the otter");
        C(fallbacks[4].SequenceEqual(new[] { "Crow", "Goose" }), "the crows: crows, else geese");
        C(fallbacks[5].SequenceEqual(new[] { "Bear_Polar", "Bear_Grizzly" }) && fallbacks[6].SequenceEqual(new[] { "Bear_Grizzly", "AEXP_BlackBear" })
          && LandRolesMath.BearsColdBelow == -10f, "the bears: below -10 °C the polar bear and the grizzly, else the grizzly and the black bear");

        // ================= The words matched to the map =================
        C(!LandRolesMath.RutFits(0) && !LandRolesMath.RutFits(1) && LandRolesMath.RutFits(2) && LandRolesMath.RutFits(9), "the rut: two of its deer on the map at least");
        C(LandRolesMath.SnowOnMap(0.3f, 0f, 0f) && !LandRolesMath.SnowOnMap(0.3f, 5f, 0f) && LandRolesMath.SnowOnMap(0f, 5f, 0.05f) && !LandRolesMath.SnowOnMap(0.01f, -5f, 0.01f),
            "snow on the map: falling (not rain at 5 °C), or lying");
        List<bool> Days(params int[] snowy)
        {
            var list = Enumerable.Repeat(false, 14).ToList();
            foreach (int ago in snowy) list[list.Count - 1 - ago] = true;
            return list;
        }
        C(LandRolesMath.FirstSnowNew(Days(0)) && LandRolesMath.FirstSnowNew(Days(1)) && LandRolesMath.FirstSnowNew(Days(0, 1)),
            "the winter's first snow: today or yesterday, after ten days without");
        C(!LandRolesMath.FirstSnowNew(Days(0, 6)) && !LandRolesMath.FirstSnowNew(Days(1, 11)) && !LandRolesMath.FirstSnowNew(Days(2)) && !LandRolesMath.FirstSnowNew(Days()),
            "not a later snow of the winter, nor one three days gone, nor none");
        C(LandRolesMath.FirstSnowNew(Days(0, 13)) && LandRolesMath.FirstSnowNew(new List<bool> { true }) && !LandRolesMath.FirstSnowNew(new List<bool>()),
            "snow more than ten days before doesn't count, and a young record's first snow is new");
        int day = LandRolesMath.DayTicks, now = 50 * day;
        C(LandRolesMath.FirstSnowMayTell(true, true, -1, now, false) && LandRolesMath.FirstSnowMayTell(true, true, now - day - 1, now, false),
            "the first snow's event: never told, or told more than a day ago");
        C(!LandRolesMath.FirstSnowMayTell(true, true, now - day / 2, now, false) && !LandRolesMath.FirstSnowMayTell(true, true, -1, now, true)
          && !LandRolesMath.FirstSnowMayTell(false, true, -1, now, false) && !LandRolesMath.FirstSnowMayTell(true, false, -1, now, false),
            "not within the day of the talk's or the calendar's telling, nor with the calendar's day waiting, nor without snow, nor a later snow");
        C(LandRolesMath.BirdsBack(now, now, 4) && LandRolesMath.BirdsBack(now - 2 * day, now, 1) && !LandRolesMath.BirdsBack(now - 4 * day, now, 4)
          && !LandRolesMath.BirdsBack(now, now, 0) && !LandRolesMath.BirdsBack(-1, now, 4),
            "the birds' event: in the days after the flock came back, with some of it on the map; never without the flock");
        C(LandRolesMath.BirdsBackDays >= 2 && LandRolesMath.BirdsBackDays <= 5 && LandRolesMath.BirdsOnArrival > 0f && LandRolesMath.BirdsOnArrival < 1f,
            "a few days for the draw, and a chance as the flock arrives");

        // ================= The events =================
        string defs = Path.Combine(root, "Defs");
        XElement Def(string file, string name) =>
            XDocument.Load(Path.Combine(defs, file)).Root?.Elements().FirstOrDefault(e => (string)e.Element("defName") == name);
        List<string> Words(XElement e, params string[] names) =>
            e == null ? new List<string>() : e.Descendants().Where(x => names.Contains(x.Name.LocalName)).SelectMany(x => x.Elements("li").Select(li => li.Value).Concat(x.Elements().Any() ? new string[0] : new[] { x.Value })).ToList();
        XElement Setting(XElement e) => e?.Descendants("li").FirstOrDefault(li => (string)li.Attribute("Class") == "ColonyCouncil.HappeningSetting");
        XElement Ext(XElement e) => e?.Descendants("li").FirstOrDefault(li => (string)li.Attribute("Class") == "ColonyCouncil.HappeningExtension");

        var rut = Def("IncidentDefs/Council_Events_Land.xml", "Council_Evt_Rut");
        C((string)Setting(rut)?.Element("wild") == "deer", "the rut asks for a deer of the rut on the land");
        var hunt = rut?.Descendants("li").FirstOrDefault(li => (string)li.Attribute("Class") == "ColonyCouncil.DilemmaEffect_HuntParty");
        C(hunt != null && (string)hunt.Element("eventKind") == "true" && hunt.Element("kinds") == null, "its hunt goes after that deer alone, with no list of other game");
        var rutWords = Words(rut, "titles", "texts", "outcome", "outcomes", "label");
        C(rutWords.Count >= 10 && !rutWords.Any(w => Regex.IsMatch(w, @"\b(stags?|antlers?|caribou|hinds?|bulls?|bellow\w*|roar\w*|ridge)\b", RegexOptions.IgnoreCase)),
            "its words name no stag, caribou or ridge the map may not have");
        C(Words(rut, "texts").All(t => t.Contains("{BEAST}")), "every text names the deer by its kind");
        var birds = Def("IncidentDefs/Council_Events_Land.xml", "Council_Evt_BirdsReturn");
        C((string)Setting(birds)?.Element("wild") == "birdsBack", "the birds come back only with the wild's flock");
        var birdWords = Words(birds, "titles", "texts", "outcome", "outcomes");
        C(!birdWords.Any(w => Regex.IsMatch(w, @"\b(swallows?|cranes?|geese|cuckoos?|larks?|sensors?)\b", RegexOptions.IgnoreCase)), "no bird is named but the land's own");
        var birdTexts = Words(birds, "texts");
        C(birdTexts.Count(t => t.StartsWith("[birdsFly") || t.Contains(",birdsFly]")) >= 2 && birdTexts.Count(t => t.Contains("!birdsFly")) >= 2,
            "texts for the flocks in the air with Quiet Wonders, and for the flock heard on the ground without it");
        C(birdTexts.Where(t => !t.Contains("birdsFly")).All(t => !Regex.IsMatch(t, @"\b(flying|flew|over the (fields|colony))\b", RegexOptions.IgnoreCase))
          && birdTexts.Where(t => t.Contains("!birdsFly")).All(t => t.Contains("heard")),
            "only the Quiet Wonders texts speak of birds in the air; the others say they were heard");
        C(birdTexts.All(t => t.Contains("{BEAST}")), "every text names the birds by their kind");
        var snow = Def("IncidentDefs/Council_Events_Land.xml", "Council_Evt_FirstSnow");
        C(Ext(snow)?.Element("weather")?.Elements("li").Any(li => li.Value == "snow:1/2") == true, "the first snow asks the record for snow today or yesterday");
        C(Setting(snow)?.Element("needs")?.Elements("li").Any(li => li.Value == "firstSnow") == true, "and for snow on the map now, the winter's first, not told within the day");
        var snowWords = Words(snow, "titles", "texts");
        C(!snowWords.Any(w => Regex.IsMatch(w, @"\b(in the night|overnight|deep|generators?|footprints?|snowman|snow forts?)\b", RegexOptions.IgnoreCase)),
            "its words say only that the snow has come");
        var crows = Def("IncidentDefs/Rimfolk_Round4_Events.xml", "Rimfolk_Evt_R4ECrows");
        C(!Words(crows, "titles").Any(t => t.Contains("Crows")), "the crows' titles name the land's birds, not crows");
        var fish = Def("IncidentDefs/Rimfolk_Round2_Events.xml", "Rimfolk_Evt_FishRunning");
        C(Words(fish, "texts").Where(t => t.StartsWith("[bear]")).All(t => t.Contains("{X_label}")), "the fishing run names its bear by kind");
        string thoughts = File.ReadAllText(Path.Combine(defs, "ThoughtDefs", "Council_Thoughts_Events_Land.xml"));
        string Thought(string name) => Regex.Match(thoughts, "<defName>" + name + "</defName>[\\s\\S]*?</ThoughtDef>").Value;
        C(!Regex.IsMatch(Thought("Council_Evt_StalkedTheRut") + Thought("Council_Evt_StagsAtDusk") + Thought("Council_Evt_BirdsBack"), @"\b(stags?|swallows?|ridge)\b"),
            "the moods name no stag, swallow or ridge");

        // ================= The seams =================
        string Code(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        string wild = Code("Nature/WildBook.cs"), mig = Code("Nature/WildMigrations.cs"), setting = Code("Happenings/Workers_Setting.cs");
        C(wild.Contains("public static bool Role(PawnKindDef k, LandRole role)") && wild.Contains("LandRolesMath.Fits(a, role)") && wild.Contains("public static PawnKindDef LandKind(")
          && wild.Contains("LandKinds(map, k => Role(k, role)"), "the land's own kinds by their part, through LandKinds (the biome, the season, the wild's numbers)");
        C(wild.Contains("BiomeAnimals.CoastalCommonality(b, def)") && Code("Animals/BiomeAnimals.cs").Contains("public static float CoastalCommonality("),
            "the coasts' animals count at the sea (Odyssey's coastal list)");
        C(Code("Happenings/Workers_Round3.cs").Contains("WildLife.LandKind(map, LandRole.Shore, sea)") && Code("Happenings/Workers_Round4.cs").Contains("WildLife.LandKind(map, LandRole.FieldBird)")
          && Code("Happenings/Workers_Round2.cs").Contains("WildLife.LandKind(map, LandRole.Bear, false, Suits)"), "the seals, the crows and the bears ask the land first");
        C(Code("Happenings/Workers_Round2.cs").Contains("public static PawnKindDef Kind(Map map) => HappeningWorker_FishRunning.Bear(map);"),
            "the bear's den asks whether the season suits the bear, as the fishing run does");
        C(Code("Happenings/Workers_Round3.cs").Contains("AtSea(ctx.map, HappeningWorker_FishRunning.Ground(ctx.map)) ? \"sea\" : \"fresh\""), "the seals' words by where the fishing ground is");
        C(Code("Happenings/Workers_Round4.cs").Contains("tags.Add(Geese("), "the geese lines for any goose (the wild goose too)");
        C(mig.Contains("b.birdsBackTick = Now;") && mig.Contains("b.birdsBackKind = kind.defName;") && mig.Contains("BirdsEvent(map)") && mig.Contains("CanFireNow(parms)"),
            "the flock's coming back is kept, and may bring the birds' event with it");
        C(wild.Contains("Scribe_Values.Look(ref birdsBackTick, \"birdsBackTick\", -1);") && wild.Contains("Scribe_Values.Look(ref birdsBackKind, \"birdsBackKind\");"), "and saved");
        C(setting.Contains("case \"deer\": return RutKind(map);") && setting.Contains("case \"birdsBack\": return BirdsBackKind(map);") && setting.Contains("case \"firstSnow\": return FirstSnowMayTell(map);"),
            "the setting's animal and the first snow's need");
        C(setting.Contains("ctx.note = kind.defName;") && setting.Contains("ctx.beast = kind.GetLabelPlural();") && setting.Contains("if (s.wild == \"birdsBack\" && QuietWondersFx.On) tags.Add(\"birdsFly\");"),
            "the animal named by its kind's own label, the flight told only with Quiet Wonders");
        string weather = Code("Weather/WeatherBook.cs"), talk = Code("Immersion/WeatherTalk.cs"), cal = Code("Calendar/ColonyCalendar.cs"), keeping = Code("Calendar/CalendarKeeping.cs");
        C(weather.Contains("Scribe_Values.Look(ref firstSnowTold, \"firstSnowTold\", -1);") && talk.Contains("WeatherBook.FirstSnowTold(map, now);")
          && cal.Contains("WeatherBook.FirstSnowTold(map, now);") && keeping.Contains("if (d.kind == CalendarKind.FirstSnow) WeatherBook.FirstSnowTold(map, Find.TickManager.TicksGame);"),
            "the talk's and the calendar's telling of the first snow is kept");
        C(cal.Contains("public bool SnowDayDue(int now, int year)"), "the calendar says when its first-snow day is waiting");
        string hunts = Code("PlayOut/PlayOutGroupEffects.cs"), carry = Code("PlayOut/PlayCarry.cs");
        C(hunts.Contains("public bool eventKind;") && hunts.Contains("out var turning, eventKind)") && hunts.Contains("public override string Unavailable(DilemmaContext ctx)")
          && carry.Contains("bool only = false)") && carry.Contains("(!only || Wanted(a))"), "the hunt of the event's own kind, nothing else, greyed out while none can be hunted");
        var keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_PlayOut.xml"));
        C(keyed.Contains("<CC_Play_Why_NoGameOfKind>") && keyed.Contains("<CC_Play_Why_TheGame>"), "its reason in words");
        return n;
    }

    /// <summary>The hunt's biggest game (PlayHunt.MaxGameSize, PlayOut/PlayCarry.cs).</summary>
    private const float PlayHuntMax = 2.5f;
}
