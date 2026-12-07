// Offline checker for the mod's XML. RimWorld only tells you about XML mistakes when you load the game;
// this catches most of them at build time by checking every element against the real compiled types.
//
// Usage: dotnet run -- <modRoot> <rimworldRefDir> <modDll>
//   rimworldRefDir = the folder with Assembly-CSharp.dll from the Krafs.Rimworld.Ref package.

using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var modRoot = Path.GetFullPath(args[0]);
var refDir = Path.GetFullPath(args[1]);
var modDll = Path.GetFullPath(args[2]);

var errors = new List<string>();
var warnings = new List<string>();

var paths = Directory.GetFiles(refDir, "*.dll").Append(modDll).ToList();
// Optional extra reference assemblies (e.g. Harmony) as a 4th argument: a folder or a dll.
if (args.Length > 3)
{
    var extra = Path.GetFullPath(args[3]);
    if (Directory.Exists(extra)) paths.AddRange(Directory.GetFiles(extra, "*.dll", SearchOption.AllDirectories));
    else if (File.Exists(extra)) paths.Add(extra);
}
// Harmony from the local NuGet cache, when present (Rimfolk's patches reference it).
var harmonyRef = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget/packages/lib.harmony.ref");
if (Directory.Exists(harmonyRef) && !paths.Any(p => Path.GetFileName(p) == "0Harmony.dll"))
{
    var dll = Directory.GetFiles(harmonyRef, "0Harmony.dll", SearchOption.AllDirectories).OrderByDescending(f => f).FirstOrDefault();
    if (dll != null) paths.Add(dll);
}
// netstandard facades, which Harmony's reference assembly points at.
var netstd = Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "netstandard.dll");
if (netstd.Length > 0 && !paths.Any(p => Path.GetFileName(p) == "netstandard.dll")) paths.Add(netstd[0]);
using var mlc = new MetadataLoadContext(new PathAssemblyResolver(paths), "mscorlib");
var ac = mlc.LoadFromAssemblyPath(Path.Combine(refDir, "Assembly-CSharp.dll"));
var mod = mlc.LoadFromAssemblyPath(modDll);

List<Type> SafeTypes(Assembly a)
{
    try { return a.GetTypes().ToList(); }
    catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null).ToList()!; }
}

var allTypes = SafeTypes(ac).Concat(SafeTypes(mod)).ToList();
var byFullName = allTypes.Where(t => t.FullName != null).GroupBy(t => t.FullName!).ToDictionary(g => g.Key, g => g.First());
string[] searchNamespaces = { "Verse", "RimWorld", "Verse.AI", "RimWorld.Planet", "Verse.Grammar", "RimWorld.QuestGen" };

Type? ResolveType(string name)
{
    if (byFullName.TryGetValue(name, out var t)) return t;
    foreach (var ns in searchNamespaces)
        if (byFullName.TryGetValue(ns + "." + name, out t)) return t;
    return null;
}

var defType = byFullName["Verse.Def"];
bool IsDef(Type t) => t != null && (t == defType || t.IsSubclassOf(defType));

FieldInfo? FindField(Type t, string name)
{
    for (var cur = t; cur != null; cur = cur.BaseType)
    {
        var f = cur.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        if (f != null) return f;
    }
    return null;
}

// ---------- Collect all defs ----------
var defFiles = Directory.GetFiles(Path.Combine(modRoot, "Defs"), "*.xml", SearchOption.AllDirectories);
var docs = new List<(string file, XDocument doc)>();
foreach (var f in defFiles)
{
    try { docs.Add((f, XDocument.Load(f, LoadOptions.SetLineInfo))); }
    catch (Exception e) { errors.Add($"{Rel(f)}: XML parse error: {e.Message}"); }
}

string Rel(string p) => Path.GetRelativePath(modRoot, p);

var modDefs = new Dictionary<string, HashSet<string>>(); // def type full name -> defNames
var abstractNames = new HashSet<string>();
var crossRefs = new List<(string file, int line, Type type, string name)>();

foreach (var (file, doc) in docs)
{
    foreach (var el in doc.Root!.Elements())
    {
        var t = ResolveType(el.Name.LocalName);
        // A def of another mod's type (RimHUD's widgets) loads only with that mod (MayRequire): it can't be checked here.
        if (t == null && el.Attribute("MayRequire") != null) { warnings.Add($"{Rel(file)}:{Line(el)}: <{el.Name.LocalName}> is another mod's def type (MayRequire), not checked"); continue; }
        if (t == null) { errors.Add($"{Rel(file)}:{Line(el)}: unknown def type <{el.Name.LocalName}>"); continue; }
        if (!IsDef(t)) { errors.Add($"{Rel(file)}:{Line(el)}: <{el.Name.LocalName}> is not a Def"); continue; }
        var nameAttr = el.Attribute("Name")?.Value;
        if (nameAttr != null) abstractNames.Add(nameAttr);
        if (el.Attribute("Abstract")?.Value == "True") continue;
        var defName = el.Element("defName")?.Value;
        if (string.IsNullOrEmpty(defName)) { errors.Add($"{Rel(file)}:{Line(el)}: def without defName"); continue; }
        var key = RootDefType(t).FullName!;
        if (!modDefs.TryGetValue(key, out var set)) modDefs[key] = set = new HashSet<string>();
        if (!set.Add(defName)) errors.Add($"{Rel(file)}:{Line(el)}: duplicate defName {defName} for {key}");
    }
}

Type RootDefType(Type t)
{
    // DefDatabase is keyed by the most-derived type that directly extends a "database" def; for our
    // purposes the declared type is fine, except subclasses of ThingDef etc. aren't used here.
    return t;
}

int Line(XElement e) => ((System.Xml.IXmlLineInfo)e).LineNumber;

// ---------- Validate structure ----------
var intVec2 = new Regex(@"^\(\s*-?\d+\s*,\s*-?\d+\s*\)$");
var colorRe = new Regex(@"^\(\s*\d+(\.\d+)?\s*,\s*\d+(\.\d+)?\s*,\s*\d+(\.\d+)?\s*(,\s*\d+(\.\d+)?\s*)?\)$");
var ruleRe = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*(\(.*\))?->");
var floatRange = new Regex(@"^-?\d+(\.\d+)?(\s*~\s*-?\d+(\.\d+)?)?$");
var intRange = new Regex(@"^-?\d+(\s*~\s*-?\d+)?$");

void ValidateFields(XElement el, Type t, string file)
{
    foreach (var child in el.Elements())
    {
        var name = child.Name.LocalName;
        var f = FindField(t, name);
        if (f == null)
        {
            errors.Add($"{Rel(file)}:{Line(child)}: {t.Name} has no field '{name}'");
            continue;
        }
        ValidateValue(child, f.FieldType, file);
    }
}

