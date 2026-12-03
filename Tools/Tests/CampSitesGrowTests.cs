using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ColonyCouncil;

/// <summary>
/// Old camps' sites that later camps move into and build up (Camps/CampSiteGrowMath.cs; the player, 3 December 2026: "a
/// camp builds up on what is already there", and "camps shouldn't necessarily be forced to reuse an old camp, but it should
/// be used when it makes sense, and only a rarity"): which kinds may move in, which sites fit them, the modest chance, a
/// long game played out to see how often it happens at each level, the stages a site grows through, each kind's means and
/// trade, the workshops in the kits from the player's mods, where the new pieces go, what stays at the site when a camp
/// goes, the saved shape and the words.
/// </summary>
public static class CampSitesGrowTests
{
    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "camp sites grow: " + what);
        }

        // ---------------- Who may move in ----------------

        C(CampSiteGrowMath.MayMoveIn(null, null, false, true, false, false) && CampSiteGrowMath.MayMoveIn("harvest", null, false, true, false, false)
          && CampSiteGrowMath.MayMoveIn("children", null, false, true, false, false), "a kind that pitches anywhere, or comes for a harvest or children, may take an old site");
        foreach (var need in new[] { "fish", "ice", "ruins", "monolith", "edge", "woods", "stone", "wildHerd" })
            C(!CampSiteGrowMath.MayMoveIn(need, null, false, true, false, false), $"a kind that pitches by what it came for ({need}) goes there");
        C(!CampSiteGrowMath.MayMoveIn(null, "hull", false, true, false, false), "those working a crashed hull stay by it");
        C(!CampSiteGrowMath.MayMoveIn(null, null, true, true, false, false), "a kind whose ways choose its place goes there");
        C(!CampSiteGrowMath.MayMoveIn(null, null, false, false, false, false), "a kind that leaves no trace leaves no site it would come back to");
        C(!CampSiteGrowMath.MayMoveIn(null, null, false, true, true, false), "a war party never moves into a site");
        C(!CampSiteGrowMath.MayMoveIn(null, null, false, true, false, true), "travellers after ruins or ore go to them");

        // ---------------- Which sites fit ----------------

        var site = new GroundFacts { pieces = 12, standing = 9, fireStands = true, shelterStands = true, beds = 4 };
        C(CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, null, "open", false), "a site with its fire and shelter, beds for them, nothing of the colony's near: it fits");
        var little = site;
        little.standing = 2;
        C(CampSiteGrowMath.Fits(little, 2, CampMeans.Ordinary, 0, null, "open", false), "little left standing still fits: they mend it and build what is gone");
        var g1 = site;
        g1.claimed = true;
        var g2 = site;
        g2.colonyNear = true;
        var g3 = site;
        g3.campNear = true;
        var g4 = site;
        g4.fireStands = false;
        g4.shelterStands = false;
        var g5 = site;
        g5.beds = 1;
        foreach (var (g, what) in new[] { (g1, "the colony claimed it"), (g2, "the colony built up to it"), (g3, "another camp near"), (g4, "no fire nor shelter"), (g5, "no room for them") })
            C(!CampSiteGrowMath.Fits(g, 2, CampMeans.Ordinary, 1, null, "open", false), "it doesn't fit: " + what);
        C(!CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, null, "open", true), "it doesn't fit: an enemy of theirs holds it");
        C(!CampSiteGrowMath.Fits(site, 2, CampMeans.Poor, 2, null, "open", false) && CampSiteGrowMath.Fits(site, 2, CampMeans.Poor, 1, null, "open", false),
            "poor folk take a plain site, not a settled camp");
        var bare = site;
        bare.shelterStands = false;
        C(!CampSiteGrowMath.Fits(bare, 2, CampMeans.WellOff, 0, null, "open", false) && CampSiteGrowMath.Fits(bare, 2, CampMeans.Ordinary, 0, null, "open", false),
            "well-off folk want shelter standing; ordinary folk take a bare fire ring");
        C(CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, "fisher", "water", false) && !CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, "fisher", "trees", false)
          && !CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, "miner", "open", false) && CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, "woodcutter", "trees", false)
          && CampSiteGrowMath.Fits(site, 2, CampMeans.Ordinary, 1, "smith", "water", false), "a trade that works the land takes a site where the land has it; the rest any");
        C(CampSiteGrowMath.Lies(6, 0, 0) == "water" && CampSiteGrowMath.Lies(0, 8, 20) == "rock" && CampSiteGrowMath.Lies(0, 0, 10) == "trees" && CampSiteGrowMath.Lies(5, 7, 9) == "open",
            "how the land lies round a site, as its name says it (by the water, under the rocks, in the trees)");

        // ---------------- How often ----------------

        C(Math.Abs(CampSiteGrowMath.TakeChance(1, 0f, false, false) - CampSiteGrowMath.FirstChance) < 1e-5f, "a site held once: about one in three");
        bool rises = true;
        for (int h = 1; h < 10; h++)
            if (CampSiteGrowMath.TakeChance(h + 1, 0f, false, false) < CampSiteGrowMath.TakeChance(h, 0f, false, false) || CampSiteGrowMath.TakeChance(h, 0f, true, true) > CampSiteGrowMath.MostChance + 1e-5f)
                rises = false;
        C(rises && Math.Abs(CampSiteGrowMath.TakeChance(6, 0f, false, false) - CampSiteGrowMath.MostChance) < 1e-5f, "a little more for each stay it has seen, one in two at a well-known site, never more");
        C(CampSiteGrowMath.TakeChance(1, 0f, true, false) > CampSiteGrowMath.TakeChance(1, 0f, false, false) && CampSiteGrowMath.TakeChance(1, 0f, false, true) > CampSiteGrowMath.TakeChance(1, 0f, false, false),
            "likelier for their own people's old site, and for one with their trade's workshop");
        C(CampSiteGrowMath.Fade(5f) == 1f && CampSiteGrowMath.Fade(60f) < 1f && Math.Abs(CampSiteGrowMath.Fade(400f) - CampSiteGrowMath.FadeFloor) < 1e-5f && CampSiteGrowMath.Fade(60f) > CampSiteGrowMath.Fade(90f),
            "a site long empty is less likely taken");
        C(CampSiteGrowMath.SiteWeight(true, false, 1) > CampSiteGrowMath.SiteWeight(false, true, 1) && CampSiteGrowMath.SiteWeight(false, true, 1) > CampSiteGrowMath.SiteWeight(false, false, 1)
          && CampSiteGrowMath.SiteWeight(false, false, 4) > CampSiteGrowMath.SiteWeight(false, false, 1), "their own old site first, then one with their workshop, then a well-known one");

        // ---------------- Every kind: means, trade, who may move in ----------------

        var kinds = Kinds(root);
        C(kinds.Count >= 100, $"every kind of camp read ({kinds.Count})");
        Kind K(string dn) => kinds.FirstOrDefault(k => k.name == dn);
        foreach (var (dn, m) in new (string, CampMeans)[]
                 {
                     ("Rimfolk_Camp_Fishers", CampMeans.Poor), ("Council_Camp_Refugees", CampMeans.Poor), ("Council_Camp_Hermit", CampMeans.Poor), ("Council_Camp_Penitents", CampMeans.Poor),
                     ("Council_Camp_Pilgrims", CampMeans.Poor), ("Council_Camp_Hunters", CampMeans.Ordinary), ("Rimfolk_Camp_Woodcutters", CampMeans.Ordinary),
                     ("Council_Camp_Drovers", CampMeans.Ordinary), ("Rimfolk_Camp_WinterHerd", CampMeans.Ordinary), ("Council_Camp_Prospectors", CampMeans.Ordinary),
                     ("Council_Camp_Market", CampMeans.WellOff), ("Council_Camp_Smith", CampMeans.WellOff), ("Council_Camp_SaltCaravan", CampMeans.WellOff),
                     ("Council_Camp_Surveyors", CampMeans.WellOff), ("Council_Camp_Healers", CampMeans.WellOff), ("Rimfolk_Camp_LordsHunt", CampMeans.WellOff),
                     ("Council_Camp_Wardens", CampMeans.WellOff)
                 })
            C(K(dn)?.means == m, $"{dn}: {m} ({K(dn)?.means})");
        foreach (var (dn, t) in new (string, string)[]
                 {
                     ("Council_Camp_Smith", "smith"), ("Rimfolk_Camp_LeagueWinter", "brewer"), ("Rimfolk_Camp_Dyers", "tailor"), ("Council_Camp_Hunters", "hunter"),
                     ("Rimfolk_Camp_Fishers", "fisher"), ("Council_Camp_Healers", "healer"), ("Rimfolk_Camp_Cheesemakers", "cook"), ("Rimfolk_Camp_Woodcarvers", "crafter"),
                     ("Council_Camp_Prospectors", "miner"), ("Rimfolk_Camp_Woodcutters", "woodcutter"), ("Council_Camp_Drovers", "herder"), ("Council_Camp_Market", "trader"),
                     ("Council_Camp_Pilgrims", "faith"), ("Council_Camp_Refugees", null)
                 })
            C(K(dn)?.trade == t, $"{dn}: trade {t ?? "none"} ({K(dn)?.trade ?? "none"})");
        foreach (var k in kinds)
        {
            C(k.givenMeans == null || CampSiteGrowMath.TryMeans(k.givenMeans, out _), $"{k.name}: means {k.givenMeans} is poor, ordinary or wellOff");
            C(k.givenTrade == null || k.givenTrade == "none" || CampSiteGrowMath.Trades.Contains(k.givenTrade), $"{k.name}: trade {k.givenTrade} is a trade camps know");
        }
        foreach (var m in new[] { CampMeans.Poor, CampMeans.Ordinary, CampMeans.WellOff })
            C(kinds.Count(k => k.means == m) >= 10, $"a good many kinds are {m} ({kinds.Count(k => k.means == m)})");
        foreach (var dn in new[] { "Rimfolk_Camp_Fishers", "Rimfolk_Camp_Salvagers", "Rimfolk_Camp_Watchers", "Rimfolk_Camp_Spacers", "Rimfolk_Camp_Woodcutters", "Rimfolk_Camp_Catchers",
                     "Rimfolk_Camp_Stonecutters", "Rimfolk_Camp_IceFishers", "Rimfolk_Camp_Diggers", "Council_Camp_Penitents", "Council_Camp_WarParty" })
            C(K(dn) != null && !K(dn).may, $"{dn}: goes to its own place (or leaves no site, or fights), never to an old site");
        foreach (var dn in new[] { "Council_Camp_Hunters", "Council_Camp_Refugees", "Council_Camp_Market", "Council_Camp_Smith", "Council_Camp_Hermit", "Rimfolk_Camp_HarvestHands", "Council_Camp_Healers" })
            C(K(dn) != null && K(dn).may, $"{dn}: pitches anywhere and may take an old site");
        float mayShare = kinds.Where(k => k.may).Sum(k => k.weight) / Math.Max(1f, kinds.Sum(k => k.weight));
        C(mayShare > 0.4f && mayShare < 0.9f, $"most of the camps that come may take an old site, not all ({mayShare:0.00} of the weight)");

        // ---------------- A long game played out ----------------

        var share = new Dictionary<CampCrowd, (float share, int hamlets, int settled, float camps)>();
        foreach (var level in new[] { CampCrowd.Rare, CampCrowd.Usual, CampCrowd.Many, CampCrowd.Crowded })
            share[level] = LongGame(kinds, level, 300, 10);
        string Said(CampCrowd l) => $"{share[l].share:0.000}, one in {1f / Math.Max(0.001f, share[l].share):0.0}, of {share[l].camps:0.0} camps a game";
        C(share[CampCrowd.Usual].share >= 1f / 9f && share[CampCrowd.Usual].share <= 1f / 5.5f, $"Usual, ten years: about one camp in six to eight moves into an old site once sites exist ({Said(CampCrowd.Usual)})");
        C(share[CampCrowd.Rare].share < share[CampCrowd.Usual].share && share[CampCrowd.Rare].share > 0.03f, $"Rare: rarer still ({Said(CampCrowd.Rare)})");
        C(share[CampCrowd.Many].share > share[CampCrowd.Usual].share && share[CampCrowd.Crowded].share > share[CampCrowd.Many].share && share[CampCrowd.Crowded].share < 0.3f,
            $"more often the more camps come, still a rarity (Many {Said(CampCrowd.Many)}; Crowded {Said(CampCrowd.Crowded)})");
        C(share[CampCrowd.Usual].settled > 0 && share[CampCrowd.Crowded].hamlets > 0 && share[CampCrowd.Crowded].hamlets < share[CampCrowd.Crowded].settled,
            $"over a long game some sites grow into settled camps, a few into hamlets (Usual {share[CampCrowd.Usual].settled} settled; Crowded {share[CampCrowd.Crowded].settled} settled, {share[CampCrowd.Crowded].hamlets} hamlets, of 300 games)");

        // ---------------- How far a site has grown ----------------

        HashSet<string> S(params string[] r) => new HashSet<string>(r);
        C(CampSiteGrowMath.StageOf(S("fire", "tentwall", "tentdoor")) == 0 && CampSiteGrowMath.StageOf(S("fire")) == 0, "a fire with tents or bedrolls");
        C(CampSiteGrowMath.StageOf(S("fire", "hut", "door")) == 1 && CampSiteGrowMath.StageOf(S("fire", "windbreak")) == 1 && CampSiteGrowMath.StageOf(S("fire", "hut", "stash")) == 1,
            "huts with walls and a door, or a windbreak");
        C(CampSiteGrowMath.StageOf(S("fire", "hut", "palisade", "stash")) == 2 && CampSiteGrowMath.StageOf(S("fire", "hut", "forge", "stash")) == 2
          && CampSiteGrowMath.StageOf(S("fire", "palisade", "forge", "stash")) == 0, "a settled camp: a fence or palisade, a store, a workshop (two of them), round huts");
        C(CampSiteGrowMath.StageOf(S("fire", "hut", "palisade", "stash", "fireseat", "shrine")) == 3 && CampSiteGrowMath.StageOf(S("fire", "hut", "palisade", "stash", "fireseat")) == 2
          && CampSiteGrowMath.StageOf(S("fire", "hut", "forge", "stash", "hearth", "fence")) == 3, "a small hamlet: a meeting place, an altar or banner, a pen (two of them)");
        C(CampSiteGrowMath.StageAfter(-1, 3, true, CampMeans.WellOff) == 1 && CampSiteGrowMath.StageAfter(-1, 0, true, CampMeans.WellOff) == 0, "a new site is at most huts");
        C(CampSiteGrowMath.StageAfter(1, 3, true, CampMeans.Ordinary) == 2 && CampSiteGrowMath.StageAfter(2, 3, true, CampMeans.Ordinary) == 2 && CampSiteGrowMath.StageAfter(2, 3, true, CampMeans.WellOff) == 3,
            "each stay that builds on it raises it a step, as far as the camp's means reach");
        C(CampSiteGrowMath.StageAfter(1, 3, true, CampMeans.Poor) == 1 && CampSiteGrowMath.StageAfter(2, 2, false, CampMeans.Poor) == 2, "poor folk raise no site, and lower none that still stands");
        C(CampSiteGrowMath.StageAfter(2, 0, false, CampMeans.Ordinary) == 0 && CampSiteGrowMath.StageAfter(1, 2, false, CampMeans.WellOff) == 1, "a stay that added nothing keeps it, or lower when what made it is gone");

        // ---------------- What a camp adds by its means and trade ----------------

        C(CampSiteGrowMath.Ceiling(CampMeans.Poor, 4, true) == 1 && CampSiteGrowMath.Ceiling(CampMeans.Ordinary, 3, false) == 3 && CampSiteGrowMath.Ceiling(CampMeans.Ordinary, 3, true) == 4
          && CampSiteGrowMath.Ceiling(CampMeans.WellOff, 3, false) == 4 && CampSiteGrowMath.Ceiling(CampMeans.WellOff, 3, true) == 5 && CampSiteGrowMath.Ceiling(CampMeans.WellOff, 0, true) == 0
          && CampSiteGrowMath.Ceiling(CampMeans.WellOff, CampBuildMath.GrowMost, true) == CampBuildMath.GrowMost, "poor folk add once at most, well-off folk more, more again at an old site, never past the most, nothing on a short stay");
        bool All(string r) => true;
        var smith = new GrowFacts { people = 3, days = 7f, age = "medieval", calling = "Craft", workTable = true, ownSpot = true, dines = true, has = All, trade = "smith", means = CampMeans.WellOff };
        var sw = CampBuildMath.GrowWants(smith);
        C(sw.FirstOrDefault() == "forge" && sw.Contains("store"), $"a well-off smith puts up a forge first, and a storehouse ({string.Join(", ", sw)})");
        var healers = new GrowFacts { people = 3, days = 7f, age = "medieval", calling = "Gather", dines = true, has = All, trade = "healer", means = CampMeans.WellOff };
        C(CampBuildMath.GrowWants(healers).First() == "ailments", "healers a shelf for their remedies");
        var fishers = new GrowFacts { people = 4, days = 6f, age = "tribal", calling = "Fish", dines = true, has = All, trade = "fisher", means = CampMeans.Poor };
        C(CampBuildMath.GrowWants(fishers).First() == "drying" && CampBuildMath.GrowCeilingFor(fishers) == 1, "poor fishers put up a drying rack and little else");
        var atSite = new GrowFacts { people = 4, days = 7f, age = "medieval", calling = "Chop", dines = true, has = All, trade = "smith", means = CampMeans.Ordinary, atSite = true, stage = 1, sheltered = true };
        var aw = CampBuildMath.GrowWants(atSite);
        C(aw.Take(2).SequenceEqual(new[] { "palisade", "forge" }), $"at an old site of huts they add its next step first: a palisade and their workshop ({string.Join(", ", aw)})");
        var bareSite = atSite;
        bareSite.stage = 0;
        bareSite.sheltered = false;
        C(CampBuildMath.GrowWants(bareSite).First() == "windbreak", "at a bare fire ring, a windbreak first");
        var hamlet = atSite;
        hamlet.stage = 2;
        C(CampBuildMath.GrowWants(hamlet).All(r => r != "palisade") && !CampSiteGrowMath.StageWants(hamlet).Any(), "ordinary folk build no settled camp into a hamlet");
        hamlet.means = CampMeans.WellOff;
        hamlet.faith = true;
        C(CampSiteGrowMath.StageWants(hamlet).SequenceEqual(new[] { "fireseat", "shrine" }), "well-off folk build it into a hamlet: seats by the fire and an altar");
        var poorAt = atSite;
        poorAt.means = CampMeans.Poor;
        C(!CampSiteGrowMath.StageWants(poorAt).Any(), "poor folk add nothing toward the site's next step");
        var plain = new GrowFacts { people = 4, days = 7f, age = "medieval", calling = "Hunt", hunts = true, dines = true, stash = true, has = All };
        C(CampBuildMath.GrowWants(plain).First() == "drying" && CampBuildMath.GrowCeilingFor(plain) == CampBuildMath.GrowCeiling(4, 7f), "a camp that says nothing of its means or trade grows as camps always did");
        C(CampSiteGrowMath.Tables(CampMeans.Poor, 2, true) == 0 && CampSiteGrowMath.Tables(CampMeans.WellOff, 0, true) == 1 && CampSiteGrowMath.Tables(CampMeans.Ordinary, 2, true) == 2
          && CampSiteGrowMath.Lights(CampMeans.Poor, 2) == 1 && CampSiteGrowMath.Lights(CampMeans.WellOff, 1) == 2 && CampSiteGrowMath.Lights(CampMeans.WellOff, 0) == 0,
            "poor folk eat round the fire by one torch; well-off folk set a table and one light more");

        // ---------------- The workshops in the kits ----------------

        var kitFile = Path.Combine(root, "Defs", "CampDefs", "Rimfolk_CampKits.xml");
        var kits = XDocument.Load(kitFile).Root!.Elements("ColonyCouncil.CampKitDef").ToDictionary(k => k.Element("age")!.Value);
        List<string> Grow(string age, string role) => kits[age].Element("grows")?.Elements("li").FirstOrDefault(g => g.Element("role")?.Value == role)?.Element("defs")?.Elements("li").Select(x => x.Value).ToList() ?? new List<string>();
        foreach (var age in CampBuildMath.Ages)
            foreach (var role in new[] { "brewery", "butchery", "crafting", "hearth", "palisade" })
            {
                var defs = Grow(age, role);
                C(defs.Count > 0, $"{age}: the kit has a piece for {role}");
                var last = kits[age].Element("grows")?.Elements("li").FirstOrDefault(g => g.Element("role")?.Value == role)?.Element("defs")?.Elements("li").LastOrDefault();
                C(last != null && last.Attribute("MayRequire") == null, $"{age} {role}: ends with the game's own ({last?.Value})");
            }
        foreach (var age in new[] { "medieval", "industrial", "spacer" })
        {
            C(Grow(age, "forge").SequenceEqual(new[] { "FueledSmithy" }), $"{age}: a smith's forge is the game's fueled smithy");
            C(Grow(age, "ailments").First() == "VFEM2_AilmentsShelf", $"{age}: healers' shelf is VFE Medieval 2's ailment's shelf first");
            C(Grow(age, "hearth").First() == "VFEM2_Hearth", $"{age}: a cook's hearth is VFE Medieval 2's first");
        }
        C(!Grow("tribal", "forge").Any(), "a tribe puts up no forge (its people can't make one)");
        C(Grow("tribal", "hearth").First() == "VFET_LargeFire" && Grow("medieval", "palisade").First() == "VFEM2_Palisade" && Grow("industrial", "palisade").First() == "VFEArch_ChainlinkFence",
            "a tribe's large fire, a medieval palisade, an industrial chain link fence");
        C(CampBuildMath.Ages.All(a => Grow(a, "crafting").First() == "VFEC_CraftingBench" && Grow(a, "brewery").SequenceEqual(new[] { "Brewery" }) && Grow(a, "butchery").SequenceEqual(new[] { "TableButcher" })
                                     && Grow(a, "tailoring").Contains("HandTailoringBench") && Grow(a, "drying").Contains("VFEC_MeatDryingRack")),
            "crafters' bench from VFE Classical, the game's brewery and butcher's table, the tailor's bench, VFE Classical's drying rack");
        foreach (var t in CampSiteGrowMath.Trades)
            foreach (var r in CampSiteGrowMath.Workshops(t))
                C(CampBuildMath.IsGrowth(r) && (r == "store" || Grow("medieval", r).Count > 0 || r == "shrine"), $"{t}: its workshop ({r}) is a growth with a piece in the kit");
        string kitText = File.ReadAllText(kitFile);
        C(!kitText.Contains("DankPyon_") && !kitText.Contains("VGE_CompactSmithy") && !kitText.Contains("FeralTable"), "no forge of a mod the player hasn't enabled, nor one that needs power");

        // ---------------- Where the new pieces go ----------------

        int Open(int x, int z) => 0;
        int Wooded(int x, int z) => CampBuildMath.Cost(CellFate.Fell);
        int fitsAll = 0, layouts = 0;
        foreach (var form in new[] { CampSleepForm.Ring, CampSleepForm.Hut, CampSleepForm.Tents })
            foreach (int people in new[] { 3, 6 })
                foreach (var (cost, ground) in new (Func<int, int, int>, string)[] { (Open, "open ground"), (Wooded, "a map full of trees") })
                {
                    var spec = new CampLayoutSpec
                    {
                        sleepers = people, sleep = form, tables = CampBuildMath.TablesFor(people, 7f, true), butcher = true, craft = true, picket = true, stash = true,
                        lights = CampBuildMath.LightsFor(people, true), windbreak = false
                    };
                    var layout = CampBuildMath.Plan(spec, cost);
                    var gs = new GrowSite { cost = cost };
                    foreach (var p in layout.pieces)
                        foreach (var c in p.Cells()) gs.taken.Add(c);
                    var butcher = layout.pieces.FirstOrDefault(p => p.role == "butcher");
                    if (butcher != null) gs.butcher = (butcher.minX, butcher.minZ);
                    gs.stash = layout.stash;
                    string what = $"{form} of {people} on {ground}";
                    layouts++;
                    bool all = true;
                    var added = new List<CampPiece>();
                    foreach (var role in CampSiteGrowMath.SiteRoles)
                    {
                        int w = role == "hearth" ? 2 : role == "ailments" ? 1 : 3;
                        var pieces = CampBuildMath.GrowPlace(role, gs, w, 1, CampBuildMath.GrowPieces(role, people));
                        if (pieces == null)
                        {
                            all = false;
                            continue;
                        }
                        C(pieces.All(p => p.role == role) && pieces.SelectMany(p => p.Cells()).All(c => !gs.taken.Contains(c)), $"{what}: {role} on nothing that stands");
                        C(pieces.SelectMany(p => p.Cells()).All(c => Math.Abs(c.x) <= CampBuildMath.Reach && Math.Abs(c.z) <= CampBuildMath.Reach && Math.Max(Math.Abs(c.x), Math.Abs(c.z)) >= 2),
                            $"{what}: {role} within reach, the way round the fire free");
                        if (role == "windbreak")
                            C(pieces.Count >= 3 && pieces.Select(p => p.minZ).Distinct().Count() == 1 | pieces.Select(p => p.minX).Distinct().Count() == 1, $"{what}: the windbreak a straight row ({pieces.Count})");
                        if (role == "palisade")
                            C(pieces.Count >= 7 && pieces.All(p => Math.Max(Math.Abs(p.minX), Math.Abs(p.minZ)) >= 7), $"{what}: the palisade a long row at the site's edge ({pieces.Count})");
                        foreach (var p in pieces)
                            foreach (var c in p.Cells()) gs.taken.Add(c);
                        foreach (var p in pieces.Where(p => role != "windbreak" && role != "palisade")) gs.keep.Add(CampBuildMath.FrontCell(p));
                        added.AddRange(pieces);
                    }
                    if (all) fitsAll++;
                    C(added.SelectMany(p => p.Cells()).GroupBy(c => c).All(gr => gr.Count() == 1), $"{what}: nothing it added overlaps");
                }
        C(fitsAll * 3 >= layouts * 2, $"room for every workshop, the windbreak and the palisade in most camps ({fitsAll} of {layouts})");

        // ---------------- What stays at the site ----------------

        foreach (var role in new[] { "post", "fence", "drying", "stonework", "tailoring", "woodpile", "shrine", "banner", "latrine", "basket", "store", "stash", "forge", "brewery", "butchery", "ailments", "hearth", "crafting", "windbreak", "palisade", "fireseat" })
            C(CampSiteGrowMath.SiteKeeps(role), $"{role} stays at the site for the camps after");
        foreach (var role in new[] { "bed", "hutbed", "tent", "table", "seat", "stall", "light", "storewall" })
            C(!CampSiteGrowMath.SiteKeeps(role), $"{role} goes with them as before");
        C(CampPackMath.Fate(CampLeaves.Standing, true, true, true, true, false, true) == PackFate.Leave && CampPackMath.Fate(CampLeaves.Standing, true, true, true) == PackFate.Pack,
            "a bench that could be carried is left for the site; their bedrolls and stools are packed");
        C(CampPackMath.Fate(CampLeaves.NoTrace, true, true, true, true, false, true) == PackFate.Pack && CampPackMath.Fate(CampLeaves.NoTrace, false, true, true, true, false, true) == PackFate.TakeDown,
            "a kind that leaves no trace still takes everything with it");
        C(CampPackMath.Fate(CampLeaves.Standing, true, true, true, true, true, true) == PackFate.Pack, "their store tent is still taken home");

        // ---------------- The mod's side: the saved shape, the code, the words ----------------

        string camps = Path.Combine(root, "Source", "ColonyCouncil", "Camps");
        string Code(string f) => Regex.Replace(File.ReadAllText(Path.Combine(camps, f)), @"//[^\n]*", "");
        string groundCode = Code("CampGround.cs");
        C(groundCode.Contains("Scribe_Values.Look(ref stage, \"stage\")") && groundCode.Contains("Scribe_Values.Look(ref lies, \"lies\")")
          && groundCode.Contains("Scribe_Collections.Look(ref added, \"added\", LookMode.Value)") && groundCode.Contains("added ??= new List<string>()"),
            "a site's stage, how its land lies and what each holder put up are saved, an older save's holders read with none");
        C(File.ReadAllText(Path.Combine(root, "Tools", "save_estimate.py")).Contains("\"Camps/CampGround.cs:added\""), "the new saved list has a model in the save estimate");
        string growCode = Code("CampGrow.cs"), kitCode = Code("CampKit.cs");
        C(kitCode.Contains("public static IEnumerable<CampStructure> GrowPieceChoices(CampKindDef kind, string role, Faction f)")
          && growCode.Contains("CampKit.GrowPieceChoices(kind, role, faction).Skip(1)") && growCode.Contains("if (nextDef.MadeFromStuff && nextStuff == null) continue;"),
            "a piece nothing round them could make (a stone hearth with no rock) gives way to the next the kit lists, not to nothing");
        C(File.ReadAllText(Path.Combine(root, "Defs", "CampDefs", "Council_Camp_Misc.xml")).Contains("<reportString>cooking supper for the camp.</reportString>"),
            "the cook's line is true at a hearth as at the fire");
        int choose = groundCode.IndexOf("public static CampGround Choose(", StringComparison.Ordinal), adopt = groundCode.IndexOf("public static List<CampPlan> Adopt(", StringComparison.Ordinal);
        string chooseCode = choose > 0 && adopt > choose ? groundCode.Substring(choose, adopt - choose) : "";
        C(!groundCode.Contains("ReuseChance") && chooseCode.Length > 0 && !chooseCode.Contains("CampCrowds.Level") && chooseCode.Contains("CampSiteGrowMath.TakeChance(") && chooseCode.Contains("CampSiteGrowMath.Fits("),
            "an old site taken by its own modest chance, not by the setting's level");
        int near = groundCode.IndexOf("private static bool ColonyNear", StringComparison.Ordinal);
        C(near > 0 && !groundCode.Substring(near, 900).Contains("areaManager.Home"), "the home area alone no longer rules a site out");
        C(groundCode.Contains("CampSiteGrowMath.StageAfter(before, CampSiteGrowMath.StageOf(StandingRoles(g)), built, c.kind.Means)"), "a site's stage worked out from what stands as each camp goes");
        C(Code("CampPack.cs").Contains("CampSiteGrowMath.SiteKeeps(role)"), "packing leaves what the site keeps");
        string day = Code("CampDay.cs");
        C(day.Contains("CampSiteGrowMath.WorkshopRoles.Contains(x.role)") && Code("CampMake.cs").Contains("trader.inventory.innerContainer.TryAdd(made)"), "work at the workshops, what is made there to their trader's stock");
        string work = Code("CampWork.cs");
        C(work.Contains("camp.TradeWorkshop() ??") && Code("CampMake.cs").Contains("Standing(\"hearth\") ?? (Thing)Fire"), "their task at their workshop, supper at the hearth");
        C(Code("CampGrow.cs").Contains("CampBuildMath.IsGrowth(p.role)") && Code("CampGrow.cs").Contains("f.stage = ground.stage"), "a camp at an old site knows its stage and counts the site's pieces as done");
        C(Code("CampSite.cs").Contains("CampSiteGrowMath.Tables(kind.Means") && Code("CampSite.cs").Contains("CampSiteGrowMath.Lights(kind.Means"), "tables and lights by their means");
        string ui = Code("CampSitesUI.cs");
        C(ui.Contains("UiKit.Pill(") && ui.Contains("DialogsUi.Items(") && ui.Contains("UiKit.Badge(") && ui.Contains("UiKit.Bar(") && Code("CampUI.cs").Contains("CampSitesPanel.Sites("),
            "the sites shown as cards: a stage pill and steps, the pieces by their icons, a timeline of who held it");

        var keyed = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_CampCrowds.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        var keyedCamps = XDocument.Load(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Camps.xml")).Root!.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        for (int s = 0; s <= CampSiteGrowMath.Hamlet; s++)
            C(keyed.ContainsKey("CC_CampGround_Stage_" + s) && keyed.ContainsKey("CC_CampGround_StageLabel_" + s), $"stage {s} has its words and its pill");
        foreach (var role in CampSiteGrowMath.SiteRoles.Concat(CampBuildMath.GrowRoles).Concat(new[] { "hut", "tentwall", "fire", "wall", "stash" }))
            C(keyed.ContainsKey("CC_CampGround_Piece_" + role), $"{role} has a word on its chip");
        foreach (var role in CampSiteGrowMath.SiteRoles)
            C(keyedCamps.ContainsKey("CC_CampGrow_What_" + role), $"{role} has its words when they put it up");
        foreach (var kv in keyed.Where(e => e.Key.StartsWith("CC_CampGround_")).Concat(keyedCamps.Where(e => e.Key.StartsWith("CC_CampGrow_What_"))))
            C(!kv.Value.Contains('—') && !kv.Value.Contains('!'), $"{kv.Key}: no dash or exclamation mark");
        C(keyed["CC_CampGround_GrownInto"].Contains("{NAME}") && keyed["CC_CampGround_GrownInto"].Contains("{STAGE}") && keyed["CC_CampGround_Stage_3"] == "a small hamlet",
            "the name says how far it has grown (\"the old camp by the water, grown into a small hamlet\")");
        return n;
    }

    /// <summary>A kind as the long game and the checks read it from the defs.</summary>
    private sealed class Kind
    {
        public string name, trade, givenMeans, givenTrade;
        public float weight, dmin, dmax;
        public int pmin, pmax;
        public bool may, standing, hut;
        public CampMeans means;
    }

    /// <summary>Every kind of camp in the defs, with its means and trade as the mod works them out, and whether it may take an old site.</summary>
    private static List<Kind> Kinds(string root)
    {
        // Workers whose ways choose their place (an override of CampWorker.SiteFor).
        var own = new HashSet<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Source", "ColonyCouncil"), "*.cs", SearchOption.AllDirectories))
        {
            string s = File.ReadAllText(f);
            var classes = Regex.Matches(s, @"class\s+(\w+)\s*:\s*CampWorker\b").Select(m => (m.Index, m.Groups[1].Value)).ToList();
            foreach (Match m in Regex.Matches(s, @"override\s+IntVec3\s+SiteFor"))
            {
                var c = classes.LastOrDefault(x => x.Index < m.Index);
                if (c.Value != null) own.Add(c.Value);
            }
        }
        var list = new List<Kind>();
        foreach (var x in Directory.GetFiles(Path.Combine(root, "Defs", "CampDefs"), "*.xml").SelectMany(f => XDocument.Load(f).Root!.Elements("ColonyCouncil.CampKindDef")))
        {
            string V(string t) => x.Element(t)?.Value;
            var people = (V("people") ?? "3~6").Split('~').Select(int.Parse).ToArray();
            var days = (V("days") ?? "4~10").Split('~').Select(float.Parse).ToArray();
            var sleep = Enum.TryParse<CampSleepForm>(V("sleep") ?? "Ring", out var sf) ? sf : CampSleepForm.Ring;
            bool trader = V("trader") == "true";
            bool stall = x.Element("structures")?.Elements("li").Any(s => s.Element("role")?.Value == "stall") ?? false;
            string works = x.Element("works")?.Elements("li").FirstOrDefault()?.Value;
            string worker = (V("workerClass") ?? "").Replace("ColonyCouncil.", "");
            var k = new Kind
            {
                name = V("defName"), weight = float.TryParse(V("weight"), out var w) ? w : 1f, pmin = people[0], pmax = people[people.Length - 1], dmin = days[0], dmax = days[days.Length - 1],
                givenMeans = V("means"), givenTrade = V("trade"), standing = (V("leaves") ?? "Standing") == "Standing", hut = sleep == CampSleepForm.Hut
            };
            k.means = CampSiteGrowMath.MeansFor(trader, stall, sleep, k.pmax, k.givenMeans);
            k.trade = CampSiteGrowMath.TradeFor(V("task"), works, trader, k.givenTrade);
            k.may = CampSiteGrowMath.MayMoveIn(V("needs"), V("work"), worker.Length > 0 && own.Contains(worker), k.standing, V("fights") == "true", false);
            list.Add(k);
        }
        return list;
    }

    /// <summary>
    /// A long game played out: camps come by the level's daily chance (CampCrowdMath.DailyChance) for so many years, of
    /// kinds by their weights, from eight peoples; each that may take an old site picks one of those that fit it (by
    /// CampSiteGrowMath.SiteWeight) and moves in by CampSiteGrowMath.TakeChance; one that doesn't pitches fresh and leaves a
    /// new site (the newest six kept); a stay long enough to add something raises the site a step as far as its means reach;
    /// now and then the colony builds over a site or it falls apart. Returns the share of camps that moved into an old site
    /// once any stood, the sites that became hamlets and settled camps, and the camps a game.
    /// </summary>
    private static (float share, int hamlets, int settled, float camps) LongGame(List<Kind> kinds, CampCrowd level, int games, int years)
    {
        var mobile = kinds.Where(k => k.weight > 0f).ToList();
        float total = mobile.Sum(k => k.weight);
        int came = 0, after = 0, moved = 0, hamlets = 0, settled = 0;
        float daily = CampCrowdMath.DailyChance(level);
        string[] lies = { "water", "rock", "trees", "open" };
        for (int game = 0; game < games; game++)
        {
            var rand = new Random(1000 + game);
            var sites = new List<(int stage, int holds, int beds, bool shelter, string lies, float left, int people, HashSet<string> shops)>();
            for (int d = 0; d < years * 60; d++)
            {
                sites.RemoveAll(s => rand.NextDouble() < 1.0 / 300.0);
                if (rand.NextDouble() >= daily) continue;
                double roll = rand.NextDouble() * total;
                var k = mobile.First(x => (roll -= x.weight) <= 0 || x == mobile[mobile.Count - 1]);
                came++;
                if (sites.Count > 0) after++;
                int people = rand.Next(8);
                float stay = k.dmin + (float)rand.NextDouble() * (k.dmax - k.dmin);
                int took = -1;
                if (k.may)
                {
                    var shops = CampSiteGrowMath.Workshops(k.trade);
                    var fit = Enumerable.Range(0, sites.Count).Where(i =>
                    {
                        var s = sites[i];
                        var facts = new GroundFacts { pieces = 10, standing = 6, fireStands = true, shelterStands = s.shelter, beds = s.beds };
                        return s.left <= d && CampSiteGrowMath.Fits(facts, Math.Max(1, k.pmin), k.means, s.stage, k.trade, s.lies, false);
                    }).ToList();
                    if (fit.Count > 0)
                    {
                        var weights = fit.Select(i => CampSiteGrowMath.SiteWeight(sites[i].people == people, sites[i].shops.Overlaps(shops), sites[i].holds)).ToList();
                        double r2 = rand.NextDouble() * weights.Sum();
                        int pick = fit[fit.Count - 1];
                        for (int j = 0; j < fit.Count; j++)
                            if ((r2 -= weights[j]) <= 0)
                            {
                                pick = fit[j];
                                break;
                            }
                        var s = sites[pick];
                        if (rand.NextDouble() < CampSiteGrowMath.TakeChance(s.holds, d - s.left, s.people == people, s.shops.Overlaps(shops))) took = pick;
                    }
                }
                if (took >= 0)
                {
                    moved++;
                    var s = sites[took];
                    bool built = CampSiteGrowMath.Ceiling(k.means, CampBuildMath.GrowCeiling(Math.Max(1, k.pmin), stay), true) > 0 && k.means != CampMeans.Poor;
                    int stage = CampSiteGrowMath.StageAfter(s.stage, Math.Min(CampSiteGrowMath.Hamlet, s.stage + (built ? 1 : 0)), built, k.means);
                    if (built) s.shops.UnionWith(CampSiteGrowMath.Workshops(k.trade));
                    if (stage == 2 && s.stage < 2) settled++;
                    if (stage == CampSiteGrowMath.Hamlet && s.stage < CampSiteGrowMath.Hamlet) hamlets++;
                    sites[took] = (stage, s.holds + 1, s.beds, s.shelter || stage >= 1, s.lies, d + stay, people, s.shops);
                }
                else if (k.standing)
                {
                    int stage = CampSiteGrowMath.StageAfter(-1, k.hut ? 1 : 0, true, k.means);
                    sites.Add((stage, 1, k.pmin + rand.Next(k.pmax - k.pmin + 1), k.hut || rand.NextDouble() < 0.5, lies[rand.NextDouble() < 0.25 ? 0 : rand.NextDouble() < 0.2 ? 1 : rand.NextDouble() < 0.5 ? 2 : 3], d + stay, people, new HashSet<string>()));
                    if (sites.Count > CampGroundMath.MostSites) sites.RemoveAt(0);
                }
            }
        }
        return (after == 0 ? 0f : moved / (float)after, hamlets, settled, came / (float)games);
    }
}
