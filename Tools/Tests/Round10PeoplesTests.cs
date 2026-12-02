using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// The content round 10's part for the peoples and the region (docs/content-round-10-peoples.md, prefix R10P): ten peoples' events, one
/// each for the ten peoples with the fewest; the hamlet's harvest by its land; three new fortunes of the region; two new feast contests.
/// The pure rules (Peoples/Round10/R10PMath.cs), the defs and words, the frames they sit in, the player's active mods they draw on, and
/// what the round keeps to: every answer on the map with a real effect, the colony's people never taken drafted, in a break, down or on
/// the player's order, each event in its people's own age, plain words where the plain rule holds, no hurt, Quiet Wonders first.
/// </summary>
public static class Round10PeoplesTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the content round 10, the peoples and the region: " + what);
        }
        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string peoplesCode = Code(Path.Combine("Peoples", "Round10", "R10PPeoples.cs"));
        string regionCode = Code(Path.Combine("World", "Region", "R10PRegion.cs"));
        string feastCode = Code(Path.Combine("Diplomacy", "R10PFeasts.cs"));
        string keyedText = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round10_Peoples.xml"));
        var keyed = XDocument.Parse(keyedText).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        bool OneSentence(string s)
        {
            string t = Regex.Replace(s ?? "", @"^\[[^\]]*\]\s*", "").Trim();
            return t.Length > 0 && Regex.Matches(t, @"[.?](\s|$)").Count == 1 && !t.Contains('!') && !t.Contains('—');
        }

        // The player's active mods (docs/player-mods): what may be named by name.
        var active = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            r.ReadLine();
            string? line;
            while ((line = r.ReadLine()) != null)
            {
                var cols = line.Split('\t');
                if (cols.Length >= 4 && cols[3] == "yes") active.Add(cols[0] + ":" + cols[1]);
            }
        }
        bool ActiveThing(string name) => active.Contains("ThingDef:" + name);

        // ================= The pure rules =================

        C(R10PMath.Callings.Length == 10 && R10PMath.Callings.Distinct().Count() == 10 && R10PMath.Callings.All(c => PeoplesMath.Callings.Contains(c)),
            "ten peoples, each one of Rimfolk's callings, none twice");
        C(R10PMath.Fee(60, 110, 0f) == 60 && R10PMath.Fee(60, 110, 0.999f) == 110 && R10PMath.Fee(60, 110, float.NaN) == 60 && R10PMath.Fee(60, 110, 2f) == 110
          && R10PMath.Fee(60, 110, 0.5f) % 10 == 0, "a price in tens within its range, the low end for a bad roll");
        C(R10PMath.AxlePart(0) == "WoodLog" && R10PMath.AxlePart(1) == "WoodLog" && R10PMath.AxlePart(2) == "Steel" && R10PMath.AxlePart(3) == "Steel"
          && R10PMath.AxleCount(1) == 25 && R10PMath.AxleCount(3) == 20, "a cart's axle in wood, a truck's part in steel, by the league's age");
        C(R10PMath.HerbsFor(0) == "MedicineHerbal" && R10PMath.HerbsFor(3) == "MedicineIndustrial", "herbs, then the medicine of their age");
        C(R10PMath.Dirty(-0.5f) && !R10PMath.Dirty(0f) && !R10PMath.Dirty(float.NaN), "a ward is dirty below the order's mark");
        C(R10PMath.Storm(0.5f, 0f) && R10PMath.Storm(0f, 0.6f) && !R10PMath.Storm(0.1f, 0.1f) && !R10PMath.Storm(float.NaN, 1f), "a storm: rain or snow enough to fill a vial");
        C(R10PMath.Worn(50, 100) && !R10PMath.Worn(90, 100) && !R10PMath.Worn(100, 100) && !R10PMath.Worn(5, 0), "a building badly kept below four fifths of its hit points");
        C(R10PMath.Strained(10, false) && !R10PMath.Strained(10, true) && !R10PMath.Strained(40, false), "a people at peace the colony isn't on good terms with");
        C(R10PMath.LetterGoodwill > R10PMath.SackGoodwill && R10PMath.SackGoodwill > 0, "a message at once does more than a letter in the sack");
        C(R10PMath.Rations(66f, 24f) == 4 && R10PMath.Rations(66f, 1.4f) == 64 && R10PMath.Rations(66f, 0f) == 1 && R10PMath.RationsOver > 1f,
            "the Fleet's rations for the food at a third over its worth");
        foreach (int age in new[] { 0, 1, 2, 3 })
            C(R10PMath.RationsFor(age).All(nm => ActiveThing(nm)) && R10PMath.RationsFor(age).Last() == "Pemmican", $"the Fleet's rations of age {age} are things of the player's mods, the game's pemmican last");

        // The hamlet's harvest by its land.
        C(R10PMath.LandOf(-5f, 400f) == HarvestLand.Cold && R10PMath.LandOf(28f, 200f) == HarvestLand.Dry && R10PMath.LandOf(26f, 2200f) == HarvestLand.Wet
          && R10PMath.LandOf(14f, 900f) == HarvestLand.Temperate && R10PMath.LandOf(float.NaN, 1f) == HarvestLand.Temperate, "the land by its warmth and rain");
        foreach (HarvestLand land in Enum.GetValues(typeof(HarvestLand)))
        {
            var crops = R10PMath.Crops(land);
            C(crops.Length >= 6 && crops.Distinct().Count() == crops.Length, $"{land}: a crop list of the land's own");
            C(crops.All(ActiveThing), $"{land}: every crop is a thing of the player's active mods or the game");
            C(new[] { "RawPotatoes", "RawCorn", "RawRice" }.Contains(R10PMath.Fallback(land)) && active.Contains("ThingDef:" + R10PMath.Fallback(land)),
                $"{land}: the game's own crop last, the one always there");
        }
        C(R10PMath.Crops(HarvestLand.Cold).Contains("VCE_RawBeets") && R10PMath.Crops(HarvestLand.Dry).Contains("VEE_RawDates") && R10PMath.Crops(HarvestLand.Wet).Contains("VCE_RawTaro")
          && R10PMath.Crops(HarvestLand.Temperate).Contains("VFEM2_RawGrapes"), "the mods' crops of each land: beets in the cold, dates in the dry, taro in the wet, grapes in between");
        C(R10PMath.CropIndex(0, 5, 1) == -1 && R10PMath.CropIndex(7, 5, 5501) == R10PMath.CropIndex(7, 5, 5501) && R10PMath.CropIndex(7, 5, 5501) != R10PMath.CropIndex(7, 5, 5502)
          && Enumerable.Range(0, 50).All(y => R10PMath.CropIndex(7, 123, y) is int i && i >= 0 && i < 7) && R10PMath.CropIndex(3, -40, 5500) >= 0,
            "the same crop all year, turning round the land's crops from year to year");
        string hamletLife = Code(Path.Combine("World", "Region", "HamletLife.cs"));
        C(hamletLife.Contains("R10PRegion.HarvestCrop(t, GenLocalDate.Year(home))") && hamletLife.Contains("\"RawPotatoes\", \"RawCorn\", \"RawRice\""),
            "the hamlet's carter brings its land's crop, the game's old three as the last fallback");
        C(regionCode.Contains("d.plant.harvestedThingDef == crop && d.plant.Sowable") && regionCode.Contains("GetNamedSilentFail"),
            "a crop only when a plant the colony could sow yields it, read softly by name");

        // The three fortunes.
        C(R10PMath.Fortunes.Length == 3 && R10PMath.SeamMetal(3) == "Plasteel" && R10PMath.SeamMetal(1) == "Steel" && R10PMath.CheapShare < 1f,
            "three fortunes; the seam's steel, plasteel for a spacer people, sold under its worth");
        C(RegionPricesMath.Goods(R10PMath.Wolves, out bool wDear) == RegionGoods.Textiles && wDear
          && RegionPricesMath.Goods(R10PMath.Clip, out bool cDear) == RegionGoods.Textiles && !cDear
          && RegionPricesMath.Goods(R10PMath.Seam, out bool sDear) == RegionGoods.Steel && !sDear
          && R10PMath.Fortunes.All(f => RegionPricesMath.Events.Contains(f)), "their prices: wool and leather dear with the wolves, cheap after the clip, steel cheap from the seam");
        C(HamletMath.RegionNeed(R10PMath.Wolves) == HamletNeed.Food && HamletMath.RegionEvents.Contains(R10PMath.Wolves)
          && keyed.TryGetValue("CC_Hamlet_Region_" + R10PMath.Wolves, out var hl) && hl.Contains("{HAMLET}") && hl.Contains("{WHERE}"),
            "the wolves reach the hamlet: a need for food and the letter's line");
        var world = XDocument.Load(Path.Combine(root, "Defs", "WorldSituationDefs", "Rimfolk_Round10_Region.xml")).Root!.Elements("ColonyCouncil.WorldSituationDef").ToList();
        C(world.Count == 3 && world.Select(w => (string?)w.Element("defName")).OrderBy(x => x).SequenceEqual(R10PMath.Fortunes.OrderBy(x => x)), "the three are world events of the mod's");
        foreach (var w in world)
        {
            string dn = (string)w.Element("defName")!;
            float pr = float.Parse((string?)w.Element("prosperity") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            C(dn == R10PMath.Wolves ? pr < 0 && (string?)w.Element("bad") == "true" : pr > 0, $"{dn} moves its towns' fortunes the way its words say");
            string cls = ((string?)w.Element("workerClass") ?? "").Split('.').Last();
            C(regionCode.Contains("class " + cls + " : SituationWorker_Variety"), $"{dn}'s worker is the variety's, with its people's age's tags");
            var names = w.Element("names")!.Elements("li").Select(e => e.Value).ToList();
            C(new[] { "theirTribal", "theirMedieval", "theirIndustrial", "theirSpacer" }.All(t => names.Any(x => x.StartsWith("[" + t + "]"))), $"{dn} is named in every age of its people");
            var texts = w.Element("texts")!.Elements("li").Select(e => e.Value).ToList();
            C(new[] { "theirTribal", "theirMedieval", "theirIndustrial", "theirSpacer" }.All(t => texts.Any(x => x.StartsWith("[" + t + "]"))), $"{dn} is told in every age of its people");
            var beats = w.Element("beats")!.Elements("li").ToList();
            C(beats.Count == 2 && beats.All(b => b.Element("effects")?.Elements("li").Any(e => ((string?)e.Attribute("Class") ?? "").EndsWith("VisitEffect_AtGate")) ?? false),
                $"{dn}: two beats, each with its people at the gate");
            foreach (var b in beats)
            {
                var opts = b.Element("options")!.Elements("li").ToList();
                C(opts.Count == 2 && opts[0].Element("effects")!.Elements("li").Any() && opts[1].Element("effects") == null && (string?)b.Element("defaultOption") == "1",
                    $"{dn}:{(string?)b.Element("key")}: an answer with its effects, and no, the default");
            }
        }
        C(regionCode.Contains("BiomeAnimals.Of(biome)") && regionCode.Contains("CompProperties_Shearable") && regionCode.Contains("leatherDef"),
            "their goods from the land's own beasts, a mod's too: the predator's leather, the flock's wool");

        // ================= The ten peoples' events =================

        var events = XDocument.Load(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round10_Peoples.xml")).Root!.Elements("IncidentDef").ToList();
        C(events.Count == 10, "ten events");
        var callings = new List<string>();
        var onMap = new[] { "CarryOut", "Visit", "Lesson", "VetRounds", "Vigil", "Gathering", "WorkParty", "Spawn", "Paid" };
        foreach (var e in events)
        {
            string dn = (string)e.Element("defName")!;
            var ext = e.Element("modExtensions")!.Elements("li").First();
            string calling = ext.Element("callings")!.Elements("li").Single().Value;
            callings.Add(calling);
            string cls = ((string?)e.Element("workerClass") ?? "").Split('.').Last();
            var body = Regex.Match(peoplesCode, @"class " + cls + @" : HappeningWorker_R10P[\s\S]*?(?=\n    // =====|\n}\s*$)").Value;
            C(body.Length > 0, $"{dn}: its worker is the round's");
            C(Regex.IsMatch(body, @"Calling => PeoplesMath\.\w+;") && body.Contains("PeoplesMath." + char.ToUpper(calling[0]) + calling.Substring(1)), $"{dn}: its worker's people is the def's ({calling})");
            var kind = Regex.Match(body, "VisitorKind => \"(\\w+)\"").Groups[1].Value;
            C(kind.Length > 0 && Directory.GetFiles(Path.Combine(root, "Defs", "PeopleDefs"), "*.xml").Any(f => File.ReadAllText(f).Contains("<defName>" + kind + "</defName>")),
                $"{dn}: its visitor is a kind of their people's ({kind})");
            var texts = ext.Element("texts")!.Elements("li").Select(x => x.Value).ToList();
            C(texts.Count >= 4 && texts.All(t => Regex.IsMatch(t, @"^\[[^\]]*age[0-3]")), $"{dn}: every text in their people's own age");
            foreach (int a in new[] { 0, 1, 2, 3 })
                C(texts.Any(t => Regex.Match(t, @"^\[([^\]]*)\]").Groups[1].Value.Split(',').Any(g => g.Split('|').Contains("age" + a))), $"{dn}: told in age {a}");
            C(texts.All(t => !t.Contains('—') && !t.Contains('!')), $"{dn}: no em dash or exclamation mark");
            var opts = ext.Element("options")!.Elements("li").ToList();
            C(opts.Count == 3 && (string?)ext.Element("defaultOption") == "2", $"{dn}: three answers, the last the default");
            var last = opts[2].Element("effects")!.Elements("li").Select(x => ((string?)x.Attribute("Class") ?? "").Split('.').Last()).ToList();
            C(last.All(c => c == "DilemmaEffect_SendAway"), $"{dn}: the last sends them on");
            for (int i = 0; i < 2; i++)
            {
                var fx = opts[i].Element("effects")!.Elements("li").Select(x => ((string?)x.Attribute("Class") ?? "").Split('.').Last().Replace("DilemmaEffect_", "")).ToList();
                C(fx.Any(onMap.Contains), $"{dn}, answer {i + 1}: plays out on the map");
                C(!fx.Any(f => f.Contains("Harm") || f == "Fight" || f == "Hediff"), $"{dn}, answer {i + 1}: nobody hurt");
                var learn = opts[i].Element("effects")!.Elements("li").Where(x => ((string?)x.Attribute("Class") ?? "").EndsWith("Visit")).ToList();
                // An answer that sends someone for their skill trains it.
                if (learn.Any(v => (string?)v.Element("work") != null || (string?)v.Element("sit") == "true"))
                    C(fx.Contains("Learn") || fx.Contains("Lesson"), $"{dn}, answer {i + 1}: the one sent for their skill learns by it");
            }
            var lines = ext.Element("lines")!.Elements("li").Select(x => x.Value).ToList();
            C(lines.Count >= 3 && lines.All(OneSentence), $"{dn}: the visitor's lines, one sentence each");
            var tags = lines.Select(l => Regex.Match(l, @"^\[(\w+)\]").Groups[1].Value).Distinct().ToList();
            C(tags.All(t => body.Contains("\"" + t + "\"")), $"{dn}: every line's moment is one the worker says it at");
            var said = Regex.Matches(Regex.Match(body, @"Word\(int option\) => ([^;]+);").Groups[1].Value, "\"(\\w+)\"").Select(m => m.Groups[1].Value).ToList();
            C(said.Count == 3 && said.All(tags.Contains), $"{dn}: every moment the worker says has a line");
        }
        C(callings.OrderBy(c => c).SequenceEqual(R10PMath.Callings.OrderBy(c => c)), "one event for each of the ten peoples");
        C(peoplesCode.Contains("!PeoplesReview.Held(p)") && peoplesCode.Contains("PeoplesD.Able(map)"), "whom an event asks for: never drafted, in a break, down or on the player's order");
        C(peoplesCode.Contains("PeopleEvents.AgeTags(tags, ctx.faction)"), "each told in their people's own age");
        C(!peoplesCode.Contains(".GetNamed(") && !Regex.IsMatch(peoplesCode, @"\bHarm\.") && !peoplesCode.Contains("TakeDamage"), "defs read softly, nobody hurt");
        C(Regex.Matches(peoplesCode, @"class HappeningWorker_R10P\w+ : HappeningWorker_R10P").Count == 10, "ten workers on the round's one base");

        // ================= The feasts' two new contests =================

        C(Enum.GetNames(typeof(ContestKind)).Contains("Felling") && Enum.GetNames(typeof(ContestKind)).Contains("Shearing")
          && Enum.GetNames(typeof(ContestKind)).TakeWhile(x => x != "Felling").Count() == 6, "the felling and the shearing come after the older six, so a save's list keeps its order");
        C(FeastMath.MaxTicks(ContestKind.Felling) > R10PMath.FellTicks && FeastMath.MaxTicks(ContestKind.Shearing) > R10PMath.ShearTicks
          && FeastMath.Outdoor(ContestKind.Felling) && !FeastMath.Outdoor(ContestKind.Shearing), "each ends within its hours; the felling out of doors, the shearing wherever the beasts are");
        C(R10PMath.Winner(new[] { 2, 3, 3 }, new[] { 10, 50, 40 }) == 2 && R10PMath.Winner(new[] { 0, 0 }, new[] { -1, -1 }) == -1 && R10PMath.Winner(new[] { 1, 0 }, null) == 0
          && R10PMath.Winner(new[] { 2, 2 }, new[] { 30, 20 }) == 1, "the most done wins, the first to finish one of equal counts");
        C(R10PMath.TreesFor(4) == 5 && R10PMath.TreesFor(0) == 0 && R10PMath.MaxFellers % 2 == 0 && R10PMath.MaxShearers % 2 == 0 && R10PMath.MinBeasts >= 2,
            "a tree each and one more; even sides");
        foreach (var k in new[] { "Felling", "Shearing" })
            foreach (var pre in new[] { "CC_Feast_Contest_", "CC_Feast_ContestThe_", "CC_Feast_Dlg_Contest_", "CC_Feast_Dlg_ContestTip_", "CC_Feast_Msg_Begins_", "CC_Feast_Result_", "CC_Feast_Result_None_", "CC_Renown_KnownAs_Contest_" })
                C(keyed.ContainsKey(pre + k), $"{pre}{k} has its words");
        string contests = Code(Path.Combine("Diplomacy", "FeastContests.cs"));
        foreach (var k in new[] { "CC_Feast_CWhy_Fellers", "CC_Feast_CWhy_Trees", "CC_Feast_CWhy_Shearers", "CC_Feast_CWhy_Beasts" })
            C(keyed.ContainsKey(k) && (feastCode.Contains(k) || contests.Contains(k)), $"{k} is said when it can't be held");
        C(contests.Contains("R10PFeasts.CanFell(p, ours)") && contests.Contains("R10PFeasts.CanShear(p, ours)") && contests.Contains("R10PFeasts.Start(p.id, k, r.map, Ours(k, r.map), Theirs(p, k, r.map), r.entrants, out r.spot)")
          && Regex.Matches(contests, @"R10PStep\(p, r, (true|false)\)").Count == 2 && contests.Contains("R10PFeasts.Stop(r.plan)") && contests.Contains("return R10PFeasts.WhyNot(k, home);"),
            "both sit in the feast's contests: who, why not, the start, the look, the end and letting go");
        C(feastCode.Contains("PeoplesReview.Held(x)") && feastCode.Contains("PlayOuts.Interruptible(x)") && feastCode.Contains("x.Drafted"),
            "never one of the colony's drafted, in a break, down or on the player's order");
        C(feastCode.Contains("JobDefOf.CutPlant") && feastCode.Contains("JobDefOf.Shear") && feastCode.Contains("JobDefOf.Milk") && feastCode.Contains("DilemmaEffect_Felled.Fellable(t, map)"),
            "the game's own cutting, shearing and milking, on ordinary timber nobody has marked");
        C(feastCode.Contains("Belief.NoTreeCutting") && feastCode.Contains("Belief.NoAnimalProducts"), "never one whose faith forbids it");
        C(Regex.IsMatch(feastCode, @"if \(!QWSweep\.Felled\(map, at, t as Plant\)\) FleckMaker\.ThrowDustPuff"), "Quiet Wonders where a tree comes down, the game's dust without it");
        C(feastCode.Contains("log.SetForbidden(false, false)"), "the logs a guest cut are the colony's");
        C(!Regex.IsMatch(feastCode, @"\bHarm\.") && !feastCode.Contains("TakeDamage"), "nobody hurt by the round's own doing");
        var pool = XDocument.Load(Path.Combine(root, "Defs", "FlavorPoolDefs", "Rimfolk_Round10_Feasts_Lines.xml")).Root!.Descendants("li").Select(e => e.Value).ToList();
        foreach (var m in new[] { "feastfellwin", "feastshearwin" })
        {
            C(feastCode.Contains("\"" + m + "\""), $"the winner's word {m} is said");
            C(pool.Count(l => l.StartsWith("[" + m + "]") || l.StartsWith("[" + m + ",")) >= 3, $"{m} has lines");
        }
        C(pool.All(OneSentence) && pool.All(l => Regex.Replace(l, @"^\[[^\]]*\]\s*", "").Length <= 90), "the winners' lines short, one sentence each");

        // ================= The words =================

        C(!keyedText.Contains('—') && !Regex.IsMatch(keyedText, @">[^<]*!\s*<"), "no em dashes or exclamation marks in the words");
        string region = File.ReadAllText(Path.Combine(root, "Defs", "WorldSituationDefs", "Rimfolk_Round10_Region.xml"));
        string peoples = File.ReadAllText(Path.Combine(root, "Defs", "IncidentDefs", "Rimfolk_Round10_Peoples.xml"));
        C(!region.Contains('—') && !peoples.Contains('—') && !Regex.IsMatch(region + peoples, @">[^<]*!\s*<"), "no em dashes or exclamation marks in the defs");
        C(!Regex.IsMatch(region + peoples + keyedText, @"\b(god|gods|goddess)\b", RegexOptions.IgnoreCase), "no god named or meant");
        C(!Regex.IsMatch(region + peoples, @"\b(\d+ (days?|hours?) (left|remaining)|until it ends)\b"), "no countdowns");
        return n;
    }
}
