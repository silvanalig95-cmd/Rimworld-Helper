using System.IO.Compression;
using ColonyCouncil;

/// <summary>
/// The giving day's gifts from the full mod pool (docs/content-B2-proposals.md R1; LifeVariety/LifeVarietyMath.cs
/// GivingMath.Names, GivingDay.cs): every name is a ThingDef in the player's catalogue (docs/player-mods/defs.tsv.gz) under
/// the mod named here, switched on in their game, except Vanilla Christmas Expanded's festive things (in their list, off
/// for now); the festive first, the game's beer last, the old ages and the modern each in their own order; a small carving
/// in a toy's place when the game has no toys.
/// </summary>
public static class GivingGiftTests
{
    /// <summary>Each name and the mod (package id) that adds it, as the catalogue has it.</summary>
    private static readonly Dictionary<string, string> From = new Dictionary<string, string>
    {
        ["VCE_Toy_Wooden"] = Christmas, ["VCE_Toy_Cloth"] = Christmas, ["VCE_Toy_Metal"] = Christmas,
        ["VCE_Gingerbread"] = Christmas, ["VCE_MilkAndCookies"] = Christmas, ["VCE_Apparel_WarmHat"] = Christmas, ["VCE_Apparel_WarmJacket"] = Christmas,
        ["VCE_Eggnog"] = Christmas, ["VCE_HotCocoa"] = Christmas,
        ["VFEM2_Sweetroll"] = "oskarpotocki.vfe.medieval2", ["VFEM2_Honey"] = "oskarpotocki.vfe.medieval2", ["VFEM2_Mead"] = "oskarpotocki.vfe.medieval2",
        ["VFEM2_Wine"] = "oskarpotocki.vfe.medieval2",
        ["RB_TastyHoney"] = "sarg.rimbees", ["RB_BaseHoney"] = "sarg.rimbees", ["RB_HoneyedIcePop"] = "sarg.rimbees", ["RB_Mead"] = "sarg.rimbees",
        ["AC_Jam"] = "sarg.alphacrafts", ["AC_SaltedCaramel"] = "sarg.alphacrafts", ["AC_BeetKvass"] = "sarg.alphacrafts", ["AC_ChocolateLiquor"] = "sarg.alphacrafts",
        ["AC_CoffeeLiquor"] = "sarg.alphacrafts", ["AC_Sake"] = "sarg.alphacrafts",
        ["VCE_GourmetDessert"] = "vanillaexpanded.vcooke", ["VCE_LavishDessert"] = "vanillaexpanded.vcooke", ["VCE_FineDessert"] = "vanillaexpanded.vcooke",
        ["VCE_SimpleDessert"] = "vanillaexpanded.vcooke",
        ["VBE_Cider"] = "vanillaexpanded.vbrewe", ["VBE_Whiskey"] = "vanillaexpanded.vbrewe", ["VBE_DoubleWhiskey"] = "vanillaexpanded.vbrewe",
        ["VIEHAR_Apparel_Headscarf"] = "vanillaexpanded.viehar", ["VAE_Headgear_Scarf"] = "vanillaexpanded.vappe", ["VAE_Handwear_Gloves"] = "vanillaexpanded.vappe",
        ["Apparel_Tailcap"] = "ludeon.rimworld.ideology", ["Apparel_Flophat"] = "ludeon.rimworld.ideology",
        ["Apparel_Tuque"] = "ludeon.rimworld", ["Chocolate"] = "ludeon.rimworld", ["Beer"] = "ludeon.rimworld", ["Novel"] = "ludeon.rimworld",
        ["TextBook"] = "ludeon.rimworld", ["Schematic"] = "ludeon.rimworld", ["SculptureSmall"] = "ludeon.rimworld",
    };

    private const string Christmas = "ve.vanillachristmasexpanded";

    public static int Run(string root, Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the giving day's gifts: " + what);
        }

        var kinds = new[] { GiftKind.Toy, GiftKind.Sweet, GiftKind.Warm, GiftKind.Book, GiftKind.Drink };
        var all = new HashSet<string>();
        foreach (var k in kinds)
        foreach (bool old in new[] { true, false })
            foreach (var name in GivingMath.Names(k, old))
                if (name != GivingMath.AnyCup) all.Add(name);

        // ---------------- Every name in the player's catalogue, under its mod ----------------

        var table = Path.Combine(root, "docs", "player-mods", "defs.tsv.gz");
        C(File.Exists(table), "the catalogue of defs is there");
        var things = new Dictionary<string, List<(string mod, bool active)>>();
        if (File.Exists(table))
        {
            using var gz = new GZipStream(File.OpenRead(table), CompressionMode.Decompress);
            using var r = new StreamReader(gz);
            r.ReadLine();
            string line;
            while ((line = r.ReadLine()) != null)
            {
                var cells = line.Split('\t');
                if (cells.Length < 4 || cells[0] != "ThingDef") continue;
                if (!things.TryGetValue(cells[1], out var list)) things[cells[1]] = list = new List<(string, bool)>();
                list.Add((cells[2], cells[3] == "yes"));
            }
        }
        foreach (var name in all.Concat(new[] { "SculptureSmall" }))
        {
            C(From.TryGetValue(name, out var mod), name + " says which mod adds it");
            if (mod == null || !things.TryGetValue(name, out var hits))
            {
                C(false, name + " is a ThingDef in the player's catalogue");
                continue;
            }
            C(hits.Any(h => h.mod == mod), name + " is added by " + mod);
            // Vanilla Christmas Expanded's are kept though it is off in the player's game; every other is switched on.
            if (mod != Christmas) C(hits.Any(h => h.mod == mod && h.active), name + " is switched on in the player's game");
        }

