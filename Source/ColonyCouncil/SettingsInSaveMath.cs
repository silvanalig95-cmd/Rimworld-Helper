using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// Rimfolk's settings kept in each save (SettingsInSave.cs), the parts with no game types in them so Tools/Tests can check
    /// them: which settings stay on this computer and why, which a save carries, which a save's copy puts in force, and the
    /// settings window's line at its top.
    /// </summary>
    public static class SettingsInSaveMath
    {
        /// <summary>The save's node for the settings, inside the Council component's.</summary>
        public const string Node = "rimfolkSettings";

        /// <summary>Its list of every setting the Rimfolk that wrote it carried (no setting may have this name).</summary>
        public const string CarriedKey = "carried";

        /// <summary>
        /// The fields of CouncilSettings that belong to this computer rather than to the colony, and why: never written to a
        /// save or read from one (CouncilSettings.ExposeLocal scribes them into the settings file only). The player kept the
        /// portrait library's folder, the panels' places on the screen and the text size on the computer (3 December 2026);
        /// the rest are the screen's layout, a file of this computer's, or a library meant for every save.
        /// </summary>
        public static readonly Dictionary<string, string> Local = new Dictionary<string, string>
        {
            ["portraitFolder"] = "the portrait library's folder, a place on this computer",
            ["savedRooms"] = "the rooms the player saved from a map, kept so they can be planned in any save",
            ["hudPanels"] = "each on-screen panel's place and options",
            ["hudVersion"] = "the version of the panels' layout, for its one-time moves; it goes with the panels' places",
            ["windowPlaces"] = "where each of Rimfolk's windows was left on the screen and how big",
            ["slowButtonsX"] = "where the slow-time buttons were dragged to on the screen, across",
            ["slowButtonsY"] = "where the slow-time buttons were dragged to on the screen, down",
            ["inspectPortraitSize"] = "the large portrait's size on the screen, set by dragging its corner",
            ["windowSize"] = "Rimfolk's windows standard or large, as the screen has room",
            ["almanacTextSize"] = "the Almanac's text size",
            ["hudFont"] = "the on-screen panels' text size",
            ["hoverScale"] = "the hover card's size on the screen",
            ["lastSeenVersion"] = "the Rimfolk version last seen on this computer, so the update letter comes once per update and an older save does not bring it back",
            ["haulImported"] = "whether the standalone Harvest and Haul's settings file on this computer was read"
        };

        public static bool IsLocal(string field) => field != null && Local.ContainsKey(field);

        /// <summary>The settings a save carries: every field but those that stay on this computer, in their order.</summary>
        public static List<string> Carried(IEnumerable<string> fields) => fields.Where(f => !IsLocal(f)).ToList();

        /// <summary>
        /// The fields a save's copy puts in force: those this Rimfolk carries that the save knew when it was written
        /// (<paramref name="known"/>, its own list). A value at its default is not written, so a field the save knew and left
        /// out stands at its default. A field added to Rimfolk since, or one kept on this computer now, keeps the value already
        /// in force. A copy without its list (made by hand) puts in force the settings written in it (<paramref name="written"/>).
        /// </summary>
        public static List<string> ToCopy(IEnumerable<string> carriedNow, ICollection<string> known, ICollection<string> written)
        {
            var from = known ?? written;
            if (carriedNow == null || from == null) return new List<string>();
            var set = new HashSet<string>(from);
            return carriedNow.Where(f => !IsLocal(f) && set.Contains(f)).ToList();
        }

        /// <summary>
        /// What a save's copy changes, worked out before anything is set: each field to copy whose value in the save
        /// (<paramref name="inSave"/>, read into a fresh settings object, so a field left out stands at its default) differs from
        /// the one in force (<paramref name="inForce"/>).
        /// </summary>
        public static List<KeyValuePair<string, object>> Changes(IEnumerable<string> carriedNow, ICollection<string> known, ICollection<string> written,
            Func<string, object> inForce, Func<string, object> inSave)
        {
            var list = new List<KeyValuePair<string, object>>();
            foreach (var f in ToCopy(carriedNow, known, written))
            {
                object v = inSave(f);
                if (!Same(inForce(f), v)) list.Add(new KeyValuePair<string, object>(f, v));
            }
            return list;
        }

        /// <summary>Equal as settings: numbers to a hair (sliders step by 0.05 at the finest), lists by their entries.</summary>
        public static bool Same(object a, object b)
        {
            if (a is float fa && b is float fb) return Math.Abs(fa - fb) < 0.0001f;
            if (a is string || b is string) return Equals(a, b);
            if (a is IEnumerable ea && b is IEnumerable eb) return ea.Cast<object>().SequenceEqual(eb.Cast<object>());
            return Equals(a, b);
        }

        // ---------------- The settings window's line ----------------

        /// <summary>The line's height and the gap under it, at the top of the settings window.</summary>
        public const float LineHeight = 28f, LineGap = 6f;

        /// <summary>The line: this colony's own settings, kept in its save, while a game is loaded; else the starting point for new games.</summary>
        public static string LineKey(bool gameLoaded) => gameLoaded ? "CC_SetUI_InSave_Colony" : "CC_SetUI_InSave_NewGames";

        /// <summary>Its tooltip: what that means, and what stays on this computer.</summary>
        public static string TipKey(bool gameLoaded) => gameLoaded ? "CC_SetUI_InSave_Colony_Tip" : "CC_SetUI_InSave_NewGames_Tip";

        /// <summary>The pill before the line at the main menu (with a game loaded, the colony's own chip stands there).</summary>
        public const string NewGamesPillKey = "CC_SetUI_InSave_NewGamesPill";

        /// <summary>The tooltip's last part, the same either way: what stays on this computer.</summary>
        public const string LocalTipKey = "CC_SetUI_InSave_Local_Tip";

        /// <summary>Every key the line uses.</summary>
        public static readonly string[] Keys =
        {
            "CC_SetUI_InSave_Colony", "CC_SetUI_InSave_NewGames", "CC_SetUI_InSave_Colony_Tip", "CC_SetUI_InSave_NewGames_Tip", NewGamesPillKey, LocalTipKey
        };
    }
}
