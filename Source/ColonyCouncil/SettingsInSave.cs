using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyCouncil
{
    /// <summary>
    /// Rimfolk's settings kept in each save (the player, 3 December 2026: "i'd rather have everything in the save", and "so
    /// that i can save my current run, and when i launch it on my other computer the next time, it uses the same settings
    /// right away"). The settings in force and the settings file on this computer stay one and the same:
    /// <list type="bullet">
    /// <item>Saving a game writes the settings in force into it, under the Council component as "rimfolkSettings".</item>
    /// <item>Loading one puts its settings in force as its first part is read (before the world, the maps and every
    /// FinalizeInit), then, once the load is done, writes them to the file and applies again what is set up from the
    /// settings (the events' pools, PokéWorld's parts, every storyteller's pace, the bottom bar), so a new game starts from
    /// the settings last used.</item>
    /// <item>A save from before has no copy: the settings in force stay, and go into it at its next save.</item>
    /// <item>Settings changed in a game are written to the file as always and go into the save at its next save.</item>
    /// </list>
    /// What belongs to this computer rather than the colony (the screen's layout, the text size, the portrait library's
    /// folder: SettingsInSaveMath.Local) is never written to a save or read from one. A value at its default is not written
    /// (the game's Scribe leaves it out), so the copy names every setting it carries: a setting added to Rimfolk later keeps
    /// the value in force when an older save is loaded, while one the save knew and left out goes back to its default.
    /// </summary>
    public static class SettingsInSave
    {
        /// <summary>
        /// True while the settings are written to a game's save or read from one: CouncilSettings.ExposeData then leaves out
        /// what stays on this computer, and the one-time merges it makes in an older settings file.
        /// </summary>
        public static bool InGameSave;

        /// <summary>The settings a loaded save changed, to write to the file and apply once the load is done.</summary>
        private static List<string> changedOnLoad;

        private static Dictionary<string, FieldInfo> fields;
        private static List<string> carried;

        /// <summary>Every setting, by its field's name (each is saved under its own name: Tools/Tests, SettingsTests).</summary>
        private static Dictionary<string, FieldInfo> Fields =>
            fields ??= typeof(CouncilSettings).GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(f => !f.IsInitOnly).ToDictionary(f => f.Name);

        /// <summary>The settings a save carries: all but those that stay on this computer.</summary>
        private static List<string> Carried => carried ??= SettingsInSaveMath.Carried(Fields.Keys);

        /// <summary>From CouncilGameComponent.ExposeData, before anything of the colony's: written when saving, put in force when loading.</summary>
        public static void Expose()
        {
            if (Scribe.mode == LoadSaveMode.Saving) Write();
            else if (Scribe.mode == LoadSaveMode.LoadingVars) Read();
        }

        private static void Write()
        {
            var s = ColonyCouncilMod.Settings;
            if (s == null || !Scribe.EnterNode(SettingsInSaveMath.Node)) return;
            try
            {
                InGameSave = true;
                // Every setting carried, by name ("carried" is SettingsInSaveMath.CarriedKey, written out for the save size
                // estimate): one at its default is not written below, and by this list a later Rimfolk tells "at its default"
                // from "not known when this was saved".
                var carriedNames = new List<string>(Carried);
                Scribe_Collections.Look(ref carriedNames, "carried", LookMode.Value);
                s.ExposeData();
            }
            finally
            {
                InGameSave = false;
                Scribe.ExitNode();
            }
        }

        private static void Read()
        {
            changedOnLoad = null;
            var s = ColonyCouncilMod.Settings;
            // A save from before: the settings in force stay, and go into it at its next save.
            if (s == null || Scribe.loader?.curXmlParent?[SettingsInSaveMath.Node] == null) return;
            List<string> carriedNames = null;
            var written = new List<string>();
            try
            {
                var fromSave = new CouncilSettings();
                if (!Scribe.EnterNode(SettingsInSaveMath.Node)) return;
                try
                {
                    InGameSave = true;
                    foreach (XmlNode child in Scribe.loader.curXmlParent.ChildNodes)
                        if (child is XmlElement) written.Add(child.Name);
                    Scribe_Collections.Look(ref carriedNames, "carried", LookMode.Value);
                    // Read into a fresh copy: the game sets a setting the save left out to its default, which is what the save
                    // meant for one it knew, and the copy then keeps the value in force for one it did not.
                    fromSave.ExposeData();
                }
                finally
                {
                    InGameSave = false;
                    Scribe.ExitNode();
                }
                // Worked out before anything is set, so a fault leaves the settings in force as they were.
                var changes = SettingsInSaveMath.Changes(Carried, carriedNames, written, f => Fields[f].GetValue(s), f => Fields[f].GetValue(fromSave));
                foreach (var c in changes) Fields[c.Key].SetValue(s, c.Value);
                if (changes.Count > 0) changedOnLoad = changes.Select(c => c.Key).ToList();
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("this colony's settings from its save (the settings on this computer stay in force)", e);
            }
        }

        /// <summary>
        /// From CouncilGameComponent.FinalizeInit, once the save has been read: when it changed the settings, they are written
        /// to the file (the settings last used, which a new game starts from) and what is set up from them is applied again,
        /// once the load is done. Writing the file is a session of the game's Scribe of its own, so never while a save is read.
        /// </summary>
        public static void Loaded()
        {
            if (changedOnLoad == null) return;
            LongEventHandler.ExecuteWhenFinished(AfterLoad);
        }

        private static void AfterLoad()
        {
            var ids = changedOnLoad;
            changedOnLoad = null;
            if (ids == null || ids.Count == 0) return;
            try
            {
                // The file, and with it what changes def data: the events' pools, PokéWorld's parts, every storyteller's pace.
                LoadedModManager.GetMod<ColonyCouncilMod>()?.WriteSettings();
                // What the settings window applies at once: the bottom bar's buttons and their order.
                SettingsAccess.AfterChange(ids);
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("applying this colony's settings after loading its save", e);
            }
        }

        // ---------------- The settings window's line ----------------

        /// <summary>
        /// The line at the top of the settings window: whose settings these are. With a game loaded, the colony's own (the
        /// colony's chip, its icon and name in its colour), kept in its save; at the main menu, the starting point for new
        /// games, a loaded save using its own. Its tooltip says what that means and what stays on this computer. Returns the
        /// room left under it.
        /// </summary>
        public static Rect DrawLine(Rect inRect)
        {
            float h = SettingsInSaveMath.LineHeight;
            var r = new Rect(inRect.x, inRect.y, inRect.width, h);
            try
            {
                bool loaded = Current.ProgramState == ProgramState.Playing && Current.Game != null;
                var colony = loaded ? Faction.OfPlayerSilentFail : null;
                UiKit.Card(r, colony != null ? colony.Color : UiKit.Gold, false, false);
                float x = r.x + 10f;
                if (colony != null)
                    x += UiKit.FactionChip(x, r.y + (h - 22f) / 2f, colony, 22f, Mathf.Min(240f, r.width * 0.35f)) + 10f;
                else
                    x += UiKit.Pill(x, r.y + (h - UiKit.PillHeight) / 2f, SettingsInSaveMath.NewGamesPillKey.Translate(), UiKit.Gold, Icons.Colony) + 10f;
                var text = new Rect(x, r.y, Mathf.Max(0f, r.xMax - x - 8f), h);
                UiKit.LabelFit(text, SettingsInSaveMath.LineKey(loaded).Translate().Resolve(), UiKit.Ink);
                TooltipHandler.TipRegion(text, SettingsInSaveMath.TipKey(loaded).Translate().Resolve() + "\n\n" + SettingsInSaveMath.LocalTipKey.Translate().Resolve());
            }
            catch (Exception e)
            {
                CouncilLog.ErrorOnce("the settings window's line about the save", e);
            }
            float below = h + SettingsInSaveMath.LineGap;
            return new Rect(inRect.x, inRect.y + below, inRect.width, Mathf.Max(0f, inRect.height - below));
        }
    }
}
