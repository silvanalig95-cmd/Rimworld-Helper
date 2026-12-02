using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Content round 11, the world part (docs/content-round-11-world.md; the player, 2 December 2026: "do another large content
/// expansion &amp; review &amp; improvement"): six world events, five camps, four missions and four encounters, in the frames
/// there are, no decree and no happening of the gods. The rules of where and when each comes (R11WMath), each item's defs and
/// its frame's wiring, a real effect on every answer but the plain refusal (goods, silver, a beast, a skill, goodwill, the
/// region's fortunes and prices), every age's form, plain words where the rule asks for them, no countdown, no god named, the
/// player's mods' defs by name from the catalogue's active rows, Quiet Wonders first with the game's own after, nothing saved.
/// </summary>
public static class Round11WorldTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root)!;
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "content round 11, the world: " + what);
        }

        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", rel));
        XElement Defs(string rel) => XDocument.Load(Path.Combine(root, "Defs", rel)).Root!;
        string Name(XElement e) => (string)e.Element("defName") ?? "";
        string Cls(XElement e) => ((string)e.Attribute("Class") ?? "").Replace("ColonyCouncil.", "");
        bool Plain(string s) => !s.Contains("—") && !s.Contains("!");
        bool NoCountdown(string t) => !Regex.IsMatch(t, @"\{DAYS\}|\b(in|within) \d+ (days|hours)\b|\bdays? (left|more)\b");
        bool NoGod(string t) => !Regex.IsMatch(t, @"\{GOD\}|\bgods?\b", RegexOptions.IgnoreCase);

        // ================= The rules (R11WMath) =================

        C(R11WMath.HerbYearFits(10f, 800f) && !R11WMath.HerbYearFits(1f, 800f) && !R11WMath.HerbYearFits(10f, 400f) && !R11WMath.HerbYearFits(float.NaN, 800f),
            "the herb year: land warm and wet enough for herbs");
        C(R11WMath.LambingFits(-5f) && !R11WMath.LambingFits(-7f) && !R11WMath.LambingFits(float.NaN), "the lambing: anywhere a flock can winter");
        C(R11WMath.GrassFireFits(true, true, 0f, 3000f) && R11WMath.GrassFireFits(false, false, 12f, 600f) && !R11WMath.GrassFireFits(false, true, 12f, 600f)
          && !R11WMath.GrassFireFits(false, false, 5f, 600f) && !R11WMath.GrassFireFits(false, false, 12f, 1500f) && !R11WMath.GrassFireFits(false, false, 12f, 200f),
            "the grass fire: grassland, or open land warm and dry enough to burn");
        C(R11WMath.FeverFits(true, 5f, 300f) && R11WMath.FeverFits(false, 24f, 1500f) && !R11WMath.FeverFits(false, 18f, 1500f) && !R11WMath.FeverFits(false, 24f, 900f),
            "the fever season: jungle, or hot wet land");
        C(R11WMath.LowWaterFits(1) && !R11WMath.LowWaterFits(0) && R11WMath.LowWaterTiles >= 10f, "the low water: a friendly town on the water in reach");
        C(R11WMath.ClearingFits(true, 0) && R11WMath.ClearingFits(false, R11WMath.ClearingTrees) && !R11WMath.ClearingFits(false, R11WMath.ClearingTrees - 1),
            "the great clearing: wooded land, or woods enough near the colony");
        C(R11WMath.YoungPrice(200f, 2) == 180 && R11WMath.YoungPrice(0f, 2) == 10 && R11WMath.YoungPrice(float.NaN, 2) == 10 && R11WMath.YoungShare < 1f,
            "a young beast is cheaper than a grown one, the price in tens, never nothing");
        C(R11WMath.Price(0.6f, 60, 1.5f) == 50 && R11WMath.Price(15f, 6, 1.5f) == 140 && R11WMath.CheapShare < 1f && R11WMath.DearShare > 1f,
            "the goods of a good year sold under their worth, the colony's sold into a shortage over it");
        C(R11WMath.MowersFit(true, false, 0f, 0f, R11WMath.MowersGrass) && R11WMath.MowersFit(false, false, 10f, 900f, 500) && !R11WMath.MowersFit(true, false, 10f, 900f, 50)
          && !R11WMath.MowersFit(false, true, 10f, 900f, 500), "the mowers: open grassy land, wild grass enough");
        C(R11WMath.BoatmenFit(true, true, 5f) && !R11WMath.BoatmenFit(false, true, 5f) && !R11WMath.BoatmenFit(true, false, 5f) && !R11WMath.BoatmenFit(true, true, -2f),
            "the boatmen: a river, a lake or a coast, water to tie up at, above freezing");
        C(R11WMath.HoneyFit(true, 15f, true, 0) && R11WMath.HoneyFit(true, 15f, false, R11WMath.HoneyTrees) && !R11WMath.HoneyFit(false, 15f, true, 99)
          && !R11WMath.HoneyFit(true, 5f, true, 99), "the honey-hunters: honey in the game, warm woods");
        C(R11WMath.BerryFit(8f, R11WMath.BerryBushes) && !R11WMath.BerryFit(20f, 99) && !R11WMath.BerryFit(8f, R11WMath.BerryBushes - 1), "the berry-pickers: cooler land, wild bushes enough");
        C(R11WMath.CharcoalFit(true, 0, 0f) && R11WMath.CharcoalFit(false, R11WMath.CharcoalTrees, 5f) && !R11WMath.CharcoalFit(true, 99, -15f) && !R11WMath.CharcoalFit(false, 10, 5f),
            "the charcoal-burners: woods, land not frozen most of the year");
        C(R11WMath.ClampPay > 1f && R11WMath.ClampLogs > 0 && R11WMath.MowPerHour >= 1 && R11WMath.MowPerHour <= 5, "the burners pay over the wood's worth; the mowers cut a few plants an hour");

        // ================= The world events (R11W-W1 to R11W-W6) =================

        var world = Defs("WorldSituationDefs/Rimfolk_Round11_World.xml").Elements("ColonyCouncil.WorldSituationDef").ToList();
        var names = new[] { "Rimfolk_WS_R11W_HerbYear", "Rimfolk_WS_R11W_Lambing", "Rimfolk_WS_R11W_GrassFire", "Rimfolk_WS_R11W_Fever", "Rimfolk_WS_R11W_LowWater", "Rimfolk_WS_R11W_Clearing" };
        C(world.Count == 6 && world.Select(Name).SequenceEqual(names), "six world events");
        string world11 = Src("World/Variety/WorldRound11.cs");
        foreach (var w in world)
        {
            string worker = ((string)w.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(worker.StartsWith("SituationWorker_R11W") && world11.Contains("class " + worker + " : SituationWorker_Variety"), Name(w) + ": its own worker on the frame's variety");
            var texts = w.Element("texts").Elements("li").Select(l => l.Value).ToList();
            C(new[] { "[theirTribal]", "[theirMedieval]", "[theirIndustrial]", "[theirSpacer]" }.All(t => texts.Any(x => x.StartsWith(t))), Name(w) + ": every age of its people");
            C(w.Element("names").Elements("li").Count() == 4, Name(w) + ": a name in every age");
            C((string)w.Element("faction")?.Element("friendly") == "true" && w.Element("seasons")?.Elements("li").Any() == true, Name(w) + ": a friendly people's, in its seasons");
            var beats = w.Element("beats").Elements("li").ToList();
            C(beats.Count == 2, Name(w) + ": two beats");
            foreach (var b in beats)
            {
                var options = b.Element("options").Elements("li").ToList();
                C(options.Count >= 2 && options.Count <= 3, Name(w) + "/" + (string)b.Element("key") + ": two or three answers");
                C(options.Take(options.Count - 1).All(o => o.Element("effects")?.Elements("li").Any(e => Cls(e) != "WorldEffect_Goodwill") == true),
                    Name(w) + "/" + (string)b.Element("key") + ": every answer but the last does more than goodwill");
                C(options.Last().Element("effects") == null && (string)b.Element("defaultOption") == (options.Count - 1).ToString(),
                    Name(w) + "/" + (string)b.Element("key") + ": the last answer is the plain refusal, and the default");
                C(b.Element("effects")?.Elements("li").Any(e => Cls(e) == "VisitEffect_AtGate") == true, Name(w) + "/" + (string)b.Element("key") + ": someone of theirs at the gate");
            }
            C(w.Element("endings").Elements("li").Count() == 2, Name(w) + ": two endings");
            var all = w.Descendants().Where(d => !d.HasElements && d.Name.LocalName != "defName" && d.Name.LocalName != "workerClass").Select(d => d.Value).ToList();
            C(all.All(Plain) && all.All(NoCountdown) && all.All(NoGod), Name(w) + ": no em dash or exclamation, no countdown, no god");
        }
        // The region: each moves its people's fortunes; two good years cheapen, two hard ones make dear.
        C(world.All(w => float.Parse((string)w.Element("prosperity"), System.Globalization.CultureInfo.InvariantCulture) != 0f), "each moves its people's fortunes");
        C(RegionPricesMath.Goods("Rimfolk_WS_R11W_HerbYear", out bool d1) == RegionGoods.Medicine && !d1 && RegionPricesMath.Goods("Rimfolk_WS_R11W_Clearing", out bool d2) == RegionGoods.Wood && !d2
          && RegionPricesMath.Goods("Rimfolk_WS_R11W_GrassFire", out bool d3) == RegionGoods.Food && d3 && RegionPricesMath.Goods("Rimfolk_WS_R11W_Fever", out bool d4) == RegionGoods.Medicine && d4,
            "the herb year and the clearing make medicine and wood cheap, the fire and the fever food and medicine dear");
        var fever = world.Single(w => Name(w) == "Rimfolk_WS_R11W_Fever");
        C((string)fever.Element("kind") == "sickness" && (string)fever.Element("bad") == "true", "the fever is a sickness: a town with it carries the far errand's own risk of bringing it home");
        C(world11.Contains("s.Set(water)") && world11.Contains("R11WMath.LowWaterTiles") && world11.Contains("\"river\"") && world11.Contains("\"coast\""),
            "the low water picks a town on its own water, and says which");
        C(world11.Contains("ActiveLanguageWorker") && world11.Contains("fixedBiologicalAge") && world11.Contains("Faction.OfPlayer"), "the young beasts are young, the colony's, and named as many");
        C(world11.Contains("if (!QWSweep.Kick(map, cell, 0.6f)) FleckMaker.ThrowDustPuff(cell, map, 0.6f);"), "Quiet Wonders' dust where the young beasts are let down, the game's after");
        // Fixed on the way: what a far errand's days come to reads the goods its beat named ({THING}) from the event, so the
        // goods come home (the year of game's meat, the pressing's drink, the frost fair's goods, the whale's share, and the round's).
        string errands = Src("World/FarErrands.cs");
        C(errands.Contains("if (ctx.thing != null) s.ctx.thing = ctx.thing;") && errands.IndexOf("if (ctx.thing != null) s.ctx.thing = ctx.thing;") < errands.IndexOf("SeasonAway.Send(FarErrandMath.Key"),
            "a far errand keeps its beat's goods on the event before it sets out, so the homecoming brings them");
        C(errands.Contains("var ctx = s != null ? s.ctx.Copy()"), "the homecoming's context is the event's own");
        string audit = File.ReadAllText(Path.Combine(root, "Tools", "world_impact_audit.py"));
        C(new[] { "WorldEffect_R11WYoung", "DilemmaEffect_R11WCampPays", "DilemmaEffect_R11WCargo", "DilemmaEffect_R11WHoneyShare" }.All(e => audit.Contains("\"" + e + "\"")),
            "the world audit reads the round's own effects");

        // ================= The camps (R11W-K1 to R11W-K5) =================

        var camps = Defs("CampDefs/Rimfolk_Round11_Camps_World.xml").Elements("ColonyCouncil.CampKindDef").ToList();
        var kinds = new[] { "Rimfolk_Camp_R11W_Mowers", "Rimfolk_Camp_R11W_Boatmen", "Rimfolk_Camp_R11W_HoneyHunters", "Rimfolk_Camp_R11W_BerryPickers", "Rimfolk_Camp_R11W_Charcoal" };
        C(camps.Count == 5 && camps.Select(Name).SequenceEqual(kinds) && kinds.All(k => Src("Camps/CampRound11World.cs").Contains("\"" + k + "\"")), "five camps, their kinds as the code names them");
        string camps11 = Src("Camps/CampRound11World.cs");
        string facts = Src("Text/Facts/FactsMath.cs");
        foreach (var c in camps)
        {
            string worker = ((string)c.Element("workerClass") ?? "").Replace("ColonyCouncil.", "");
            C(camps11.Contains("class " + worker + " : CampWorker"), Name(c) + ": its own ways");
            var titles = c.Element("titles").Elements("li").Select(l => l.Value).ToList();
            var texts = c.Element("texts").Elements("li").Select(l => l.Value).ToList();
            C(new[] { "[their:tribal]", "[their:medieval]", "[their:industrial]", "[their:spacer]" }.All(t => titles.Any(x => x.StartsWith(t)) && texts.Any(x => x.StartsWith(t))),
                Name(c) + ": every age's title and letter");
            var asks = c.Element("asks").Elements("li").ToList();
            C(asks.Count == 3 && asks.All(a => a.Element("effects").Elements("li").Any()), Name(c) + ": three asks, each doing something");
            C(asks.Any(a => (string)a.Element("skill") != null && a.Element("effects").Elements("li").Any(e => Cls(e) == "DilemmaEffect_Lesson")), Name(c) + ": a lesson that trains what it teaches");
            C(c.Element("lines").Elements("li").Concat(c.Element("momentLines").Elements("li")).All(l => Regex.Replace(l.Value, @"^\[[^\]]*\]\s*", "").Count(ch => ch == '.' || ch == '?') <= 1),
                Name(c) + ": every line said aloud is one sentence");
            C(facts.Contains("\"" + FactsMath.CampTag(Name(c)) + "\""), Name(c) + ": its people known to the facts");
            var allWords = c.Descendants().Where(d => !d.HasElements).Select(d => d.Value).ToList();
            C(allWords.All(Plain) && allWords.All(NoGod), Name(c) + ": no em dash or exclamation, no god");
        }
        // Quiet Wonders first, the game's own after, at every effect the camps show (the berry bush's leaves only with Quiet Wonders).
        foreach (var call in new[] { "if (!QWSweep.Uprooted(map, cell)) FleckMaker.ThrowDustPuff(cell, map, 0.5f);", "if (!QWSweep.Smoke(map, at, 0.9f)) FleckMaker.ThrowSmoke(at, map, 0.9f);",
                     "if (!QWSweep.Burn(map, v, 1f, 2)) FleckMaker.ThrowSmoke(v, map, 1f);", "R8CCamps.Splash(map, water);", "QWSweep.Shaken(map, bush);" })
            C(camps11.Contains(call), "Quiet Wonders at the camps: " + call);
        C(!Regex.IsMatch(camps11, @"FleckMaker\.\w+\(") || Regex.Matches(camps11, @"FleckMaker\.\w+\(").Count == Regex.Matches(camps11, @"if \(!QWSweep\.\w+\(").Count,
            "every game effect at the camps is the fallback after Quiet Wonders'");
        var charcoal = camps.Single(c => Name(c) == "Rimfolk_Camp_R11W_Charcoal");
        C((string)charcoal.Element("chopsPerDay") == "1", "the charcoal-burners take a little of the land's wood, the frame's own felling");

        // ================= The missions (R11W-M1 to R11W-M4) =================

        var missions = Defs("MissionDefs/Rimfolk_Round11_Away_Missions.xml").Elements("IncidentDef").ToList();
        C(missions.Count == 4, "four requests");
        var frames = new[] { "HappeningWorker_MissionHands", "HappeningWorker_MissionHands", "HappeningWorker_MissionKeep", "HappeningWorker_MissionDelivery" };
        C(missions.Select(m => ((string)m.Element("workerClass")).Replace("ColonyCouncil.", "")).SequenceEqual(frames), "on the frames there are: hands twice, a store kept, a delivery");
        foreach (var m in missions)
        {
            var ext = m.Descendants("li").First(x => Cls(x) == "HappeningExtension");
            var seasons = ext.Element("seasons")?.Elements("li").Select(s => s.Value).ToList() ?? new List<string>();
            C(seasons.Contains("Spring") || seasons.Contains("Summer"), Name(m) + ": a request of spring or summer, the seasons the missions had none of");
            var texts = ext.Element("texts").Elements("li").Select(l => l.Value).ToList();
            C(texts.Any(t => t.StartsWith("[host]") && t.Contains("{HOST}")) && texts.Any(t => Regex.IsMatch(t, @"^\[[^\]]*their:empire")), Name(m) + ": in the town head's name, and the Empire's own");
            C(float.Parse((string)m.Element("baseChance"), System.Globalization.CultureInfo.InvariantCulture) <= 0.3f && int.Parse((string)m.Element("minRefireDays")) >= 60, Name(m) + ": a small share of the draw");
            var words = m.Descendants().Where(d => !d.HasElements && d.Parent?.Name.LocalName != "modExtensions").Select(d => d.Value).ToList();
            C(words.All(Plain) && words.All(NoCountdown) && words.All(NoGod), Name(m) + ": plain words, no countdown, no god");
        }
        var hands = missions.Take(2).Select(m => m.Descendants("li").First(x => Cls(x) == "MissionHands")).ToList();
        C((string)hands[0].Element("skill") == "Mining" && (string)hands[1].Element("skill") == "Plants" && hands.All(h => float.Parse((string)h.Element("xp")) > 0f),
            "the diggers mine and the haymakers grow, and each learns it");
        C(missions[3].Descendants("what").Any(w => w.Value == "drinks") && !missions[3].Descendants("instead").Any(), "the harvest-home asks drink, and only of a colony that has or brews it");

        // ================= The encounters (R11W-X1 to R11W-X4) =================

        var enc = Defs("EncounterDefs/Rimfolk_Round11_Away_Encounters.xml").Elements("ColonyCouncil.EncounterDef").ToList();
        C(enc.Count == 4, "four encounters");
        foreach (var e in enc)
        {
            var effects = e.Element("effects").Elements("li").ToList();
            C(effects.Any(x => Cls(x) == "DilemmaEffect_Learn") && effects.All(x => Cls(x) != "DilemmaEffect_Thought"), Name(e) + ": teaches what it shows, no mood for its own sake");
            var texts = e.Element("texts").Elements("li").Select(l => l.Value).ToList();
            C(texts.Count >= 4 && texts.Any(t => t.StartsWith("[theirLowtech]")) && texts.Any(t => t.StartsWith("[theirHightech]")), Name(e) + ": four lines, a visitor of either age");
            C(texts.All(Plain) && texts.All(NoGod), Name(e) + ": plain words, no god");
        }
        var skills = enc.SelectMany(e => e.Descendants("skill")).Select(s => s.Value).ToHashSet();
        C(new[] { "Cooking", "Shooting", "Mining", "Plants" }.All(skills.Contains), "the skills the encounters taught least: cooking, shooting, mining, plants");
        C(enc.Any(e => e.Element("effects").Elements("li").Any(x => Cls(x) == "DilemmaEffect_Visit")), "the tracks send the colonist out along the trails to look");

        // ================= The mods, by name, from the catalogue's active rows =================

        var activeItems = new HashSet<string>(File.ReadAllLines(Path.Combine(root, "docs", "player-mods", "items.tsv")).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length > 2 && p[2] == "yes").Select(p => p[0]));
        foreach (var name in new[] { "VFEM2_Honey", "RB_BaseHoney", "VFEM2_Wine", "Beer", "Pemmican", "Chemfuel", "MedicineHerbal", "MedicineIndustrial", "Hay", "RawBerries", "WoolSheep", "Cloth" })
            C(activeItems.Contains(name), name + ": in the player's active mods (or the game's own)");
        var activeKinds = new HashSet<string>(File.ReadAllLines(Path.Combine(root, "docs", "player-mods", "pawnkinds.tsv")).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length > 2 && p[2] == "yes").Select(p => p[0]));
        foreach (var name in SituationWorker_R11WLambingFolds())
            C(activeKinds.Contains(name), name + ": a fold's beast in the player's active mods (or the game's own)");

        // ================= Words, wired in, small =================

        string keyed = File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Round11_World.xml"));
        foreach (Match m in Regex.Matches(world11 + camps11, "\"(CC_R11W_[A-Za-z_]+)\""))
            C(keyed.Contains("<" + m.Groups[1].Value + ">"), m.Groups[1].Value + ": its words are written");
        C(!Regex.IsMatch(world11 + camps11, @"Scribe_|CampWorkState"), "nothing of the round is saved");
        C(!Regex.IsMatch(Src("World/Variety/Round11WorldMath.cs"), @"using (Verse|RimWorld|UnityEngine)"), "the rules are pure, read by the tests");
        C(File.Exists(Path.Combine(root, "docs", "content-round-11-world.md")) && File.ReadAllText(Path.Combine(root, "docs", "content-round-11-world.md")).Contains("Not tried in the game"),
            "the notes are written, with what wasn't tried in the game");
        return n;
    }

    /// <summary>The lambing's beasts of a fold, as the code lists them (World/Variety/WorldRound11.cs, SituationWorker_R11WLambing.Folds).</summary>
    private static IEnumerable<string> SituationWorker_R11WLambingFolds() => new[] { "Sheep", "Goat", "Alpaca", "Yak", "Cow", "Muskox", "AEXP_Camel" };
}