void ValidateValue(XElement el, Type ft, string file)
{
    var cls = el.Attribute("Class")?.Value;
    if (cls != null)
    {
        var ct = ResolveType(cls);
        if (ct == null) { errors.Add($"{Rel(file)}:{Line(el)}: unknown Class \"{cls}\""); return; }
        if (!ft.IsAssignableFrom(ct) && !ct.IsSubclassOf(ft)) { errors.Add($"{Rel(file)}:{Line(el)}: Class {cls} is not a {ft.Name}"); return; }
        ft = ct;
    }
    string v = el.HasElements ? "" : el.Value.Trim();
    string fn = ft.FullName ?? ft.Name;

    if (fn == "System.String")
    {
        if (el.HasElements) errors.Add($"{Rel(file)}:{Line(el)}: <{el.Name.LocalName}> should be text, has child elements");
        return;
    }
    if (ft.IsEnum)
    {
        var names = ft.GetFields(BindingFlags.Public | BindingFlags.Static).Select(x => x.Name).ToHashSet();
        foreach (var part in v.Split(',').Select(s => s.Trim()))
            if (!names.Contains(part)) errors.Add($"{Rel(file)}:{Line(el)}: '{part}' is not a {ft.Name} value");
        return;
    }
    switch (fn)
    {
        case "System.Int32":
            if (!int.TryParse(v, out _)) errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not an int");
            return;
        case "System.Single":
            if (!float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)) errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not a float");
            return;
        case "System.Boolean":
            if (v != "true" && v != "false" && v != "True" && v != "False") errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not a bool");
            return;
        case "System.Type":
            if (ResolveType(v) == null) errors.Add($"{Rel(file)}:{Line(el)}: unknown type '{v}'");
            return;
        case "Verse.IntVec2":
            if (!intVec2.IsMatch(v)) errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not an IntVec2 like (1,2)");
            return;
        case "Verse.Rot4":
            if (v != "North" && v != "East" && v != "South" && v != "West") errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not a Rot4");
            return;
        case "UnityEngine.Color":
            if (!colorRe.IsMatch(v)) errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not a color");
            return;
        case "Verse.FloatRange":
            if (!floatRange.IsMatch(v)) errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not a FloatRange like 1.5~3");
            return;
        case "Verse.IntRange":
            if (!intRange.IsMatch(v)) errors.Add($"{Rel(file)}:{Line(el)}: '{v}' is not an IntRange like 1~3");
            return;
    }
    if (IsDef(ft))
    {
        crossRefs.Add((file, Line(el), ft, v));
        return;
    }
    if (ft.IsGenericType && ft.GetGenericTypeDefinition().FullName == "System.Collections.Generic.List`1")
    {
        var inner = ft.GetGenericArguments()[0];
        // Types with custom XML loading (StatModifier, ThingDefCountClass...) use <DefName>value</DefName> items.
        if (inner.GetMethods().Any(m => m.Name == "LoadDataFromXmlCustom"))
        {
            foreach (var li in el.Elements())
                if (li.Name.LocalName != "li") warnings.Add($"{Rel(file)}:{Line(li)}: {inner.Name} '{li.Name.LocalName}': make sure it exists in vanilla");
            return;
        }
        foreach (var li in el.Elements())
        {
            if (li.Name.LocalName != "li") errors.Add($"{Rel(file)}:{Line(li)}: list items must be <li>, found <{li.Name.LocalName}>");
            ValidateValue(li, inner, file);
        }
        if (fn.Contains("System.String") && el.Name.LocalName == "rulesStrings")
        {
            foreach (var li in el.Elements("li"))
                if (!ruleRe.IsMatch(li.Value.Trim())) errors.Add($"{Rel(file)}:{Line(li)}: bad grammar rule '{li.Value.Trim()}'");
        }
        return;
    }
    if (ft.IsPrimitive || ft.IsValueType)
    {
        warnings.Add($"{Rel(file)}:{Line(el)}: value type {fn} not checked ('{v}')");
        return;
    }
    // A plain class: check its fields.
    ValidateFields(el, ft, file);
}

// Abstract defs from the base game that the mod's defs may inherit from.
var vanillaParents = new HashSet<string> { "ScenarioBase", "PlayerFactionBase", "MealCooked", "CookMealBase", "TribeBase", "OutlanderFactionBase", "BuildingBase", "BaseStoryteller" };
foreach (var (file, doc) in docs)
{
    foreach (var el in doc.Root!.Elements())
    {
        var t = ResolveType(el.Name.LocalName);
        if (t == null || !IsDef(t)) continue;
        var parent = el.Attribute("ParentName")?.Value;
        if (parent != null && !abstractNames.Contains(parent) && !vanillaParents.Contains(parent)) errors.Add($"{Rel(file)}:{Line(el)}: ParentName '{parent}' not found in this mod");
        ValidateFields(el, t, file);
    }
}

// ---------- Cross references ----------
// Known vanilla names: every static field of a [DefOf] class.
var knownVanilla = new HashSet<string>();
foreach (var t in allTypes)
{
    if (!t.CustomAttributes.Any(a => a.AttributeType.Name == "DefOf")) continue;
    foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
        knownVanilla.Add(f.FieldType.FullName + ":" + f.Name);
}

bool ModHas(Type t, string name)
{
    foreach (var kv in modDefs)
    {
        var dt = byFullName[kv.Key];
        if ((dt == t || dt.IsSubclassOf(t)) && kv.Value.Contains(name)) return true;
    }
    return false;
}

foreach (var (file, line, type, name) in crossRefs)
{
    if (ModHas(type, name)) continue;
    if (knownVanilla.Contains(type.FullName + ":" + name)) continue;
    if (name.StartsWith("Council_")) { errors.Add($"{Rel(file)}:{line}: {type.Name} '{name}' is not defined in this mod"); continue; }
    warnings.Add($"{Rel(file)}:{line}: reference to {type.Name} '{name}' is not in this mod or any DefOf; make sure it exists in vanilla");
}

// ---------- C# references to our defs ----------
var srcFiles = Directory.GetFiles(Path.Combine(modRoot, "Source"), "*.cs", SearchOption.AllDirectories);
var src = string.Join("\n", srcFiles.Select(File.ReadAllText));
var allModDefNames = modDefs.Values.SelectMany(x => x).ToHashSet();
foreach (Match m in Regex.Matches(src, "\"(Council_[A-Za-z0-9_]+)\""))
    if (!m.Groups[1].Value.EndsWith("_") && !allModDefNames.Contains(m.Groups[1].Value)) errors.Add($"C#: defName \"{m.Groups[1].Value}\" is used but not defined in XML");
