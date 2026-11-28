using System;
using System.IO;
using System.Linq;

/// <summary>
/// Quiet Wonders' sleeping rooms switched like a lamp (Source/ColonyCouncil/Integrations/QuietWondersLights.cs): found by
/// name and soft (its fields' shapes checked before the patch is made), the darkness set to where it is heading before its
/// own drawing, its fade kept when anything differs; the setting and its words.
/// </summary>
public static class QuietWondersLightsTests
{
    public static int Run(Action<bool, string> check)
    {
        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "Quiet Wonders' sleeping rooms: " + what);
        }
        string code = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "Integrations", "QuietWondersLights.cs"));
        C(code.Contains("\"QuietWonders.QWLife\"") && code.Contains("\"roomDim\"") && code.Contains("\"asleepRooms\"") && code.Contains("GenTypes.GetTypeInAnyAssembly"),
            "its life of the colony, a room's darkness and the rooms asleep, found by name");
        C(code.Contains("dimField.FieldType != typeof(Dictionary<int, float>)") && code.Contains("asleepField.FieldType != typeof(HashSet<int>)")
          && code.Contains("public static bool Prepare() => QuietWondersLights.Target() != null"), "no patch unless its fields are of the shapes Rimfolk knows");
        C(code.Contains("foreach (int id in asleep) dim[id] = 1f;") && code.Contains("dim[id] = 0f;"), "dark at once for a room asleep, light at once for the rest");
        C(code.Contains("public static void Prefix()") && code.Contains("if (RimfolkPatches.On && QuietWondersLights.On) QuietWondersLights.Switch();"),
            "before its own drawing, only with the setting and the deeper hooks on");
        C(code.Contains("failed = true;") && code.Contains("CouncilLog.ErrorOnce") && !code.Contains("Messages.Message"), "an error leaves its own fade from then on, logged once; no messages");
        string settings = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "CouncilSettings.cs"));
        string catalog = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "SettingsCatalog.cs"));
        C(settings.Contains("public bool quietWondersLightSwitch = true;") && settings.Contains("Scribe_Values.Look(ref quietWondersLightSwitch, \"quietWondersLightSwitch\", true);")
          && catalog.Contains("Mod(Toggle(\"quietWondersLightSwitch\", \"CC_Settings_QWLightSwitch\", \"CC_SetNote_QWLightSwitch\", \"deepHooks\"), QuietWondersId)")
          && catalog.Contains("QuietWondersId = \"choco.quietwonders\""), "a setting, on by default, under Quiet Wonders on the other mods' page");
        string keyed = string.Join("\n", Directory.GetFiles(Path.Combine(root, "Languages", "English", "Keyed"), "*.xml").Select(File.ReadAllText));
        C(new[] { "CC_Settings_QWLightSwitch", "CC_Settings_QWLightSwitch_Tip", "CC_SetNote_QWLightSwitch", "CC_SetSec_Mod_QuietWonders" }.All(k => keyed.Contains("<" + k + ">")), "its words are there");
        return n;
    }
}
