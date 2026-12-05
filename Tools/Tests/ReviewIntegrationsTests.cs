using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

/// <summary>
/// The review of Rimfolk's integrations with other mods (docs/review-integrations.md): the fixes kept. Every def an
/// enabled mod's integration reads by name is in the player's active mods (the catalogue, corrected so an unused mod
/// loaded after never stands for an enabled one); Colony Manager's jobs read without the ambiguous lookup that turned the
/// bridge off in the player's game; Vanilla Trading Expanded's unreckoned trades read under either name; every mod's hook
/// stands down with its reason when the mod isn't loaded, and none is patched without it; each integrated mod the player
/// has enabled is in the registry, with its parts read in the self-check and on the compatibility page; the guest's market
/// reach asks the colony's own pawns nothing; Quiet Wonders where coins land at a stall and a guest offers thanks.
/// </summary>
public static class ReviewIntegrationsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the integrations: " + what);
        }

        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string integ = Path.Combine(root, "Source", "ColonyCouncil", "Integrations");
        string Code(string rel) => File.ReadAllText(Path.Combine(integ, rel));
        string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, StringComparison.Ordinal);
            if (a < 0) return "";
            int b = text.IndexOf(to, a + from.Length, StringComparison.Ordinal);
            return b < 0 ? text.Substring(a) : text.Substring(a, b - a);
        }

        var rows = Catalogue(root);
        var byName = new Dictionary<string, List<(string type, string mod, bool active)>>();
        foreach (var r in rows)
        {
            if (!byName.TryGetValue(r.def, out var l)) byName[r.def] = l = new List<(string, string, bool)>();
            l.Add((r.type, r.mod, r.active));
        }
        bool ActiveIn(string def, string mod, string type = null) =>
            byName.TryGetValue(def, out var l) && l.Any(x => x.active && x.mod == mod && (type == null || x.type == type));

        // ================= The catalogue: an unused mod never stands for an enabled one =================

        string pool = File.ReadAllText(Path.Combine(root, "Tools", "mod_pool.py"));
        C(pool.Contains("if key not in every or every[key][1] != \"yes\" or row[1] == \"yes\":"),
            "the full table of defs keeps an enabled mod's def over an unused mod's of the same name loaded after it, as the tables do");
        foreach (var job in new[] { "Mount", "Mounted", "Dismount", "WaitForRider" })
            C(ActiveIn(job, "memegoddess.giddyup", "JobDef"), "Giddy-Up 2 - Continued's own JobDef " + job + " in the catalogue, not the unused fork's");
        C(ActiveIn("Pila", "ludeon.rimworld", "ThingDef") && ActiveIn("Shell_HighExplosive", "ludeon.rimworld", "ThingDef"),
            "the game's own pila and shells are the game's in the catalogue, not the unused Combat Extended's");
        C(!rows.Any(r => r.mod == "owlchemist.giddyup" && r.active), "the unused Giddy-Up 2 Forked is read as not enabled");

        // ================= Every def an enabled mod's integration reads by name is in the player's mods =================

        // (file, def name as the code writes it, the mod that adds it, its type).
        var named = new (string file, string def, string mod, string type)[]
        {
            ("GiddyUpMounts.cs", "Mount", "memegoddess.giddyup", "JobDef"), ("GiddyUpMounts.cs", "Mounted", "memegoddess.giddyup", "JobDef"),
            ("GiddyUpMounts.cs", "Dismount", "memegoddess.giddyup", "JobDef"), ("GiddyUpMounts.cs", "WaitForRider", "memegoddess.giddyup", "JobDef"),
            ("ColonyManagerBridge.cs", "Managing", "heaven.colonymanagerfork", "WorkTypeDef"),
            ("MedicalTriage.cs", "TransferPatientToBed", "konstantynopolitaneczka.movethepatient", "JobDef"),
            ("GuestWill.cs", "RecruitRelationshipDamage", "orion.hospitality", "StatDef"), ("GuestWill.cs", "ForcedRecruitRelationshipDamage", "orion.hospitality", "StatDef"),
            ("ModMemory.cs", "VisitBetterThanExpected", "orion.hospitality", "HistoryEventDef"), ("ModMemory.cs", "VisitWorseThanExpected", "orion.hospitality", "HistoryEventDef"),
            ("ModMemory.cs", "VFEC_GainedFavor", "oskarpotocki.vfe.classical", "HistoryEventDef"),
            ("RimMarketSale.cs", "RimMarket_BoughtAtMarket", "forti.rimmarket", "ThoughtDef"),
            ("ForbiddenPassions.cs", "AS_ForbiddenPassion", "sarg.alphaskills", "PassionDef"), ("ForbiddenPassions.cs", "AS_ForbiddenPassion", "sarg.alphaskills", "HediffDef"),
            ("BeforeWork.cs", "AS_DrunkenPassion", "sarg.alphaskills", "PassionDef"), ("BeforeWork.cs", "AS_StonedPassion", "sarg.alphaskills", "PassionDef"),
            ("CoveredLooks.cs", "AG_Disgust", "sarg.alphagenes", "ThoughtDef"), ("CoveredLooks.cs", "AG_Awe", "sarg.alphagenes", "ThoughtDef"),
            ("Hygiene.cs", "Hygiene", "dubwise.dubsbadhygiene", "NeedDef"), ("Hygiene.cs", "Bladder", "dubwise.dubsbadhygiene", "NeedDef"),
            ("Cuisine.cs", "VCE_AteFineGrill", "vanillaexpanded.vcooke", "ThoughtDef"), ("Cuisine.cs", "VCE_AteLavishGrill", "vanillaexpanded.vcooke", "ThoughtDef"),
            ("Cuisine.cs", "VCE_AteGourmetGrill", "vanillaexpanded.vcooke", "ThoughtDef"), ("Cuisine.cs", "VCE_AteGourmetMeal", "vanillaexpanded.vcooke", "ThoughtDef"),
            ("SocialInteractions.cs", "VSIE_Teaching", "vanillaexpanded.vanillasocialinteractionsexpanded", "InteractionDef"),
            ("SocialInteractions.cs", "VSIE_Vent", "vanillaexpanded.vanillasocialinteractionsexpanded", "InteractionDef"),
            ("SocialInteractions.cs", "VSIE_BestFriend", "vanillaexpanded.vanillasocialinteractionsexpanded", "PawnRelationDef"),
            ("SocialInteractions.cs", "VSIE_SavedMeFromRaiders", "vanillaexpanded.vanillasocialinteractionsexpanded", "TaleDef"),
        };
        foreach (var x in named)
        {
            C(Code(x.file).Contains("\"" + x.def + "\""), x.file + " reads " + x.def + " by name");
            C(ActiveIn(x.def, x.mod, x.type), x.def + " (" + x.type + ") is in " + x.mod + ", enabled in the player's mods");
        }

        // Every literal the integrations look up by name is in the game, a DLC, Rimfolk or a mod the player has subscribed
        // to; the few for mods the player doesn't have are named here, with their mod.
        var notSubscribed = new Dictionary<string, string>
        {
            ["Pluviophile"] = "Weather is kinda cozy", ["LightningRod"] = "SS Lightning Rod", ["LightningRodBasic"] = "SS Lightning Rod"
        };
        var lookup = new Regex("(?:GetNamedSilentFail|GetNamed)\\s*\\(\\s*\"([^\"]+)\"");
        // Rimfolk's own defs as they stand in this repository (the catalogue holds the copy in the player's last mod list,
        // without the newest).
        var ownDefs = new HashSet<string>(StringComparer.Ordinal);
        var defName = new Regex("<defName>([^<]+)</defName>");
        foreach (var xml in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
            foreach (Match m in defName.Matches(File.ReadAllText(xml)))
                ownDefs.Add(m.Groups[1].Value.Trim());
        var missing = new List<string>();
        foreach (var f in Directory.GetFiles(integ, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in lookup.Matches(File.ReadAllText(f)))
            {
                string def = m.Groups[1].Value;
                if (!byName.ContainsKey(def) && !ownDefs.Contains(def) && !notSubscribed.ContainsKey(def)) missing.Add(Path.GetFileName(f) + ": " + def);
            }
        C(missing.Count == 0, "every def an integration looks up by name is in the game, Rimfolk or the player's mods" + (missing.Count > 0 ? ": not " + string.Join(", ", missing) : ""));
        foreach (var kv in notSubscribed)
            C(!byName.ContainsKey(kv.Key) && Code("WeatherMods.cs").Contains("\"" + kv.Key + "\""), kv.Key + " is " + kv.Value + "'s, a mod the player doesn't have, read softly");

        // ================= Colony Manager: no ambiguous lookup turns the bridge off =================

        var manager = Code("ColonyManagerBridge.cs");
        var look = Between(manager, "private static void Look()", "public static bool Present");
        C(!Regex.IsMatch(look, "\\.GetProperty\\(\"") && !Regex.IsMatch(look, "\\.GetField\\(\""),
            "Colony Manager's members are found from the type down to the nearest base that declares them, never by Type.GetProperty (AmbiguousMatchException in the player's log)");
        var members = Code("ModMembers.cs");
        C(manager.Contains("=> ModMembers.Prop(t, name);") && manager.Contains("=> ModMembers.Field(t, name);")
          && members.Contains("AccessTools.Property(t, name)") && members.Contains("AccessTools.Field(t, name)"),
            "each member on its own, through Harmony's lookup that takes the nearest declaration");
        C(Between(members, "public static PropertyInfo Prop", "public static FieldInfo Field").Contains("catch (Exception)")
          && Between(members, "public static FieldInfo Field", "\n    }\n").Contains("catch (Exception)"),
            "a member that can't be found leaves only that member out");
        C(Code("Outposts.cs").Contains("ModMembers.Prop(type, \"AllPawns\")"), "an outpost's occupants read the same way, never ambiguously");
        C(look.Contains("stackField = stackProp == null ? Fld(managerType, \"JobStack\") : null;") && manager.Contains("ReadField<object>(stackField, manager, null)"),
            "its job stack read as a property or a field");
        C(Between(manager, "private static object TriggerOf", "private static string KindOf").Contains("GetProperty(\"Trigger\", D)"),
            "a job's own trigger read as a field or a property");

        // ================= Vanilla Trading Expanded: the colony's unreckoned trades under either name =================

        var vte = Code("VanillaTrading.cs");
        C(vte.Contains("\"thingsAffectedBySoldPurchasedMarketValue\", \"playerTransactionsBySoldPurchasedMarketValue\"")
          && vte.Contains("f.FieldType != typeof(Dictionary<ThingDef, float>)"),
            "the trades it hasn't reckoned yet read under the name read when built or the name the save keeps them under, the type checked");

        // ================= Hooks: patched only with their mod, standing down with the reason without it =================

        // The attribute to the end of its line (one may hold "new[] { ... }"), any more attribute lines, then the class.
        var classRe = new Regex("\\[HarmonyPatch[^\\n]*\\n(?:[ \\t]*\\[[^\\n]*\\n)*[ \\t]*public static class (\\w+)");
        var lacking = new List<string>();
        foreach (var f in Directory.GetFiles(integ, "*.cs", SearchOption.AllDirectories))
        {
            var s = File.ReadAllText(f);
            foreach (Match m in classRe.Matches(s))
            {
                int start = m.Index + m.Length;
                var next = classRe.Match(s, start);
                string body = next.Success ? s.Substring(start, next.Index - start) : s.Substring(start);
                if (body.Contains("Prepare()") && !body.Contains("StandsDownWhy")) lacking.Add(m.Groups[1].Value);
            }
        }
        C(lacking.Count == 0, "every hook of the integrations with a Prepare says why it stands down (the self-check lists it as standing down, not as failed)"
                              + (lacking.Count > 0 ? ": not " + string.Join(", ", lacking) : ""));
        var stall = Code("RimMarketStall.cs");
        C(Between(stall, "public static class Patch_MarketStallWindow", "public static void Prefix").Contains("public static bool Prepare() => ModsConfig.IsActive(RimMarketStall.PackageId);"),
            "RimMarket's sales table hook on the window stack is patched only with RimMarket");
        C(Between(Code("InvitedGuests.cs"), "public static class Patch_InvitedGuestHarmed", "public static void Postfix").Contains("public static bool Prepare() => People.ModActive(Guests.Mod);"),
            "the invited guests' harm hook on every lord is patched only with Hospitality");
        foreach (var (file, cls, reason) in new[]
                 {
                     ("GuestWill.cs", "Patch_GuestWillAdopt", "Hospitality isn't loaded"), ("MarketGuests.cs", "Patch_MarketGuestsReach", "RimMarket and Hospitality aren't both loaded"),
                     ("World/TerritoriesAdapter.cs", "Patch_WorldTaken", "Faction Territories and Vassalage isn't loaded"),
                     ("World/FactionalWarAdapter.cs", "Patch_WorldBattle", "[SR]Factional War isn't loaded"), ("MedicalTriage.cs", "Patch_TriageFindBedFor", "Move the Patient isn't loaded"),
                     ("BeforeWork.cs", "Patch_BeforeWork", "Alpha Skills isn't loaded"), ("PokeWorldTaming.cs", "Patch_PokemonTameChance", "PokéWorld isn't loaded"),
                     ("MagicGolems.cs", "Patch_MagicGolemTick", "A RimWorld of Magic isn't loaded")
                 })
            C(Between(Code(file), "public static class " + cls, "\n    }\n").Contains("? \"\" : \"" + reason + "\""), cls + " stands down saying \"" + reason + "\" without its mod");

        // ================= The market's guests: the colony's own failed reaches ask nothing more =================

        var reach = Between(Code("MarketGuests.cs"), "public static class Patch_MarketGuestsReach", "\n    }\n");
        int facCheck = reach.IndexOf("p.Faction.IsPlayer", StringComparison.Ordinal), atStall = reach.IndexOf("MarketGuests.AtStall(", StringComparison.Ordinal);
        C(facCheck > 0 && atStall > facCheck, "a failed reach of the colony's own pawns stops before the stalls are looked at (most of them)");

        // ================= The registry: every enabled mod with an integration, its parts read =================

        var support = XDocument.Load(Path.Combine(root, "Defs", "IntegrationDefs", "Council_Mods_Support.xml"));
        var defs = support.Root.Elements("ColonyCouncil.ModSupportDef").Select(e => new
        {
            name = (string)e.Element("defName"),
            ids = e.Element("packageIds")?.Elements("li").Select(x => ((string)x).Trim()).ToList() ?? new List<string>(),
            code = (string)e.Element("code") == "true",
            live = (string)e.Element("live"),
            what = (string)e.Element("what") ?? ""
        }).ToList();
        C(defs.Select(d => d.name).Distinct().Count() == defs.Count, "every registry entry has a name of its own (Vanilla Traits and Vanilla Trading Expanded apart)");
        var enabled = new[]
        {
            "orion.hospitality", "forti.rimmarket", "memegoddess.giddyup", "heaven.colonymanagerfork", "jaxe.rimhud", "memegoddess.smartmedicine",
            "konstantynopolitaneczka.movethepatient", "vanillaexpanded.vanillatradingexpanded", "vanillaexpanded.vcooke", "dubwise.dubsbadhygiene",
            "vanillaexpanded.outposts", "sarg.alphaskills", "sarg.alphagenes", "andromeda.niceinventorytab", "oskarpotocki.vfe.empire", "s1.cleaningareatemp",
            "falconne.bwm", "vanillaexpanded.skills", "vanillaexpanded.vanillasocialinteractionsexpanded", "jaeger972.factionterritories",
            "sr.modrimworld.factionalwarcontinued", "ionfrigate12345.diplomaticmarriageplus", "mlie.foodalert", "astryl.dynamicatmosphere"
        };
        // A package id may be subscribed twice (two copies of A RimWorld of Magic): enabled if either copy is.
        var modsTsv = File.ReadAllLines(Path.Combine(root, "docs", "player-mods", "mods.tsv")).Skip(1).Select(l => l.Split('\t'))
            .Where(c => c.Length > 3).GroupBy(c => c[0].ToLowerInvariant()).ToDictionary(g => g.Key, g => g.Any(c => c[3] == "yes"));
        foreach (var id in enabled)
        {
            var d = defs.FirstOrDefault(x => x.ids.Contains(id));
            C(d != null && d.code, id + " is in the registry as read in code (the self-check and the compatibility page list it)");
            // Dynamic Atmosphere came into the player's list after the catalogue was built (in the save of 29 November 2026).
            if (id != "astryl.dynamicatmosphere") C(modsTsv.TryGetValue(id, out bool on) && on, id + " is enabled in the player's mod list");
        }
        var modSupport = Code("ModSupport.cs");
        var parts = Between(modSupport, "public static List<(string part, bool ok)> Parts(string live)", "private static List<string> NotRead");
        var single = new[] { "expertise", "vsie", "pokeworld", "foodalert" };
        foreach (var d in defs.Where(x => !string.IsNullOrEmpty(x.live)))
            C(parts.Contains("case \"" + d.live + "\":") || single.Contains(d.live), d.name + "'s reading \"" + d.live + "\" is one the self-check knows");
        foreach (Match m in Regex.Matches(parts, "case \"(\\w+)\":"))
            C(defs.Any(d => d.live == m.Groups[1].Value), "the reading \"" + m.Groups[1].Value + "\" belongs to a mod in the registry");
        var patchClasses = new HashSet<string>();
        foreach (var f in Directory.GetFiles(integ, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in classRe.Matches(File.ReadAllText(f)))
                patchClasses.Add(m.Groups[1].Value);
        foreach (Match m in Regex.Matches(parts, "Hooked\\(\"(\\w+)\"\\)"))
            C(patchClasses.Contains(m.Groups[1].Value), "the reading's hook " + m.Groups[1].Value + " is one of the integrations' hooks");
        C(!parts.Contains("case \"hospitality\": return Guests.CanAdopt"), "Hospitality read in all its parts, not only taking a guest in");
        C(modSupport.Contains("CC_PM_Compat_PartNotRead") && File.ReadAllText(Path.Combine(root, "Languages", "English", "Keyed", "Rimfolk_Integrations_Wider.xml"))
            .Contains("<CC_PM_Compat_PartNotRead>found, but Rimfolk couldn't read {0}"), "the compatibility page names the parts it couldn't read");
        var reworded = new[]
        {
            "Council_Support_Hospitality", "Council_Support_GiddyUp", "Council_Support_AlphaSkills", "Council_Support_AlphaGenes", "Council_Support_VFEEmpire",
            "Council_Support_RimMarket", "Council_Support_ColonyManager", "Council_Support_VTradingE","Council_Support_NiceInventoryTab", "Council_Support_BetterWorkbenches",
            "Council_Support_CleaningArea", "Council_Support_FactionTerritories", "Council_Support_FactionalWar", "Council_Support_DiplomaticMarriage",
            "Council_Support_DynamicAtmosphere"
        };
        foreach (var name in reworded)
        {
            var d = defs.FirstOrDefault(x => x.name == name);
            C(d != null && d.what.Length > 0 && !d.what.Contains("—") && !d.what.Contains("!"), name + " says what Rimfolk does, without an em dash or exclamation mark");
        }
        C(defs.First(d => d.name == "Council_Support_GiddyUp").what.Contains("rides out to work far from home"), "the registry tells Giddy-Up's riding out");
        C(defs.First(d => d.name == "Council_Support_Hospitality").what.Contains("guests help with the work they love"), "the registry tells the guests helping out");

        // ================= Quiet Wonders where something shows on the map =================

        var sale = Between(Code("RimMarketSale.cs"), "public static void BoughtTouches", "private static void Also");
        C(sale.Contains("QuietWondersFx.Scatter(stall.Map, QWPMath.Glint") && sale.Contains("silverDrop.PlayOneShot"),
            "the coins glint on a stall's counter at a sale with Quiet Wonders, the sound and the price over the head as before");
        var thanks = Between(Code("GuestHelp.cs"), "private static void Thanks(", "History.Add(\"guestHelp:thanks\"");
        C(thanks.Contains("QuietWondersFx.Scatter(g.Map, QWPMath.Sparkle"), "a guest offering a day of work in thanks has warm sparkles over them with Quiet Wonders");

        // ================= The notes =================

        string doc = Path.Combine(root, "docs", "review-integrations.md");
        C(File.Exists(doc), "the notes: docs/review-integrations.md");
        if (File.Exists(doc))
        {
            var text = File.ReadAllText(doc);
            foreach (var name in new[] { "Hospitality", "RimMarket", "Giddy-Up", "Colony Manager", "RimHUD", "Smart Medicine", "Vanilla Trading Expanded", "Dubs Bad Hygiene",
                                         "Nice Inventory Tab", "Faction Territories", "Dynamic Atmosphere", "AmbiguousMatchException" })
                C(text.Contains(name), "the notes cover " + name);
        }
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }

    private static List<(string type, string def, string mod, bool active)> catalogue;

    private static List<(string type, string def, string mod, bool active)> Catalogue(string root)
    {
        if (catalogue != null) return catalogue;
        catalogue = new List<(string, string, string, bool)>();
        using var fs = File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz"));
        using var gz = new System.IO.Compression.GZipStream(fs, System.IO.Compression.CompressionMode.Decompress);
        using var rd = new StreamReader(gz);
        rd.ReadLine();
        string line;
        while ((line = rd.ReadLine()) != null)
        {
            var c = line.Split('\t');
            if (c.Length >= 4) catalogue.Add((c[0], c[1], c[2], c[3] == "yes"));
        }
        return catalogue;
    }
}