var tieKinds = new[] { "Friends", "Rivals", "Comrades", "Mentor" };
var dynamicDefs = tieKinds.Select(k => "Council_Tie_" + k)
    .Concat(tieKinds.Append("Student").SelectMany(k => new[] { "Council_Journal_TieFormed_" + k, "Council_Journal_TieEnded_" + k }))
    .Concat(new[] { "Council_Journal_TieGraduated_Mentor", "Council_Journal_TieGraduated_Student" });
foreach (var name in dynamicDefs)
    if (!allModDefNames.Contains(name)) errors.Add($"C#: dynamic defName {name} is not defined in XML");
var defOfType = mod.GetType("ColonyCouncil.CouncilDefOf");
foreach (var f in defOfType!.GetFields(BindingFlags.Public | BindingFlags.Static))
    if (!ModHas(f.FieldType, f.Name)) errors.Add($"CouncilDefOf.{f.Name} ({f.FieldType.Name}) has no matching def");

// ---------- Keyed translations ----------
// Every file in the Keyed folder, as the game loads them (one per feature area is fine).
var keyed = new Dictionary<string, string>();
foreach (var keyedFile in Directory.GetFiles(Path.Combine(modRoot, "Languages", "English", "Keyed"), "*.xml").OrderBy(f => f))
{
    var keyedDoc = XDocument.Load(keyedFile, LoadOptions.SetLineInfo);
    foreach (var el in keyedDoc.Root!.Elements())
    {
        if (!keyed.TryAdd(el.Name.LocalName, el.Value)) errors.Add($"Keyed: duplicate key {el.Name.LocalName} ({Path.GetFileName(keyedFile)})");
    }
}
var usedKeys = Regex.Matches(src, "\"(CC_[A-Za-z0-9_]+)\"").Select(m => m.Groups[1].Value).Where(k => !k.EndsWith("_")).ToHashSet();
foreach (var k in usedKeys)
    if (!keyed.ContainsKey(k)) errors.Add($"Keyed: missing key {k}");

