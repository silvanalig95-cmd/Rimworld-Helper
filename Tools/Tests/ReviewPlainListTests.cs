using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

/// <summary>
/// The review of Rimfolk on a plain mod list (docs/review-plain-modlist.md): the fixes kept. A wish's room plan that only
/// loads with a mod (the guest room's, the sauna's) is named under that mod's MayRequire; a record an epithet counts that
/// isn't the base game's is named under its package's MayRequire; none of the peoples' kinds has weapon or apparel tags
/// that all fall away without their mods (the game reads an empty list as none and dresses the kind from all apparel);
/// the audit, its skip list and its page, run by Tools/checks.sh and clean for the base game alone, each DLC alone and all
/// five; About.xml and the README written for someone with no DLC and no other mod; the installer with no one's own path.
/// </summary>
public static class ReviewPlainListTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Root();
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of a plain mod list: " + what);
        }

        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }

        var files = Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories)
            .Select(f => (file: f, doc: XDocument.Load(f, LoadOptions.SetLineInfo))).ToList();
        string Req(XElement e) => ((string)e.Attribute("MayRequire") ?? (string)e.Attribute("MayRequireAnyOf") ?? "").ToLowerInvariant();
        bool Under(XElement e, string package) => e.AncestorsAndSelf().Any(a => Req(a).Split(',').Select(p => p.Trim()).Contains(package));

        // ================= A room plan that only loads with a mod, named under its MayRequire =================

        var guardedPlans = files.SelectMany(f => f.doc.Root.Elements())
            .Where(d => d.Name.LocalName.EndsWith("RoomTemplateDef") && Req(d).Length > 0 && d.Element("defName") != null)
            .ToDictionary(d => d.Element("defName").Value.Trim(), Req);
        C(guardedPlans.ContainsKey("Council_GuestRoom") && guardedPlans.ContainsKey("Council_Sauna"),
            "the guest room's plan loads only with Hospitality and the sauna's only with Dubs Bad Hygiene");
        // A wish's, an ambition's or an Almanac page's own plan is a RoomTemplateDef field (a room type's variants name theirs
        // as words, looked up silently).
        var named = files.SelectMany(f => f.doc.Root.Elements()
                .Where(d => d.Name.LocalName.EndsWith("WishDef") || d.Name.LocalName.EndsWith("AmbitionDef") || d.Name.LocalName.EndsWith("AlmanacArticleDef"))
                .Elements("template").Select(t => (f.file, t)))
            .Where(x => guardedPlans.ContainsKey(x.t.Value.Trim())).ToList();
        C(named.Count >= 3, "the guest bed, guest room and sauna wishes name those plans (" + named.Count + ")");
        foreach (var (file, t) in named)
            C(Under(t, guardedPlans[t.Value.Trim()]), Path.GetFileName(file) + ": its plan " + t.Value.Trim() + " under the MayRequire its plan loads with (no red error without the mod)");

        // ================= An epithet's records, the base game's or under their package =================

        var catalogue = Catalogue(root);
        bool Core(string type, string def) => catalogue.Any(r => r.type == type && r.def == def && r.mod == "ludeon.rimworld");
        string Package(string type, string def) => catalogue.FirstOrDefault(r => r.type == type && r.def == def).mod;
        var ownRecords = files.SelectMany(f => f.doc.Root.Elements("RecordDef")).Select(d => d.Element("defName")?.Value.Trim()).ToHashSet();
        var records = files.SelectMany(f => f.doc.Root.Elements().Where(d => d.Name.LocalName.EndsWith("EpithetDef")))
            .SelectMany(d => d.Elements("record").Concat(d.Elements("requireNone").Elements("li"))).ToList();
        C(records.Count >= 20, "the epithets' records read (" + records.Count + ")");
        foreach (var r in records)
        {
            string name = r.Value.Trim();
            if (ownRecords.Contains(name) || Core("RecordDef", name)) continue;
            string pkg = Package("RecordDef", name);
            C(pkg != null && Under(r, pkg), "the epithet record " + name + " (" + (pkg ?? "nobody's") + ") under its package's MayRequire");
        }
        var homegrown = files.SelectMany(f => f.doc.Root.Elements()).FirstOrDefault(d => d.Element("defName")?.Value == "Council_Epithet_Homegrown");
        C(homegrown != null && Under(homegrown.Element("record"), "ludeon.rimworld.biotech"), "Homegrown counts its Biotech record only with Biotech");

        // ================= The peoples' kinds never left with an empty weapon or apparel list =================

        var kinds = files.Where(f => f.file.Replace('\\', '/').Contains("/PeopleDefs/"))
            .SelectMany(f => f.doc.Root.Elements("PawnKindDef")).ToList();
        var byName = kinds.Where(k => k.Attribute("Name") != null).ToDictionary(k => (string)k.Attribute("Name"));
        List<XElement> Merged(XElement kind, string field)
        {
            var items = new List<XElement>();
            var seen = new HashSet<XElement>();
            for (var k = kind; k != null && seen.Add(k); k = byName.GetValueOrDefault((string)k.Attribute("ParentName") ?? ""))
            {
                var list = k.Element(field);
                if (list == null) continue;
                items.AddRange(list.Elements("li"));
                if (((string)list.Attribute("Inherit") ?? "").ToLowerInvariant() == "false") break;
            }
            return items;
        }
        int read = 0;
        foreach (var k in kinds.Where(k => (string)k.Attribute("Abstract") != "True"))
        {
            string name = k.Element("defName")?.Value ?? "?";
            foreach (var field in new[] { "weaponTags", "apparelTags" })
            {
                var items = Merged(k, field);
                if (items.Count == 0) continue;
                read++;
                C(items.Any(li => Req(li).Length == 0), name + "'s " + field + " keep one tag without a MayRequire, so the list is never empty without the mods");
            }
        }
        C(read >= 150, "the peoples' kinds' gear lists read (" + read + ")");
        foreach (var name in new[] { "Rimfolk_AshenBanner_Sergeant", "Rimfolk_AshenBanner_Paymaster", "Rimfolk_AshenBanner_Captain", "Rimfolk_KilnGuild_Guard",
                     "Rimfolk_Order_Bowman", "Rimfolk_Pilgrims_Warden" })
        {
            var k = kinds.FirstOrDefault(x => x.Element("defName")?.Value == name);
            C(k != null && Merged(k, "apparelTags").Any(li => li.Value.Trim() == "Rimfolk_Cape" && Req(li).Length == 0)
                       && Merged(k, "apparelRequired").Any(li => li.Value.Trim() == "Apparel_Cape" && Req(li).Length == 0),
                name + " keeps to the cape it wears anyway (Rimfolk_Cape) when its armour mods are missing");
        }
        var keeper = kinds.FirstOrDefault(x => x.Element("defName")?.Value == "Rimfolk_QuietBell_Keeper");
        C(keeper != null && Merged(keeper, "apparelTags").Any(li => li.Value.Trim() == "Robe" && Req(li).Length == 0),
            "the bell-keeper keeps to a robe, its habit, when its accessories mod is missing");
        string gear = File.ReadAllText(Path.Combine(root, "Patches", "Rimfolk_PeoplesGear.xml"));
        C(gear.Contains("<xpath>Defs/ThingDef[defName=\"Apparel_Cape\"]/apparel/tags</xpath>") && gear.Contains("<li>Rimfolk_Cape</li>"),
            "Rimfolk_Cape is the plain cape's alone (Patches/Rimfolk_PeoplesGear.xml)");

        // ================= The audit, its skips and its page =================

        string tools = Path.Combine(root, "Tools");
        string audit = File.Exists(Path.Combine(tools, "plainlist_audit.py")) ? File.ReadAllText(Path.Combine(tools, "plainlist_audit.py")) : "";
        C(audit.Contains("\"--check\"") && audit.Contains("CHECKED_SETS") && audit.Contains("def check_patches") && audit.Contains("def check_defof")
          && audit.Contains("def check_dlc_defof") && audit.Contains("def check_kind_gear") && audit.Contains("def check_textures"),
            "Tools/plainlist_audit.py reads defs, patches, DefOf classes, the game's DLC DefOf fields, the kinds' gear and textures, with --check");
        C(File.Exists(Path.Combine(tools, "plainlist_skips.txt")), "the audit's skip list (Tools/plainlist_skips.txt)");
        C(File.ReadAllText(Path.Combine(tools, "checks.sh")).Contains("python3 Tools/plainlist_audit.py --check"), "Tools/checks.sh runs the audit's check");
        string doc = File.Exists(Path.Combine(root, "docs", "review-plain-modlist.md")) ? File.ReadAllText(Path.Combine(root, "docs", "review-plain-modlist.md")) : "";
        C(doc.Contains("<!-- plainlist_audit: begin -->") && doc.Contains("<!-- plainlist_audit: end -->"), "docs/review-plain-modlist.md holds the audit's generated part");
        foreach (var set in new[] { "core", "royalty", "ideology", "biotech", "anomaly", "odyssey", "all-dlc" })
            C(doc.Contains("| " + set + " | 0 | none |"), "the page says no problem with " + set);

        // ================= What someone else sees: About.xml, the README, the installer =================

        var about = XDocument.Load(Path.Combine(root, "About", "About.xml")).Root;
        var versions = about.Element("supportedVersions")?.Elements("li").Select(e => e.Value.Trim()).ToList() ?? new List<string>();
        C(versions.Contains("1.6") && versions.Contains("1.7"), "About.xml supports 1.6 and 1.7");
        var deps = about.Element("modDependencies")?.Elements("li").Select(e => e.Element("packageId")?.Value.Trim().ToLowerInvariant()).ToList() ?? new List<string>();
        C(deps.SequenceEqual(new[] { "brrainz.harmony" }), "About.xml depends on Harmony alone");
        var after = about.Element("loadAfter")?.Elements("li").Select(e => e.Value.Trim().ToLowerInvariant()).ToList() ?? new List<string>();
        C(after.All(p => p == "brrainz.harmony" || p.StartsWith("ludeon.rimworld")), "About.xml loads after Harmony and the game's packages only (nothing that warns when absent)");
        C(about.Element("loadBefore") == null && about.Element("incompatibleWith") == null, "About.xml names no mod to load before or to clash with");
        string desc = about.Element("description")?.Value ?? "";
        C(desc.Length > 800 && desc.Length < 3000, "About.xml's description is short (" + desc.Length + " characters)");
        C(desc.Contains("[b]") && !desc.Contains("[h1]") && !desc.Contains("[list]") && !desc.Contains("[*]") && !desc.Contains("!") && !desc.Contains("\u2014"),
            "About.xml's description in the game's [b] headings, without the Workshop's markup, exclamation marks or em dashes");
        C(desc.Contains("Harmony") && desc.Contains("No DLC or other mod is needed") && desc.Contains("tribal to spacer"),
            "About.xml's description says what it needs and that it takes every age's form");
        C(!desc.Contains("speaker, marshal, quartermaster, physician and steward") && !desc.Contains("Secrets, vendettas and eulogies"),
            "About.xml's description no longer lists the seats and parts of an earlier month");
        string readme = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(Path.Combine(root, "README.md")), @"\s+", " ");
        C(readme.Contains("It needs Harmony and nothing else") && readme.Contains("`Patches/`") && readme.Contains("Harmony above Rimfolk"),
            "the README names Harmony as the one thing needed, Patches among the folders and Harmony above Rimfolk");
        C(readme.Contains("the painted portraits' library folder (Rimfolk's settings, Portraits) starts empty"),
            "the README says a new computer's portrait library starts empty");
        string install = File.ReadAllText(Path.Combine(root, "Install Rimfolk.bat")), update = File.ReadAllText(Path.Combine(root, "Update Rimfolk.bat"));
        C(install.Contains("set \"MODS=\"\r\n") || install.Contains("set \"MODS=\"\n"), "the installer finds RimWorld itself unless MODS is set by hand");
        foreach (var (name, text) in new[] { ("Install Rimfolk.bat", install), ("Update Rimfolk.bat", update) })
            C(!text.Contains("C:\\Users\\") && !text.Contains("silvanalig95") && !text.Contains("OneDrive") && !text.Contains("claude/"),
                name + " holds no one's own folder, account or branch");
        return n;
    }

    private static string Root()
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        return root;
    }

    private static List<(string type, string def, string mod)> catalogue;

    private static List<(string type, string def, string mod)> Catalogue(string root)
    {
        if (catalogue != null) return catalogue;
        catalogue = new List<(string, string, string)>();
        using var fs = File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz"));
        using var gz = new System.IO.Compression.GZipStream(fs, System.IO.Compression.CompressionMode.Decompress);
        using var rd = new StreamReader(gz);
        rd.ReadLine();
        string line;
        while ((line = rd.ReadLine()) != null)
        {
            var c = line.Split('\t');
            if (c.Length >= 4 && c[2] != "silvanalig.colonycouncil") catalogue.Add((c[0], c[1], c[2]));
        }
        return catalogue;
    }
}
