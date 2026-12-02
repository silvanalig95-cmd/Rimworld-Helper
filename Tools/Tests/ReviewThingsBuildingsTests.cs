using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

/// <summary>
/// The review of the things and buildings Rimfolk adds (docs/review-things-buildings.md, Tools/things_audit.py): every
/// building, item, meal, fleck and effecter, recipe, work giver and job of its own, read as the game uses them. The rules
/// kept: every texture path a def names is a file under Textures/; every recipe's bench (or race) is there; every building
/// is a building to the game, can be selected and read, is built with research or none on purpose (the mailbag, a spot) or
/// set on the map by the code; every building and item is stored under a thing category of the base game (four were under
/// Minify Everything's BuildingsMisc, gone without that mod); the peoples' own masts, towers and rods can't be claimed and
/// carried off; every item has a value, a mass and a stack limit; every job has its driver and a report. The faults found,
/// each kept fixed: the Signal Line's tower and the Conclave's glass mast were drawn but not buildings to the game, so their
/// cards couldn't be read; the appendix operation was offered on the baseliner only, though the letter says any doctor can
/// do it, and now every humanlike race the game operates on takes it; Quiet Wonders where an old shrine's lamp is lit and
/// where the Conclave's rod takes a strike; two lines in plain words.
/// </summary>
public static class ReviewThingsBuildingsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "review of the things and buildings: " + what);
        }

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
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
        string Dn(XElement e) => e.Element("defName")?.Value ?? "";

        // Every def of Rimfolk's, and the abstract parents by name.
        var all = new List<XElement>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories))
        {
            try
            {
                all.AddRange(XDocument.Load(f).Root!.Elements());
            }
            catch (Exception)
            {
                C(false, "the defs file " + Path.GetFileName(f) + " reads");
            }
        }
        var own = new HashSet<string>(all.Select(Dn).Where(d => d != ""));
        var parents = all.Where(e => e.Attribute("Name") != null).GroupBy(e => e.Name.LocalName + ":" + e.Attribute("Name")!.Value).ToDictionary(g => g.Key, g => g.First());

        // A field of a def, or of its parents (Rimfolk's own; BuildingBase and MealCooked as the game's).
        string Field(XElement d, string name)
        {
            for (var e = d; e != null; )
            {
                var v = e.Element(name);
                if (v != null) return v.Value.Trim();
                var p = e.Attribute("ParentName")?.Value;
                if (p == null) return null;
                if (p == "BuildingBase") return name == "category" ? "Building" : name == "selectable" ? "true" : null;
                if (p == "MealCooked") return name == "category" ? "Item" : name == "stackLimit" ? "10" : null;
                e = parents.TryGetValue(d.Name.LocalName + ":" + p, out var pe) ? pe : null;
            }
            return null;
        }
        string Stat(XElement d, string stat)
        {
            for (var e = d; e != null; )
            {
                var v = e.Element("statBases")?.Element(stat);
                if (v != null) return v.Value.Trim();
                var p = e.Attribute("ParentName")?.Value;
                if (p == "MealCooked") return stat == "Mass" ? "0.44" : stat == "MaxHitPoints" ? "50" : null;
                e = p != null && parents.TryGetValue(d.Name.LocalName + ":" + p, out var pe) ? pe : null;
            }
            return null;
        }
        List<string> Lis(XElement d, string list)
        {
            for (var e = d; e != null; )
            {
                var v = e.Element(list);
                if (v != null) return v.Elements("li").Select(li => li.Value.Trim()).ToList();
                var p = e.Attribute("ParentName")?.Value;
                if (p == "MealCooked" && list == "thingCategories") return new List<string> { "FoodMeals" };
                e = p != null && parents.TryGetValue(d.Name.LocalName + ":" + p, out var pe) ? pe : null;
            }
            return new List<string>();
        }

        // The base game's and the DLCs' defs (docs/player-mods/defs.tsv.gz).
        var core = new HashSet<string>();
        var dlc = new HashSet<string>();
        using (var gz = new GZipStream(File.OpenRead(Path.Combine(root, "docs", "player-mods", "defs.tsv.gz")), CompressionMode.Decompress))
        using (var r = new StreamReader(gz))
        {
            string line;
            while ((line = r.ReadLine()) != null)
            {
                var t = line.Split('\t');
                if (t.Length < 4 || t[0] == "type") continue;
                if (t[2] == "ludeon.rimworld") core.Add(t[0] + ":" + t[1]);
                else if (t[2].StartsWith("ludeon.rimworld.", StringComparison.Ordinal)) dlc.Add(t[0] + ":" + t[1]);
            }
        }

        var things = all.Where(e => e.Name.LocalName == "ThingDef" && Dn(e) != "" && e.Attribute("Abstract") == null).ToList();
        bool IsBuilding(XElement d) => Field(d, "category") == "Building" || (Field(d, "thingClass") ?? "").Contains("Building") || Field(d, "building") != null;
        var buildings = things.Where(IsBuilding).ToList();
        var items = things.Where(d => Field(d, "category") == "Item" && d.Element("ingestible") == null && d.Attribute("ParentName")?.Value != "MealCooked").ToList();
        var allCode = string.Join("\n", Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .Select(File.ReadAllText));

        // ================= Every texture path a def names is a file =================

        bool Texture(string tex, string cls)
        {
            string b = Path.Combine(new[] { root, "Textures" }.Concat(tex.Split('/')).ToArray());
            cls ??= "Graphic_Single";
            if (new[] { "Graphic_Random", "Graphic_StackCount", "Graphic_Appearances", "Graphic_Indexed" }.Contains(cls))
                return Directory.Exists(b) && Directory.GetFiles(b, "*.png").Length > 0;
            if (cls == "Graphic_Multi") return new[] { "_north", "_east", "_south" }.All(s => File.Exists(b + s + ".png"));
            return File.Exists(b + ".png");
        }
        var graphics = all.SelectMany(e => e.Descendants("graphicData")).Where(g => g.Element("texPath") != null).ToList();
        var badTex = graphics.Where(g => !Texture(g.Element("texPath")!.Value.Trim(), g.Element("graphicClass")?.Value.Trim())).Select(g => g.Element("texPath")!.Value).ToList();
        C(graphics.Count >= 30 && badTex.Count == 0, "every graphic's texture path is a file under Textures/ (" + graphics.Count + " read" + (badTex.Count > 0 ? "; missing: " + string.Join(", ", badTex) : "") + ")");
        var icons = all.SelectMany(e => e.Descendants().Where(x => x.Name.LocalName == "iconPath" || x.Name.LocalName == "uiIconPath")).Select(x => x.Value.Trim())
            .Where(p => p.StartsWith("ColonyCouncil/", StringComparison.Ordinal)).ToList();
        C(icons.All(p => Texture(p, null)), "every icon path of Rimfolk's own is a file under Textures/");
        C(things.Where(d => Field(d, "drawerType") != "None" && Field(d, "category") != "Ethereal").All(d => d.Element("graphicData")?.Element("texPath") != null),
            "every thing drawn on the map names its texture");

        // ================= Every recipe's bench is there =================

        bool Exists(string type, string name, XElement at)
        {
            if (own.Contains(name) || core.Contains(type + ":" + name)) return true;
            return dlc.Contains(type + ":" + name) && at.AncestorsAndSelf().Any(a => (a.Attribute("MayRequire")?.Value ?? "").StartsWith("Ludeon.RimWorld.", StringComparison.OrdinalIgnoreCase));
        }
        var recipes = all.Where(e => e.Name.LocalName == "RecipeDef" && Dn(e) != "").ToList();
        C(recipes.Count >= 7 && recipes.All(r => r.Element("recipeUsers") != null && r.Element("recipeUsers")!.Elements("li").Any()
                                                  && r.Element("recipeUsers")!.Elements("li").All(li => Exists("ThingDef", li.Value.Trim(), li))),
            "every recipe's bench (or race) is Rimfolk's, the base game's or a DLC's behind its MayRequire");
        C(recipes.All(r => r.Descendants("thingDefs").SelectMany(t => t.Elements("li")).All(li => Exists("ThingDef", li.Value.Trim(), li))
                           && r.Descendants("categories").SelectMany(t => t.Elements("li")).All(li => Exists("ThingCategoryDef", li.Value.Trim(), li))
                           && (r.Element("products")?.Elements() ?? Enumerable.Empty<XElement>()).All(p => Exists("ThingDef", p.Name.LocalName, p))),
            "every recipe's ingredients, their categories and its products are there");
        C(recipes.Where(r => r.Element("workSkill") != null).All(r => core.Contains("SkillDef:" + r.Element("workSkill")!.Value.Trim())), "every recipe's skill the game's");

        // ================= Every building a building, built with research or none on purpose, or set by the code =================

        var onPurpose = new HashSet<string> { "Rimfolk_Mailbag" };
        C(buildings.Count >= 12 && buildings.All(b => Field(b, "category") == "Building" && Field(b, "selectable") == "true"),
            "every building is a building to the game and can be selected, its card read (the Line's tower and the Conclave's glass mast were neither)");
        foreach (var b in buildings)
        {
            string des = Field(b, "designationCategory");
            var research = Lis(b, "researchPrerequisites");
            if (des != null)
                C(core.Contains("DesignationCategoryDef:" + des) && (research.Count > 0 ? research.All(x => Exists("ResearchProjectDef", x, b)) : onPurpose.Contains(Dn(b))),
                    Dn(b) + " is built from the game's " + des + " menu, with research or none on purpose");
            else
            {
                string name = Dn(b);
                var m = Regex.Match(name, @"^(.*_)\d+$");
                C(allCode.Contains("\"" + name + "\"") || m.Success && allCode.Contains("\"" + m.Groups[1].Value + "\""), name + " is set on the map by Rimfolk's code");
            }
        }
        C(Field(things.Single(d => Dn(d) == "Rimfolk_Mailbag"), "useHitPoints") == "false" && Stat(things.Single(d => Dn(d) == "Rimfolk_Mailbag"), "WorkToBuild") == "0",
            "the mailbag a spot: no work, no cost, no research, in every age");
        foreach (var b in buildings.Where(b => Field(b, "useHitPoints") != "false"))
        {
            float hp = float.TryParse(Stat(b, "MaxHitPoints"), out var h) ? h : -1f;
            float beauty = float.TryParse(Stat(b, "Beauty") ?? "0", out var bb) ? bb : 0f;
            C(hp >= 50f && hp <= 2000f && beauty >= -10f && beauty <= 15f, Dn(b) + " has hit points and beauty in the range of the game's own small buildings");
        }

        // ================= Thing categories of the base game =================

        var stored = things.Where(d => Lis(d, "thingCategories").Count > 0).ToList();
        C(stored.Count >= 20 && stored.All(d => Lis(d, "thingCategories").All(c => own.Contains(c) || core.Contains("ThingCategoryDef:" + c))),
            "every thing is stored under a thing category of the base game (BuildingsMisc is Minify Everything's, gone without it)");
        C(buildings.Where(b => Field(b, "minifiedDef") != null).All(b => Lis(b, "thingCategories").Contains("BuildingsSpecial")),
            "a building that can be packed up is kept with the game's special buildings");

        // ================= The peoples' own buildings can't be claimed and carried off =================

        foreach (var name in new[] { "Rimfolk_SignalTower", "Rimfolk_StormglassMast", "Rimfolk_RelayMast", "Rimfolk_PplR8_LineTower", "Rimfolk_StormglassRod" })
        {
            var b = things.Single(d => Dn(d) == name);
            C(b.Element("building")?.Element("claimable")?.Value == "false", name + " can't be claimed from its people (the colony's own is set as the colony's, or kept by the crew's leave)");
        }
        var crew = Code("Peoples/Events7/LineCrew.cs");
        C(Between(crew, "public static void Leave(Camp c, LineState st)", "public static string Turn(").Contains("mast.SetFaction(Faction.OfPlayer);"),
            "the crew's mast kept by the colony is handed over, not claimed");

        // ================= Items =================

        C(items.Count >= 15 && items.All(d => float.TryParse(Stat(d, "MarketValue"), out var v) && v > 0f && float.TryParse(Stat(d, "Mass"), out var m) && m > 0f
                                             && int.TryParse(Field(d, "stackLimit"), out var s) && s >= 1),
            "every item has a market value, a mass and a stack limit");
        C(items.All(d => allCode.Contains(Dn(d))), "every item is made by Rimfolk's code");

        // ================= Jobs and work givers =================

        var classes = new HashSet<string>(Regex.Matches(allCode, @"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)").Select(m => m.Groups[1].Value));
        var jobs = all.Where(e => e.Name.LocalName == "JobDef" && Dn(e) != "").ToList();
        string JobField(XElement j, string f) => j.Element(f)?.Value.Trim() ?? (j.Attribute("ParentName") is XAttribute p && parents.TryGetValue("JobDef:" + p.Value, out var pe) ? pe.Element(f)?.Value.Trim() : null);
        var noDriver = jobs.Where(j => !(JobField(j, "driverClass") is string d && (!d.StartsWith("ColonyCouncil.") || classes.Contains(d.Substring(14))))).Select(Dn).ToList();
        C(jobs.Count >= 400 && noDriver.Count == 0, "every job's driver is a class of Rimfolk's code (" + jobs.Count + " jobs" + (noDriver.Count > 0 ? "; not: " + string.Join(", ", noDriver) : "") + ")");
        C(jobs.All(j => !string.IsNullOrEmpty(JobField(j, "reportString"))), "every job says what the pawn is doing on its card");
        var givers = all.Where(e => e.Name.LocalName == "WorkGiverDef" && Dn(e) != "").ToList();
        C(givers.Count >= 4 && givers.All(g => classes.Contains(g.Element("giverClass")!.Value.Trim().Replace("ColonyCouncil.", "")) && core.Contains("WorkTypeDef:" + g.Element("workType")!.Value.Trim())),
            "every work giver's class is Rimfolk's and its work type the game's");

        // ================= The appendix operation on every humanlike race the game operates on =================

        var ail = Code("Ailments/Patch_AilmentDiet.cs");
        var operable = Between(ail, "private static void HumanlikeOperable(", "\n        }\n");
        C(ail.Contains("if (appendix != null && removePart != null) HumanlikeOperable(appendix, removePart);"), "the appendix operation is offered beyond the baseliner at startup");
        C(operable.Contains("d.race.Humanlike") && operable.Contains("d.recipes?.Contains(like)") && operable.Contains("like.recipeUsers?.Contains(d)") && !operable.Contains("AllRecipes")
          && operable.Contains("cache?.SetValue(d, null)"), "on a humanlike race the game removes body parts from, read from its own lists, never filling the cached list early");
        var appendix = recipes.Single(r => Dn(r) == "Council_Surgery_RemoveAppendix");
        C(appendix.Element("recipeUsers")!.Elements("li").Select(li => li.Value).SequenceEqual(new[] { "Human" }) && appendix.Element("removesHediff")?.Value == "Council_Ail_Appendicitis",
            "the def still names the baseliner, the rest added in the code");

        // ================= Quiet Wonders at the buildings' moments =================

        var shrine = Between(Code("Peoples/Events3/OldShrine.cs"), "private static void Bless(", "PeoplesG.SayLine(workers[0]");
        C(shrine.Contains("QWSweep.Set(map, shrine.Position, 1.2f);") && shrine.Contains("if (!QWSweep.LanternLight(map, shrine.DrawPos + new Vector3(0f, 0f, 0.35f))) FleckMaker.ThrowLightningGlow("),
            "the old shrine's lamp lit with Quiet Wonders' light and dust round its stones, the game's glow where it is off");
        var struck = Between(Code("Peoples/PeoplesE.cs"), "public static void Struck(Map map, Thing rod)", "toldAt[map.uniqueID] = now;");
        C(struck.Contains("if (rod != null && rod.Spawned) QWSweep.Glass(map, rod.DrawPos);") && struck.IndexOf("QWSweep.Glass", StringComparison.Ordinal) < struck.IndexOf("return;", StringComparison.Ordinal),
            "the rod's glass clouds at every strike it takes, not only the one told in the news");
        var raised = Between(Code("Peoples/PeoplesF.cs"), "public static void Raised(Map map, IntVec3 c, bool tower)", "\n        }\n");
        C(raised.Contains("if (!QWSweep.Set(map, c, 1.2f)) FleckMaker.ThrowDustPuff(c, map, 1.2f);") && raised.Contains("else if (!QWSweep.Sparks(map, c.ToVector3Shifted())) FleckMaker.ThrowMicroSparks(")
          && Code("Peoples/PeoplesF.cs").Contains("RelayMast.Raised(map, c, def == PplAges.TowerDef);") && Code("Peoples/Events7/LineCrew.cs").Contains("RelayMast.Raised(map, cell, st.tower);"),
            "a wooden flag tower raised, by the Line or its crew, raises dust round its foot; only the steel mast throws sparks");

        // ================= The words =================

        string Desc(string name) => things.Single(d => Dn(d) == name).Element("description")!.Value;
        C(!Desc("Rimfolk_OldShrine").Contains("let fall to ruin, the fellowship") && Desc("Rimfolk_OldShrine").Contains("The weather wears it, and the fellowship mourns it if it is let fall to ruin."),
            "the old shrine's card in plain words");
        C(!Desc("Rimfolk_SaintRelic").Contains("whatever the colony keeps such things in") && Desc("Rimfolk_SaintRelic").Contains("or a recording of their voice"),
            "the saint's relic's card names its forms in every age");
        C(File.ReadAllText(Path.Combine(root, "Defs", "AlmanacArticleDefs", "Almanac_PeoplesC.xml")).Contains("The weather wears it, and the fellowship mourns it if it is let fall to ruin."),
            "the Almanac says it the same way");

        // ================= The audit and the review =================

        var audit = Path.Combine(root, "Tools", "things_audit.py");
        var review = Path.Combine(root, "docs", "review-things-buildings.md");
        C(File.Exists(audit) && File.ReadAllText(audit).Contains("def sort_warnings(") && File.ReadAllText(audit).Contains("ON_PURPOSE"), "the audit reads the defs and sorts the DefValidator's warnings");
        C(File.Exists(review) && File.ReadAllText(review).Contains("<!-- things_audit: begin -->") && File.ReadAllText(review).Contains("| Def | Kind | Status | Changed in this review |"),
            "the review keeps the audit's table");
        return n;
    }
}