var tones = new[] { "Plain", "Warm", "Blunt", "Cheerful", "Gloomy", "Cold" };
var dynamic = new Dictionary<string, string[]>
{
    ["CC_Tone_"] = tones,
    ["CC_Tie_"] = new[] { "Friends", "Rivals", "Comrades", "Mentor" },
    ["CC_Tie_Formed_"] = new[] { "Friends", "Rivals", "Comrades", "Mentor" },
    ["CC_Tie_Ended_"] = new[] { "Friends", "Rivals", "Comrades", "Mentor" },
    ["CC_TieKind_"] = new[] { "Friends", "Rivals", "Comrades", "Mentor" },
    ["CC_DreamKind_"] = new[] { "Sweet", "Strange", "Nightmare", "Omen", "Lost" },
    ["CC_Section_"] = new[] { "Colony", "People", "Council", "Almanac" },
    ["CC_Tab_"] = new[] { "Priorities", "Build", "Roster", "Bonds", "Ambition", "Chronicle", "Dreams", "Journals", "Almanac", "Ways", "Moods", "Overview", "Defenses",
        "Map", "Neighbours", "Peoples", "Letters", "Journeys", "Events", "WorldHistory", "Rooms", "Table", "Renown" },
    ["CC_Win_What_"] = new[] { "Council", "World", "Defense", "Planning" },
    ["CC_ChronicleFilter_"] = new[] { "All", "Wishes", "Council", "People", "Strangers", "World", "Dreams", "Journals", "Losses" },
    // The council and planning windows' views and modes (UI/MainTabWindow_Council.cs, MainTabWindow_Planning.cs, Pages.cs).
    ["CC_View_"] = new[] { "Week", "People", "Council", "Colony", "Rooms" },
    ["CC_View_Tip_"] = new[] { "Week", "People", "Council", "Colony", "Plan", "Rooms" },
    ["CC_Mode_"] = new[] { "Table", "Decrees", "Plan", "Build", "Rooms" },
    ["CC_Nemesis_Deed_"] = new[] { "downed", "maimed", "killed" },
    ["CC_Way_"] = new[] { "Mercy_Pos", "Mercy_Neg", "Generosity_Pos", "Generosity_Neg", "Tradition_Pos", "Tradition_Neg", "Openness_Pos", "Openness_Neg", "Toil_Pos", "Toil_Neg" },
    ["CC_Ways_Meaning_"] = new[] { "Mercy_Pos", "Mercy_Neg", "Generosity_Pos", "Generosity_Neg", "Tradition_Pos", "Tradition_Neg", "Openness_Pos", "Openness_Neg", "Toil_Pos", "Toil_Neg" },
    ["CC_SkillNoun_"] = new[] { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medicine", "Social", "Intellectual" },
    ["CC_Slow_Level_"] = new[] { "1", "2", "1_Tip", "2_Tip" },
    ["CC_People_Sort_"] = new[] { "Name", "Trust", "Goal", "Mood" },
    ["CC_MsgLevel_"] = new[] { "Everything", "Notable", "LettersOnly" },
    ["CC_Era_"] = new[] { "Auto", "PreIndustrial", "Industrial", "Auto_Tip", "PreIndustrial_Tip", "Industrial_Tip" },
    ["CC_CoSignLine_"] = tones,
    ["CC_Heckle_"] = tones,
    ["CC_Touch_"] = tones,
    ["CC_TouchDone_"] = tones,
    ["CC_Level_"] = new[] { "Idea", "Low", "Medium", "High", "Critical" },
    ["CC_Cat_"] = new[] { "Shelter", "Food", "Temperature", "Defense", "Health", "Power", "Comfort", "Work", "Progress", "Idea" },
    ["CC_Stakes_Short_"] = new[] { "Gentle", "Demanding", "AdvisorOnly", "Balanced" },
    ["CC_Trust_"] = new[] { "Bitter", "Doubtful", "Neutral", "Trusting", "Devoted" },
    ["CC_Reason_Clothes_"] = new[] { "dead", "tattered", "naked" },
    ["CC_When_Passion_"] = new[] { "Crafting", "Artistic", "Cooking", "Intellectual", "Medicine", "Plants", "Animals" },
    ["CC_SkillSpace_"] = new[] { "Crafting", "Artistic", "Cooking", "Intellectual", "Medicine", "Plants", "Animals" },
    ["CC_Stock_"] = new[] { "medicine", "meals", "finemeals", "silver" },
    ["CC_DefKind_"] = new[] { "turret", "trap", "cover" },
    ["CC_ButtonPos_"] = new[] { "BeforeMenu", "AfterResearch", "AfterHistory", "AfterWork" },
    ["CC_BuildGroup_"] = new[] { "Living", "Food", "Work", "Care", "Leisure", "Security" },
    ["CC_AlmanacCat_"] = new[] { "Basics", "Food", "Rooms", "Mood", "Defense", "Defending", "Health", "Management", "LowTech", "RoomDesign", "Mistakes", "Royalty", "Ideology", "Biotech", "Anomaly", "Odyssey", "Numbers", "Mods" },
    ["CC_UI_Reaction_"] = new[] { "Love", "Like", "Dislike", "Hate" },
    // Feelings and strain (Heart/): enum names.
    ["CC_Heart_Band_"] = new[] { "Steady", "Strained", "Worn", "Breaking", "Steady_Desc", "Strained_Desc", "Worn_Desc", "Breaking_Desc" },
    // The heart's good side (Heart/GoodHeart.cs, GoodBand): the bands as the player approved them, nothing yet below steady.
    ["CC_GoodSide_Band_"] = new[] { "None", "Steady", "GoodHeart", "HighSpirits", "None_Desc", "Steady_Desc", "GoodHeart_Desc", "HighSpirits_Desc" },
    ["CC_Heart_Source_"] = new[] { "Combat", "Pain", "Downed", "Loss", "Exhaustion", "Joyless", "BadSleep", "Dark", "Hunger", "LowMood", "Council", "Fear", "Grief", "Dread", "Despair", "Unmet", "Nature" },
    ["CC_Heart_Relief_"] = new[] { "Quiet", "Sleep", "Recreation", "Gathering", "Friends", "Catharsis", "Episode", "Council", "Nature" },
    // Against their nature (Diplomacy/Nature.cs, NatureMath.ActKey and SideKey): every wired act, the roles with words of
    // their own, and every side a wired rule names.
    ["CC_Nature_Act_"] = new[] { "SworeFealty", "BrokeTruce", "GivenHostage", "KinHostage", "WardSent", "WardSent_Page", "MatchAgainstHeart", "RefusedChallenge", "AcceptedChallenge",
        "SeasonAway", "SeasonAway_Envoy", "SeasonAway_Hostage", "HaggledForKin", "HaggledForKin_Kin", "TruceWithFoe", "TruceWithFoe_Word", "BrokeTruce_Call" },
    ["CC_Nature_Side_"] = new[] { "Pride_High", "Trust_High", "Nerve_Low", "Warmth_High", "Temper_High", "Openness_Low", "Openness_High", "MatchAgainstHeart", "TruceWithFoe" },
    ["CC_Heart_Need_"] = new[] { "Belonging", "Purpose", "Safety", "Freedom", "Belonging_Desc", "Purpose_Desc", "Safety_Desc", "Freedom_Desc",
        "Belonging_Answers", "Purpose_Answers", "Safety_Answers", "Freedom_Answers", "Belonging_Help", "Purpose_Help", "Safety_Help", "Freedom_Help" },
    ["CC_Heart_NeedLevel_"] = new[] { "Lacking", "Missed", "Fair", "Met" },
    // Ransom and the envoy (Diplomacy/Ransoms.cs, Envoys.cs, RansomPanels.cs): enum names.
    ["CC_Ransom_Odds_"] = new[] { "None", "Small", "Real", "Serious" },
    ["CC_Ransom_Row_Theirs_"] = new[] { "Waiting", "Coming", "AtGate", "Paying", "Returning" },
    ["CC_Ransom_Row_Demand_"] = new[] { "Waiting", "Coming", "AtGate", "Paying", "Returning" },
    ["CC_Ransom_Row_Exchange_"] = new[] { "Waiting", "Coming", "AtGate", "Paying", "Returning" },
    ["CC_Envoy_Mood_"] = new[] { "Content", "Cool", "Offended" },
    ["CC_Envoy_Leaves_"] = new[] { "Content", "Cool", "Offended" },
    ["CC_Envoy_Hist_Left_"] = new[] { "Content", "Cool", "Offended" },
    ["CC_Envoy_Msg_Letter_"] = new[] { "Content", "Cool", "Offended" },
    ["CC_Envoy_Card_Night_"] = new[] { "Own", "Spare", "Floor" },
    ["CC_Envoy_Row_Abroad_"] = new[] { "Coming", "Staying", "There", "Leaving" },
    // Feasts with guests (Diplomacy/Feasts.cs, FeastWords.cs, FeastContests.cs, FeastDialog.cs, FeastPanels.cs): enum names.
    ["CC_Feast_Name_"] = new[] { "Tribal", "Medieval", "Industrial", "Spacer" },
    ["CC_Feast_Contest_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_ContestThe_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_Dlg_Contest_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_Dlg_ContestTip_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_Msg_Begins_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_Result_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_Result_None_"] = new[] { "Wrestling", "Race", "Hunt", "Tables", "Shooting" },
    ["CC_Feast_Hope_"] = new[] { "Hunt", "HuntOrTourney", "RaceOrMatch", "Exhibition", "MealAndMusic" },
    ["CC_Feast_Guest_"] = new[] { "Invited", "Coming", "Declined", "Here", "Gone" },
    // Marriage alliances (Diplomacy/Matches.cs, MatchWords.cs): MatchMath's reasons and the enum names.
    ["CC_Match_Why_"] = new[] { "Young", "NotDrawn", "Kin", "Married", "Engaged", "Titled" },
    ["CC_Match_Consent_Against_"] = new[] { "None", "Another", "Children", "Dislike" },
    ["CC_Match_Wrong_"] = new[] { "None", "Killed", "Executed", "Imprisoned", "Enslaved", "Sold", "Banished" },
    // Lucky things (Quirks/LuckyItems.cs): how each past owner's time with it ended.
    ["CC_Lucky_Desc_"] = new[] { "Faded", "Died", "Gone" },
    // The vitals' outdoor temperature (Hud/HudVitals.cs): TemperatureBand's names.
    ["CC_Pnl_TempBand_"] = new[] { "DeadlyCold", "Freezing", "Cold", "Chilly", "Cool", "Comfortable", "Warm", "Hot", "VeryHot", "DeadlyHeat" },
};
// Each feeling's name, adjective, description and effects (FeelingDef key).
foreach (var (file, doc) in docs)
    foreach (var el in doc.Root!.Elements().Where(e => e.Name.LocalName == "ColonyCouncil.FeelingDef"))
    {
        var key = el.Element("key")?.Value?.Trim();
        if (string.IsNullOrEmpty(key)) continue;
        foreach (var suffix in new[] { "", "_Adj", "_Desc", "_Does" })
            if (!keyed.ContainsKey("CC_Heart_F_" + key + suffix)) errors.Add($"{Rel(file)}:{Line(el)}: Keyed: missing feeling key CC_Heart_F_{key}{suffix}");
    }
// Roles: everything RolePredicate knows plus Goal_Build extras, and every role used in XML.
var roles = new HashSet<string> { "bed", "doublebed", "light", "heater", "cooler", "table", "chair", "endtable", "dresser", "joy", "research", "cook", "craft", "art", "animalbed", "hydroponics", "plantpot", "storage", "grave", "turret", "trap", "cover", "fermenter", "battery" };
foreach (var (file, doc) in docs)
    foreach (var e in doc.Descendants().Where(x => x.Name.LocalName == "thingRole"
                                                   || (x.Name.LocalName == "role" && x.Parent?.Parent?.Name.LocalName == "things")))
        roles.Add(e.Value.Trim());
dynamic["CC_Role_"] = roles.ToArray();
foreach (var (prefix, suffixes) in dynamic)
    foreach (var s in suffixes)
        if (!keyed.ContainsKey(prefix + s)) errors.Add($"Keyed: missing dynamic key {prefix + s}");

// Colony character tags (CharacterTracker.TagMap)
var wayTags = new HashSet<string> { "Merciful", "Harsh", "Generous", "Thrifty", "Traditional", "Restless", "Open", "Guarded", "Hardworking", "Easygoing" };
// ...and what a colony grows into (ColonyTraitDef's tag: GreenFingered, Hospitable, Devout...).
foreach (var (file, doc) in docs)
    foreach (var e in doc.Descendants().Where(x => x.Name.LocalName == "tag" && x.Parent?.Name.LocalName == "ColonyCouncil.ColonyTraitDef"))
        wayTags.Add(e.Value.Trim());
foreach (var (file, doc) in docs)
    foreach (var e in doc.Descendants().Where(x => x.Name.LocalName == "li" && x.Parent?.Name.LocalName is "colonyIs" or "colonyIsNot" or "drawnBy"))
        if (!wayTags.Contains(e.Value.Trim())) errors.Add($"{Rel(file)}:{Line(e)}: unknown colony way '{e.Value.Trim()}'");
// Way shifts stay small: one choice is a nudge, not a reputation.
foreach (var (file, doc) in docs)
    foreach (var e in doc.Descendants().Where(x => x.Parent?.Name.LocalName == "ways"))
        if (!float.TryParse(e.Value.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) || Math.Abs(v) > 20f)
            errors.Add($"{Rel(file)}:{Line(e)}: way shift '{e.Value.Trim()}' should be a number between -20 and 20");

// Placeholder sanity in Keyed text
var placeholder = new Regex(@"\{([^{}]*)\}");
foreach (var (k, text) in keyed)
{
    if (text.Count(c => c == '{') != text.Count(c => c == '}')) errors.Add($"Keyed {k}: unbalanced braces");
    foreach (Match m in placeholder.Matches(text))
    {
        var p = m.Groups[1].Value;
        if (!Regex.IsMatch(p, @"^(\d+|[A-Z]+(_[A-Za-z]+)?)$")) errors.Add($"Keyed {k}: odd placeholder {{{p}}}");
        else if (p.Contains('_') && !new[] { "nameDef", "nameFull", "labelShort", "pronoun", "possessive", "objective", "label", "definite", "indefinite", "gender", "kind" }.Contains(p.Split('_')[1]))
            errors.Add($"Keyed {k}: unknown pawn placeholder {{{p}}}");
    }
}

// Placeholders in def flavour text
var wishPh = new HashSet<string> { "SUBJECT", "THING", "THINGBARE", "TARGET", "WISH", "MINE", "AMBITION", "VENUE", "COUNT", "FACTION", "TITLE", "DECREE", "YEARS", "DILEMMA", "TRADITION", "OFFICE", "SKILL", "LOST", "DREAM", "GOAL", "SECRET", "LEAKER", "TELLER", "SPEECH", "ITEM", "QUIRK", "OLDGOAL", "NAME", "VICTIM", "DEED", "DAYS", "RELATION", "DEAD", "BEAST", "ENEMY", "TALE", "PLACE", "FOOD", "FOODS", "WORK", "ROOM", "ILLNESS", "THEIRILLNESS" };
// Camps: the faith a procession follows, the world event refugees fled (CampWords.Fill).
wishPh.UnionWith(new[] { "IDEO", "SITUATION" });
// The calendar's days from what the colony lived through (Calendar/CalendarLived.cs): the camp that left a gift, and
// who a day names besides (the camp's leader, a world event's people, the faith's rite, a captive's captors).
wishPh.UnionWith(new[] { "CAMP", "WHO" });
// The peoples' own camps (Peoples/Events/PeopleCamps.cs, OldPlaces.cs): how many travellers the hostel kept, the old
// place the scholars measured, and what they read in it (CampWorker.Fill).
wishPh.UnionWith(new[] { "GUESTS", "OLDPLACE", "READING" });
// And of round 3 (Peoples/Events3/RoadGang.cs, FieldSickhouse.cs, SpringCalving.cs): the road gang's floor in a word, how
// many the field sickhouse kept, how many calves were born at the calving camp (CampWorker.Fill).
wishPh.UnionWith(new[] { "FLOOR", "PATIENTS", "CALVES" });
// And of round 6 (Peoples/Events6/StormTower.cs, AfterFire.cs): how many storms the storm tower wrote down, how many saplings
// the grove-keepers planted after the fire (CampWorker.Fill).
wishPh.UnionWith(new[] { "STORMS", "PLANTED" });
// And of round 7 (Peoples/Events7/WorkThatStays.cs, LineCrew.cs): the journeymen's work in words, the line crew's mast or tower, the
// news their radio told (CampWorker.Fill).
wishPh.UnionWith(new[] { "WORK", "MAST", "NEWS" });
// And of round 8 (Peoples/Events8/RationPost.cs, LandingParty.cs, FieldLab.cs): how many the ration post fed and the people of the one its
// guards turned away, the places the landing party surveyed, the samples the field lab took (CampWorker.Fill).
wishPh.UnionWith(new[] { "FED", "PEOPLE", "SURVEYED", "SAMPLED" });
// And of round 9 (Peoples/Events9/MechYard.cs, ListeningRing.cs, SurfaceScouts.cs): the loads of rock the mech yard cut, the evenings the
// listening ring sang, the afternoons the vault's scouts were taught (CampWorker.Fill).
wishPh.UnionWith(new[] { "CUT", "NIGHTS", "LESSONS" });
// Magic among the peoples (Peoples/Magic/PeoplesMagicWatch.cs, PeoplesMagic.LetterTags): a caster's class in a word, with its
// article and many of them, and in a letter the classes among the writer's people ("druids and rangers").
wishPh.UnionWith(new[] { "CRAFT", "ACRAFT", "CRAFTS", "AMONG" });
// Beliefs: the feast someone sat through with nothing fit to eat (Beliefs.NoteNothingFit).
wishPh.Add("GATHERING");
// Animals and PokéWorld (Animals/, Integrations/PokeWorldLife.cs): an animal's kind, a species, and an evolution's
// species before and after, and the level a Pokémon reached.
wishPh.UnionWith(new[] { "KIND", "SPECIES", "OLD", "NEW", "LEVEL" });
// Characters (Persona/): what a mark was about, and the other person in it by name (Persona.Shaped, PersonaMarks).
wishPh.UnionWith(new[] { "LABEL", "OTHER" });
// Groups (Social/Groups/): a group's name, the one a friends group is named after, a shared memory's label.
wishPh.UnionWith(new[] { "GROUP", "ANCHOR", "LABEL" });
// Conversations (Social/Talk/): the topic in a few words, and the two who share a memory (SharedMemoryDef text).
wishPh.UnionWith(new[] { "TOPIC", "A", "B" });
// Traits that change (Persona/TraitChanges.cs): the trait as it is after the change, or as it was for one that's gone.
wishPh.Add("TRAIT");
// Faith and the council (Faith/, Dilemmas/DilemmaWorkers_Faith.cs): the faith, the other side's, the altar that stands,
// and what sharpened a clash.
wishPh.UnionWith(new[] { "FAITH", "OTHERFAITH", "ALTAR", "WHY" });
// The weather record (Weather/WeatherBook.cs): the season a journal line sets against last year's.
wishPh.Add("SEASON");
// Elections on a record (Offices/SeatRecords.cs): what a holder promised at the last election, and what the map showed of it since.
wishPh.UnionWith(new[] { "PROMISE", "EVIDENCE" });
// Family names (Social/FamilyNames.cs): a family known by its name in gossip ("Boyds"), and a couple's two last names.
wishPh.UnionWith(new[] { "FAMILY", "LASTA", "LASTB" });
// Moving on (Social/MovingOn.cs): the relative or partner someone would go to.
wishPh.Add("RELATIVE");
// Quiet troubles (Setbacks/Troubles.cs): the body part and the old injury or complaint that aches, and a rival's honor.
wishPh.UnionWith(new[] { "PART", "WHAT", "HONOR" });
// The heart, felt (Heart/HeartFelt.cs): the one close to them who is badly ill.
wishPh.Add("SICK");
// Letters to the neighbours (World/NeighbourLetters.cs): the colonist who wrote, the neighbour's town, the help asked for.
wishPh.UnionWith(new[] { "WRITER", "TOWN", "HELP" });
// The colony's names for its places (Places/PlaceNames.cs): the newest that stands, in the colony's own letters.
wishPh.Add("OURPLACE");
// Conversations with outsiders (Defs/OutsiderTalkDefs/, filled from what is true now by the facts service, Text/Facts/).
wishPh.UnionWith(new[]
{
    "COLONIST", "OUTSIDER", "COLONY", "PEOPLE", "HOMELAND", "WEATHER", "LEADER", "LEADERTITLE", "THEIRTITLE", "OURTITLE", "THEIRROLE", "THEIRFAITH",
    "OURFAITH", "THEIRSKILL", "OURSKILL", "THEIRSPOUSE", "THEIRCHILD", "OURSPOUSE", "OURCHILD", "KIN", "KINWORD", "HEAD", "HEADTITLE", "NOTABLE",
    "NOTABLETITLE", "ILL", "ILLTITLE", "LOSTTITLE", "OLDHEAD", "WROTE", "SITE", "QUEST", "WAR", "PEACEWITH", "WARA", "WARB", "BATTLEA", "BATTLEB",
    "SITUATIONPLACE", "ENDED", "CONDITION", "COOK", "ARTIST", "OURLEADER", "SPEAKER", "DISASTER", "TRADERS", "NEWCOMER", "DAY", "RAIDERS", "BORN",
    "WEDDING", "RESEARCH", "PROJECT", "DEEDNAME", "DEEDBY", "WRONGNAME", "YOURDEEDNAME", "FRIEND", "THEN", "NOW", "NOBLE", "NOBLETITLE",
    "QUESTNOW", "PEACEA", "PEACEB",
    // The colony's hospital once it has a name, and the doctor it trusts most (Facts.Hospital).
    "HOSPITAL", "DOCTOR",
    // The ties between the two sides (Facts.Ties): the party each is toward.
    "FAVOURFOR", "PROMISEDTO", "CLAIMON", "DEBTTO", "FEALTYTO", "GRUDGEAGAINST", "HONOURTO", "FAVOURWHY",
    // A pact or a truce with their people (Diplomacy/FactsPacts.cs): the people it is with.
    "PACTWITH", "TRUCEWITH",
    // The people a time the region is in is about, and what its cause named (Text/Facts/FactsWorld.cs, TimesTold).
    "TIMEPEOPLE", "TIMECAUSE",
    // Captives and envoys (Diplomacy/FactsRansom.cs): the home that held them, their envoy here, the colony's at their town.
    "CAPTOR", "ENVOY", "OURENVOY",
    // Feasts with guests (Diplomacy/FactsFeast.cs): the colony's feast in its words, the champion of the day.
    "FEAST", "CHAMPION",
    // Marriage alliances (Diplomacy/FactsMatch.cs): their spouse, and the colony's.
    "INLAW", "SPOUSEOF",
    // The council's question about a match the colonist is against (Diplomacy/MatchObjection.cs): where the couple would live.
    "LIVES",
    // The council's questions about fealty (Diplomacy/FealtyObjection.cs): the oath in the colony's age.
    "WORD",
    // Wards and hostages (Diplomacy/FactsWards.cs).
    "WARD", "HOSTAGE", "GUARDIAN",
    // The colony's renown (Diplomacy/FactsRenown.cs): what it is known for, how far, and the speaker's own name for their
    // deeds. The houses' HOUSE and THEIRHOUSE went with them (5 November 2026): nothing fills them.
    "KNOWNFOR", "RENOWN", "KNOWNAS",
    // The region (Facts.Region): their town's fortune and what moved it, its founding, a new town near the colony and its people.
    "FORTUNE", "FORTUNEWHY", "FOUNDER", "MOTHERTOWN", "WHYFOUNDED", "NEWTOWN", "NEWTOWNPEOPLE",
    // Trading posts near the colony (World/Region/TradingPostFacts.cs): a post, its kind, its people, its keeper.
    "POST", "POSTKIND", "POSTPEOPLE", "KEEPER",
    // A hamlet under the colony's protection (World/Region/HamletFacts.cs): its name, its word by their age, its people.
    "HAMLET", "HAMLETWORD", "HAMLETPEOPLE",
    // What stands near the colony and what their town has been through (World/Region/RegionNearFacts.cs): a raiders' camp
    // (its kind, its people), a ruin (its old name, its people), a town of theirs given up lately, the event at their town.
    "RAIDCAMP", "RAIDCAMPPEOPLE", "RUINNAME", "RUINPEOPLE", "GIVENUP", "TOWNSITUATION",
    // A town the colony was (Colonies/TownAfterFacts.cs): the colony it was, and the years since the hand-over in words;
    // the colony's own news of many colonies (this home's mother, a home handed over and its people, a town come back).
    "OLDCOLONY", "YEARSSINCE", "MOTHERCOLONY", "HANDEDOVER", "HANDEDPEOPLE", "TOOKBACK",
    // Another people's world event, heard of on the road (Text/Facts/FactsMath.cs, AddHeard): its name, where, whose.
    "HEARD", "HEARDPLACE", "HEARDPEOPLE"
});
// Rimfolk's events about a people (FactScene.Event): what their people remember of the colony, in words.
wishPh.UnionWith(new[] { "DEED", "WRONG", "DEEDNAME", "WRONGNAME" });
// What a people remembers of single colonists (World/ColonistMemory.cs): the colonist they hold most against, by name.
wishPh.Add("FOE");
// The words around them (Rimfolk_Pool_OutsiderSays): the colonist who asked the same thing before.
wishPh.Add("ASKER");
// Travelers who seek out the remote (Camps/CampSeekers.cs): what of the land they came for.
wishPh.Add("SEEK");
// Invitations (Missions/InviteForms.cs): the host by their title, the rite of the day, the colony's titled guest.
wishPh.UnionWith(new[] { "HOST", "RITE", "GUEST" });
// The third round's questions (Dilemmas/DilemmaWorkers_Variety3.cs, DilemmaContextMore): the plain stuff beside the fine
// one, and the two studies the colony could take up.
wishPh.UnionWith(new[] { "PLAIN", "STUDY1", "STUDY2" });
// Banishment by the council (Social/BanishDilemmas.cs): how many fights and with whom, the council's voices, the answer
// that sends them away by the colony's age.
wishPh.UnionWith(new[] { "FIGHTS", "WITH", "VOICES", "BANISH" });
var pawnPrefixes = new HashSet<string> { "PAWN", "FOR", "OTHER", "ENVIED", "ABOUT", "A", "B", "PET", "LEAKER", "TELLER", "X", "SLAYER", "BABY", "THIRD" };
// The colonist a people remembers by name (World/KinMemory.cs: events, world events, camps).
pawnPrefixes.Add("FRIEND");
// Gossip and reputation (Social/Gossip/): the one a story is about, a deed's detail, and the date in a deed's name.
pawnPrefixes.Add("SUBJECT");
// The holder of the seat whose work a council question is about (Offices/SeatCalls.cs).
pawnPrefixes.Add("HOLDER");
wishPh.UnionWith(new[] { "DETAIL", "DATE" });
// A colonist asking for a better weapon (Weapons/WeaponAsks.cs, Rimfolk_Pool_WeaponAsk): the weapon and where it lies ({PLACE}).
wishPh.Add("WEAPON");
// A colonist proposing a trade of weapons (Weapons/WeaponAsks.cs, Rimfolk_Pool_WeaponTrade): the other's weapon ({MINE} is the speaker's).
wishPh.Add("THEIRS");
// A colonist asking for better clothes (Apparel/ApparelAsks.cs, Rimfolk_Pool_ApparelAsk): the piece, and where it lies ({PLACE}).
wishPh.Add("APPAREL");
// Letters that read like letters (Letters/LetterForm.cs, Rimfolk_Pool_Letter*): the writer and the one written to, the
// title of the one written to, their council, the purpose, a dealing's name, a request's goods, a pact, a truce's term,
// a captive, two of the colony's and theirs (an exchange, a match), the one who wrote it down for someone who can't.
wishPh.UnionWith(new[] { "FROM", "TO", "TOTITLE", "COUNCIL", "PURPOSE", "DEAL", "GOODS", "PACT", "TERM", "CAPTIVE", "OURS", "HELPER" });
// Letters of many shapes (Letters/LetterFormShapes.cs, Rimfolk_Letters_*.xml): one of the wild animals of the land round
// the writer (with its article) and its plural, one of its wild plants, one of its trees, their faith's god, the answer to a riddle owed.
wishPh.UnionWith(new[] { "ANIMAL", "ANANIMAL", "ANIMALS", "PLANT", "TREE", "DEITY", "ANSWER" });
// The gods (Gods/Gods.cs, Fill and Args): a god's name, its epithet, and what it is ("goddess of the harvest"), in
// letters (Gods/GodWords.cs, Letter) and the words colonists say to their god (Rimfolk_Pool_SayGod).
wishPh.UnionWith(new[] { "GOD", "GODEPITHET", "GODOF" });
// Worship of the gods (Gods/Worship/WorshipCouncil.cs, GodDilemmaContext): a council question's second and third god.
wishPh.UnionWith(new[] { "GOD2", "GOD3" });
// The gods as a neighbour writes of them (Gods/GodTales.cs, Letter): one of their stories retold, a god's hand they heard of at the colony.
wishPh.UnionWith(new[] { "GODTALE", "GODHAND" });
// The gods in the wider world (Gods/World/): the god of a sign or curse their letter tells of, a myth's two gods, the god and
// people their holy war is against (GodLetters.Shape); a holy place on the colony's land (GodCamps); a myth told at supper.
wishPh.UnionWith(new[] { "SIGNGOD", "SIGNGODEPITHET", "MYTHGOD", "MYTHOTHER", "ENEMYGOD", "ENEMYPEOPLE", "SITE" });
// What the colony says when a god acts (Rimfolk_Pool_GodWorld): who it is about.
wishPh.UnionWith(new[] { "KILLER", "OFFENDER", "GIFTED" });
// Each colonist's own gods (Gods/Belief/PawnGodsActs.cs, Rimfolk_Pool_Belief_Rival): the other devotee's god in a quarrel.
wishPh.UnionWith(new[] { "RIVAL" });
// The saints (Gods/Saints/SaintsCouncil.cs, SaintDilemmaContext; Saints.Args): a saint's title, and what the council would name them.
wishPh.UnionWith(new[] { "SAINT", "ASAINT" });
// A correspondence that builds up (Letters/LetterThreads.cs, Rimfolk_Letters_Familiar, _Thread): an earlier letter's
// thread in words, the one written to by full name and by a short one, the colonist who usually wrote.
wishPh.UnionWith(new[] { "RE", "TOFULL", "TONICK", "LASTPEN" });
// Each god's own happenings (Gods/OnMap/Own*.cs, Rimfolk_Pool_GodOwnSaid): the colony's youngest the white beast bows to,
// which way from the colony something fell.
wishPh.UnionWith(new[] { "YOUNG", "WAY" });
// Revel's own happenings and the god in a cup (Gods/OnMap/OwnRevel.cs, RevelCup.cs, Rimfolk_Pool_GodRevel_Say): the drug or
// drink someone took, or got up in the night for.
wishPh.UnionWith(new[] { "DRUG" });
// Storylines (Storylines/Storylines.cs, Fill): the person who asked by name, the second people, a sum, and the traps and lengths
// of wall a part asks for ({RIVAL}, {NAME}, {KIND} and {WAY} are above).
wishPh.UnionWith(new[] { "GIVER", "OTHERPEOPLE", "SILVER", "TRAPS", "WALLS" });
// Vanilla Aspirations Expanded's aim reached (ColonyLife/ModAims.cs, Rimfolk_Journal_ModAim): the aim, as the mod names it.
wishPh.Add("AIM");
// The council's integrations, part 1 (Offices/SeatCalls.cs, Interplay/Interplay_Seats.cs): the weight of office's hard call,
// and the crop the reeve found blight in.
wishPh.UnionWith(new[] { "CALL", "CROP" });
// The land and its life (Animals/HerdCount.cs, Immersion/SickCup.cs, Defense/DefenseLinesWatch.cs): the days the hay and
// kibble last and last winter's cold at the autumn count, the drink brought to the sick, the defense line an animal fought at.
wishPh.UnionWith(new[] { "FEED", "WINTER", "DRINK", "LINE" });
// The world brought home (World/Home/WorldHome.cs): the world event that made a quest likelier and where it is (WorldSteer),
// and the people of an encounter's world event (WorldSeason.Fill; {SITUATION} and {SITUATIONPLACE} are above).
wishPh.UnionWith(new[] { "WSNAME", "WSPLACE", "SITUATIONPEOPLE" });
// The gods between the colony's people (Gods/OnMap/Between/, Rimfolk_Pool_GodBetween_Say): the machine mended or talked to,
// the coat carried to the cold, the one seen whispering at the edge, the light that went out.
wishPh.UnionWith(new[] { "MACHINE", "COAT", "WHISPERER", "LIGHT" });
// The peoples and their ties (World/KinNews.cs, DilemmaContextKin): the world event at the town a council question is about.
wishPh.Add("EVENT");
// Colony life's variety, part 1 (CouncilLife/): the two wishes for one pile of stuff, the two names a newborn could have,
// and the deputy who does a seat's work for its holder.
wishPh.UnionWith(new[] { "WISHA", "WISHB", "NAMEA", "NAMEB" });
pawnPrefixes.Add("DEPUTY");
// Colony life's variety, part 2 (LifeVariety/): the gift handed over on the giving day (GivingDay.cs), and the candidates two
// people lean to in the council's seasons' social events (CouncilSeasons.cs).
wishPh.UnionWith(new[] { "GIFT", "CANDIDATE" });
// The content round 4's camps (Camps/CampRound4.cs, CampWorker.Fill): the field the fire-watchers cut a break round, the
// instrument the makers sell, the fowlers' birds.
wishPh.UnionWith(new[] { "FIELD", "INSTRUMENT", "BIRDS" });
// The content round 5's moments together (Social/Round5Together.cs, R5TMemoryEffect): the year a shared memory's
// label names ({SEASON} is above).
wishPh.Add("YEAR");
// A tree not of this land (Nature/StrangeTreeCouncil.cs, DilemmaContextStrangeTree): the land trees like it grow wild in.
wishPh.Add("LAND");
// The times' stories (Immersion/StateSpeech.cs, Rimfolk_Pool_SayTimesStories): what the running time's cause named, a town,
// a people, the great beast or the animal found dead.
wishPh.Add("CAUSE");
// The living land's ties (Nature/TiesCouncil.cs, TiesContext): what the land's record shows, in its own words ({FIELD},
// {TREE}, {CROP}, {SEASON}, {WAY} and {SILVER} are above).
wishPh.Add("TREND");
// What follows the peoples' visits (Peoples/After/PeopleAfter.cs): how long ago a visitor was turned away, and the order's
// book of raiders it carried off and the colony kept ({NAME} is above).
wishPh.UnionWith(new[] { "WHEN", "CARRIED", "KEPT" });
var pawnSuffixes = new HashSet<string> { "nameDef", "nameFull", "labelShort", "pronoun", "possessive", "objective", "label", "definite", "indefinite", "gender", "kind" };
foreach (var (file, doc) in docs)
{
    foreach (var el in doc.Descendants())
    {
        if (el.HasElements) continue;
        var root = el.AncestorsAndSelf().Last(a => a.Parent == doc.Root);
        bool isAmbition = root.Name.LocalName.EndsWith("AmbitionDef");
        // What reaching an ambition sets going (achievedEffects, ColonyLife/AmbitionScenes.cs) is told as an answer is: A the one
        // who proposed it, B the one who leads it.
        bool inScene = isAmbition && el.Ancestors().Any(a => a.Name.LocalName == "achievedEffects");
        bool isRule = el.Parent?.Name.LocalName == "rulesStrings";
        if (isRule) continue;
        foreach (Match m in placeholder.Matches(el.Value))
        {
            var p = m.Groups[1].Value;
            bool ok;
            if (p.Contains('_'))
            {
                var parts = p.Split('_');
                ok = parts.Length == 2 && pawnPrefixes.Contains(parts[0]) && pawnSuffixes.Contains(parts[1])
                     && (!isAmbition || parts[0] == "PAWN" || inScene && (parts[0] == "A" || parts[0] == "B"));
            }
            else ok = !isAmbition && wishPh.Contains(p);
            if (!ok) errors.Add($"{Rel(file)}:{Line(el)}: unexpected placeholder {{{p}}}");
        }
    }
}

// ---------- Textures ----------
foreach (var (file, doc) in docs)
{
    foreach (var el in doc.Descendants().Where(x => x.Name.LocalName is "symbol" or "iconPath"))
    {
        var tex = Path.Combine(modRoot, "Textures", el.Value.Trim() + ".png");
        if (!File.Exists(tex)) errors.Add($"{Rel(file)}:{Line(el)}: texture {el.Value} not found in Textures/");
    }
}

// Interface icons, loaded by name in UI/UiKit.cs (Icons.Load); made by Tools/make_icons.py.
foreach (Match m in Regex.Matches(src, "\\bLoad\\(\"([A-Za-z0-9]+)\"\\)"))
{
    var tex = Path.Combine(modRoot, "Textures", "ColonyCouncil", "Icons", m.Groups[1].Value + ".png");
    if (!File.Exists(tex)) errors.Add($"C#: icon {m.Groups[1].Value} not found in Textures/ColonyCouncil/Icons/ (run Tools/make_icons.py)");
}

// ---------- Report ----------
foreach (var w in warnings.Distinct()) Console.WriteLine("WARN  " + w);
foreach (var e in errors.Distinct()) Console.WriteLine("ERROR " + e);
Console.WriteLine($"\n{docs.Count} def files, {modDefs.Values.Sum(s => s.Count)} defs, {keyed.Count} keys. {errors.Distinct().Count()} error(s), {warnings.Distinct().Count()} warning(s).");
return errors.Count == 0 ? 0 : 1;