        // ---------------- The order ----------------

        foreach (bool old in new[] { true, false })
        {
            string age = old ? "the old ages" : "the modern ages";
            var sweets = GivingMath.Names(GiftKind.Sweet, old);
            var warm = GivingMath.Names(GiftKind.Warm, old);
            var drinks = GivingMath.Names(GiftKind.Drink, old);
            C(sweets.Take(GivingMath.FestiveSweets.Length).SequenceEqual(GivingMath.FestiveSweets) && warm.Take(GivingMath.FestiveWarm.Length).SequenceEqual(GivingMath.FestiveWarm)
              && drinks.Take(GivingMath.FestiveDrinks.Length).SequenceEqual(GivingMath.FestiveDrinks), age + ": the festive things first, when the mod is on");
            C(drinks.Last() == "Beer" && drinks.Contains(GivingMath.AnyCup), age + ": a coffee or tea among the drinks, the game's beer last");
            C(sweets.Contains("Chocolate") && warm.Contains("Apparel_Tuque") && GivingMath.Names(GiftKind.Book, old).Contains("Novel"), age + ": the game's own among them, so there is always a fallback");
            foreach (var k in kinds)
                C(GivingMath.Names(k, old).Distinct().Count() == GivingMath.Names(k, old).Count, age + ": no name twice for " + k);
            C(sweets.Count(s => !s.StartsWith("VCE_Gingerbread") && !s.StartsWith("VCE_MilkAndCookies") && s != "Chocolate") >= 4, age + ": more sweets from the player's mods than chocolate");
        }
        var oldDrinks = GivingMath.Names(GiftKind.Drink, true);
        var newDrinks = GivingMath.Names(GiftKind.Drink, false);
        C(oldDrinks.IndexOf("VFEM2_Mead") < oldDrinks.IndexOf(GivingMath.AnyCup) && newDrinks.IndexOf(GivingMath.AnyCup) < newDrinks.IndexOf("VFEM2_Mead"),
            "mead before a cup of tea in the old ages, coffee or tea first in the modern");
        var oldSweets = GivingMath.Names(GiftKind.Sweet, true);
        var newSweets = GivingMath.Names(GiftKind.Sweet, false);
        C(oldSweets.IndexOf("VFEM2_Sweetroll") < oldSweets.IndexOf("Chocolate") && newSweets.IndexOf("Chocolate") < newSweets.IndexOf("VFEM2_Sweetroll"),
            "a sweetroll before chocolate in the old ages, chocolate first in the modern");
        C(GivingMath.Names(GiftKind.Toy, true).SequenceEqual(GivingMath.ToyNames) && GivingMath.Names(GiftKind.Carving, true).Count == 0, "toys by name; a carving by what it is");

        // ---------------- A carving in a toy's place ----------------

        var noToys = GivingMath.Order(true, false, false, false, false);
        C(noToys[0] == GiftKind.Carving && !noToys.Contains(GiftKind.Toy) && noToys.Count(k => k == GiftKind.Carving) == 1, "no toys in the game: a small carving in the toy's place for a child");
        C(GivingMath.Order(true, false, false, false)[0] == GiftKind.Toy && GivingMath.Order(true, false, false, false).Last() == GiftKind.Carving, "with toys, a toy first and a carving last");
        C(GivingMath.Order(true, true, false, true, false).IndexOf(GiftKind.Drink) < 0 && GivingMath.Order(false, false, false, false, false).IndexOf(GiftKind.Drink) < 0,
            "never a drink for a child or for someone who may not drink");

        // ---------------- The seams ----------------

        string src = Path.Combine(root, "Source", "ColonyCouncil", "LifeVariety");
        string day = File.ReadAllText(Path.Combine(src, "GivingDay.cs")), toy = File.ReadAllText(Path.Combine(src, "ToyWish.cs"));
        C(day.Contains("GivingMath.Names(k, oldAge)") && day.Contains("bool oldAge = Avail.IsPreIndustrial;") && day.Contains("GetNamedSilentFail(name)"),
            "the giving day looks the names up softly, in its age's order");
        C(day.Contains("name == GivingMath.AnyCup") && day.Contains("LifeNewTracker.IsCup(x.def)"), "a coffee or tea of any mod's where the list says so");
        C(day.Contains("Beliefs.MindsDrug(to, t.def, false)") && day.Contains("ap.WornByCorpse"), "a drink only for one who may have it; nothing taken from the dead");
        C(day.Contains("GivingMath.Order(child, winter && bareHead, reader, mayDrink, toys)") && day.Contains("WishWorker_Toy.Toys.Count > 0"), "the toy wish's toys, or a carving in their place");
        C(toy.Contains("GivingMath.ToyNames") && !toy.Contains("\"VCE_Toy_Wooden\""), "the toy wish shares the giving day's toys");
        return n;
    }
}
