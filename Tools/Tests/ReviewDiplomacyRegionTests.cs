using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using ColonyCouncil;

/// <summary>
/// The review of diplomacy and the region (docs/review-diplomacy-region.md, Tools/diplomacy_region_audit.py): the bugs
/// found, each kept fixed, and Quiet Wonders' effects where diplomacy shows something on the map. One of the colony's people
/// lent to a town that is gone sets out for home from where its people went (never from no tile, where they were lost); a
/// town is not given up while one of the colony's people stays there; a pact offered with no enemy in common names none;
/// an envoy kept away a whole season is said not to be coming; the signal fire, the race, the match, the winners and the
/// prize, and a friendly band walking in, show Quiet Wonders' effects with the game's own kept as the fallback.
/// </summary>
public static class ReviewDiplomacyRegionTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of diplomacy and the region: " + what);
        }

        string src = Path.Combine(root, "Source", "ColonyCouncil");
        string Code(string rel) => File.ReadAllText(Path.Combine(src, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }
        var keyed = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml"))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"<(CC_[A-Za-z0-9_]+)>(.*?)</\1>", RegexOptions.Singleline))
                keyed[m.Groups[1].Value] = m.Groups[2].Value;
        string Key(string k) => keyed.TryGetValue(k, out var v) ? v : null;

        // ================= Bugs =================

        // ---- One of the colony's people lent to a town that is gone sets out for home from where its people went ----
        // Before: the town given up or razed, the caravan home was made on the colonist's own tile, which a world pawn kept
        // while away doesn't have; a caravan made on no tile is never put on the world map, and the envoy, youth or hostage
        // was lost with it.
        C(EnvoyMath.Homeward(true, true) == HomewardFrom.Town && EnvoyMath.Homeward(true, false) == HomewardFrom.Town,
            "the town still standing: they set out from it, as before");
        C(EnvoyMath.Homeward(false, true) == HomewardFrom.OtherTown, "the town gone: from their hosts' people's nearest town to the home, where its families went");
        C(EnvoyMath.Homeward(false, false) == HomewardFrom.Home, "the town gone and their hosts with no town left: the home itself, home at once");
        var envoys = Code("Diplomacy/EnvoysAbroad.cs");
        var wardsAbroad = Code("Diplomacy/WardsAbroad.cs");
        var tile = Between(envoys, "public static PlanetTile HomewardTile(", "private static");
        C(tile.Contains("EnvoyMath.Homeward(") && tile.Contains("TownFor(people, home)") && tile.Contains("home.Tile") && !tile.Contains(".Tile : p.Tile"),
            "the tile they set out from: the town, else their people's nearest town to the home, else the home's own");
        var envoyHome = Between(envoys, "private static void Home(DiplomacyHome h, EnvoyAbroad a", "private static (ThingDef def, int count) GiftOf(");
        var wardHome = Between(wardsAbroad, "private static void Home(DiplomacyHome h, WardStay w", "private static void Back(");
        foreach (var (what, body) in new[] { ("the colony's envoy", envoyHome), ("its youth or hostage", wardHome) })
        {
            C(body.Contains("HomewardTile(town, f, map, out var fromTown)") && !Regex.IsMatch(body, @"\bp\.Tile\b"),
                what + " sets out from the tile HomewardTile gives, never their own tile");
            C(body.Contains("CaravanMaker.MakeCaravan(new List<Pawn> { p }, Faction.OfPlayer, from, false)"), what + ": the caravan home is made on that tile");
            C(body.Contains("RoadDays(map, fromTown)"), what + ": food for the road from where they set out");
            C(body.Contains("_Homeward_TownGone\"") && body.Contains("_Homeward_TownGoneHome\"") && body.Contains(".Named(\"FROM\")"),
                what + ": the letter says the town is gone and where they set out from, not that their time there is over");
        }
        foreach (var k in new[] { "CC_Envoy_Homeward_TownGone", "CC_Envoy_Homeward_TownGoneHome", "CC_Ward_Homeward_TownGone", "CC_Ward_Homeward_TownGoneHome" })
        {
            var text = Key(k);
            C(text != null && text.Contains("{TOWN}") && text.Contains("{PAWN}") && text.Contains("{PEOPLE}") && (k.EndsWith("Home") || text.Contains("{FROM}")),
                k + " has its words, naming the town gone, who and whose people" + (k.EndsWith("Home") ? "" : ", and where they set out from"));
            C(text != null && !text.Contains("—") && !text.Contains("!") && !Regex.IsMatch(text, @"\b(god|gods)\b", RegexOptions.IgnoreCase) && !Regex.IsMatch(text, @"\bin \d+ (days|hours)\b"),
                k + ": plain words, no em dash, exclamation mark, god or countdown");
        }

        // ---- A town is not given up while one of the colony's people stays there ----
        var diplomacy = Code("Diplomacy/Diplomacy.cs");
        var stays = Between(diplomacy, "public static bool StaysAt(int town)", "}\n        }");
        C(stays.Contains("EnvoysAbroad.StaysAt(town)") && stays.Contains("WardsAbroad.StaysAt(town)"), "the colony's business at a town: its envoy there, its youth or hostage there");
        C(Between(envoys, "public static bool StaysAt(int town)", "public static PlanetTile").Contains("a.stage == EnvoyStage.There"), "the envoy counts while there for the season");
        C(Between(wardsAbroad, "public static bool StaysAt(int town)", "/// <summary>").Contains("There(w)"), "the youth or hostage counts while living there");
        var safe = Between(Code("World/Workers_Situations.cs"), "public static bool Safe(Settlement t)", "private static IEnumerable<Settlement> Candidates(");
        C(safe.Contains("if (Diplomacy.StaysAt(t.ID)) return false;") && safe.IndexOf("Diplomacy.StaysAt", StringComparison.Ordinal) < safe.LastIndexOf("return true;", StringComparison.Ordinal),
            "the giving-up rules (a town given up, a post closed) wait while one of the colony's people stays there, as for a caravan on its way");
        C(Between(Code("World/Region/TradingPost.cs"), "public static bool SafeToClose(Settlement t)", "internal static void Close(").Contains("if (Diplomacy.StaysAt(t.ID)) return false;"),
            "the Empire's own post waits the same way before it closes");

        // ---- A pact offered with no enemy in common names none ----
        // Before: the new head's talk of a trade pact (World/Region/NewHeads.cs) offered it "with someone at war with both".
        var pacts = Code("Diplomacy/Pacts.cs");
        var offer = Between(pacts, "public static void Offer(Faction f, Map home, PactKind k, Faction enemy, Tie renew)", "public static void Accept(");
        C(offer.Contains("enemy != null ? \"CC_Pact_Offer\" : \"CC_Pact_Offer_NoEnemy\""), "an offer without an enemy in common takes its own words");
        C(Key("CC_Pact_Offer_NoEnemy") is string noEnemy && !noEnemy.Contains("{ENEMY}") && noEnemy.Contains("{KIND}") && noEnemy.Contains("{WHO}") && noEnemy.Contains("{PEOPLE}"),
            "its words name who writes, their people and the pact, and no enemy");
        C(Code("World/Region/NewHeads.cs").Contains("Pacts.Offer(f, map, PactKind.Trade, null, null);"), "the steady new head's trade pact is such an offer");
        C(!keyed.ContainsKey("CC_Pact_Offer_NoEnemy_2"), "no variant of the offer without an enemy that could name one");

        // ---- An envoy kept away a whole season is said not to be coming ----
        var envoyStep = Between(Code("Diplomacy/Envoys.cs"), "case EnvoyStage.Coming:", "case EnvoyStage.Staying:");
        var lapsed = Between(envoyStep, "if (now - s.due > EnvoyMath.StayDays * EnvoyMath.DayTicks)", "Arrive(h, s, map);");
        C(lapsed.Contains("Clear(h, s);") && lapsed.Contains("CC_Envoy_Msg_NotComing"), "an agreed envoy kept away by danger a whole season: let go, and the colony hears so");

        // ================= Quiet Wonders where diplomacy shows something on the map =================

        var rows = new List<string[]>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null) rows.Add(line.Split('\t'));
        }
        var flecks = rows.Where(x => x.Length > 3 && x[2] == "choco.quietwonders" && x[0] == "FleckDef" && x[3] == "yes").Select(x => x[1]).ToHashSet();
        foreach (var name in QWDiplomacyMath.All) C(flecks.Contains(name), name + " is one of Quiet Wonders' effects, active in the player's mods");
        C(QWDiplomacyMath.All.All(QuietWondersFxMath.Presets.ContainsKey), "each is made as Quiet Wonders makes it (the shared table)");
        C(!QWDiplomacyMath.All.Any(QuietWondersFxMath.WaterOnly.Contains), "none of them floats only on water");
        var counts = new[] { QWDiplomacyMath.FireThreads, QWDiplomacyMath.FireEmbers, QWDiplomacyMath.StumbleDust, QWDiplomacyMath.ShotDust, QWDiplomacyMath.MissDust,
            QWDiplomacyMath.WinnerSparkles, QWDiplomacyMath.ChampionSparkles, QWDiplomacyMath.PrizeGlints };
        C(counts.All(c => c >= 1 && c <= 10), "every moment shows a handful at most (" + string.Join(", ", counts) + ")");
        C(QWDiplomacyMath.Sparkles(true) > QWDiplomacyMath.Sparkles(false) && QWDiplomacyMath.Sparkles(false) > 0, "more sparkles for the feast's champion than for a contest's winner");
        C(QWDiplomacyMath.ShotPuffs(false) > QWDiplomacyMath.ShotPuffs(true) && QWDiplomacyMath.ShotPuffs(true) > 0, "a little more dust for a shot that misses the mark");

        var qw = Code("Diplomacy/QWDiplomacy.cs");
        C(Regex.Matches(qw, @"if \(!QuietWondersFx\.On").Count == 5, "each of its five moments shows nothing new without Quiet Wonders or with its setting off");
        C(Regex.Matches(qw, @"CouncilLog\.ErrorOnce\(").Count == 5, "each moment is kept from breaking the game's tick");
        C(!Regex.IsMatch(qw, @"\b(Gods?|God[A-Z]\w*)\b") && !qw.Contains("Speech.Say") && !qw.Contains("Tell."), "no god, no words: only what shows on the map");
        C(qw.Contains("VisualTouches.Wet(p.Map)") && qw.Contains("VisualTouches.Dusty(map, at)"), "no dust kicked up in the rain, the snow or on water");
        bool Before(string text, string first, string then) =>
            text.Contains(first) && text.Contains(then) && text.IndexOf(first, StringComparison.Ordinal) < text.IndexOf(then, text.IndexOf(first, StringComparison.Ordinal), StringComparison.Ordinal);
        var fire = Code("Diplomacy/PactCalls.cs");
        C(fire.Contains("if (QWDiplomacy.SignalFire(pawn.Map, at) == 0) FleckMaker.ThrowSmoke(at.ToVector3Shifted(), pawn.Map, 2.5f);"),
            "the signal fire by the gate: Quiet Wonders' smoke and embers, else the game's smoke as before");
        var lord = Code("Diplomacy/FeastLord.cs");
        C(lord.Contains("if (!QWDiplomacy.Stumble(pawn)) FleckMaker.ThrowDustPuff(pawn.Position, pawn.Map, 1f);"), "a runner going down at the race's turn: its dust, else the game's puff");
        C(lord.Contains("if (!QWDiplomacy.ShotLands(map, at, hit)) FleckMaker.ThrowDustPuff(at, map, hit ? 0.6f : 0.9f);") && lord.Contains("FleckMaker.Static(at, map, FleckDefOf.ShotHit_Dirt)"),
            "a shot of the match landing: its dust, else the game's puff; the game's hit mark kept either way");
        var feasts = Code("Diplomacy/Feasts.cs");
        C(Before(Between(feasts, "private static void Record(GuestFeast p, Map map, FeastResult r)", "private static void StartFeast("), "Diplomacy.Write(DiplomacyMath.Contest", "QWDiplomacy.Won(r.winner, false);"),
            "a contest won: sparkles round the winner as it is written");
        C(Before(Between(feasts, "private static void Winners(GuestFeast p, Map map)", "private static Pawn PrizeCarrier("), "p.champion = champ;", "QWDiplomacy.Won(champ, true);"),
            "the feast's champion named: more sparkles round them");
        C(Before(Between(feasts, "public static void PrizeHanded(Pawn carrier, Pawn champ)", "// ================= The night"), "if (carried == null) return;", "QWDiplomacy.PrizeHanded(carrier, champ);"),
            "the prize handed over: a glint where it changes hands, only when it was");
        C(Before(Between(pacts, "public static bool Arrive(Faction f, Map home, Faction enemy", "private static void Write("), "band.called = called;", "VisualTouches.BandArrives(home, pawns);"),
            "a pact's band, a liege's or a vassal's walking in raises the road's dust, as a warlord's does (Quiet Wonders' where it is on, else the game's)");

        // ---- The audit that found them, for the next review ----
        var audit = Path.Combine(root, "Tools", "diplomacy_region_audit.py");
        C(File.Exists(audit) && File.ReadAllText(audit).Contains("def road()") && File.ReadAllText(audit).Contains("def families("),
            "the diplomacy and region audit is there for the next review (keys, key families, answers, the road home, Quiet Wonders)");
        var doc = Path.Combine(root, "docs", "review-diplomacy-region.md");
        C(File.Exists(doc) && File.ReadAllText(doc).Contains("<!-- diplomacy_region_audit: start -->"), "the review's notes, with the audit's part between its markers");

        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }
}
