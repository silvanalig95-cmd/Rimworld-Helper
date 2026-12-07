using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of what follows the peoples' visits, later (docs/content-B1-proposals.md, proposals 11 to 13): one of
    /// the colony's own dead mourned with a people (who was closest, the second people who knows the first came, the tree
    /// the Mossborn planted at the grave). Shared with the tests (Tools/Tests/PeopleLateTests.cs); nothing here knows the game.
    /// </summary>
    public static class PeopleLateMath
    {
        public const int HourTicks = 2500, DayTicks = 60000;

        // ================= Proposal 11: when one of ours dies =================

        /// <summary>A colonist this well disposed to the dead (or kin, or their partner) was close to them.</summary>
        public const int FriendOpinion = 20;

        /// <summary>How close a colonist was to the dead: 3 their partner, 2 their kin, 1 a friend, 0 not close.</summary>
        public static int Closeness(bool partner, bool kin, int opinion) => partner ? 3 : kin ? 2 : opinion >= FriendOpinion ? 1 : 0;

        /// <summary>The tag of the closest one's line at the grave (Rimfolk_Pool_MournClosest), by how close they were.</summary>
        public static string ClosestTag(int closeness) => closeness >= 3 ? "partner" : closeness == 2 ? "kin" : closeness == 1 ? "friend" : null;

        /// <summary>A grave mourned at is shown once in this many hours (the vigil and the bell's moment are the same funeral).</summary>
        public const int MournedAgainHours = 12;

        /// <summary>The candle at the grave burns from dusk through the night after the funeral (it only shows after dark).</summary>
        public const int CandleHours = 18;

        /// <summary>A second people mourning the same dead knows the first came when that was within this many days.</summary>
        public const int SecondWithinDays = 60;

        /// <summary>Their visitor says so this long after the answer (once at the gate, before the walk to the grave).</summary>
        public const int SecondAfterTicks = HourTicks / 2;

        /// <summary>The second people's line is let go of when it can't be said within this many hours.</summary>
        public const int SecondDropHours = 6;

        /// <summary>The trees the Mossborn planted at the colony's graves kept, the newest this many.</summary>
        public const int MaxDeadTrees = 12;

        /// <summary>A tree for the dead, as kept: the tree's id, the dead's id and name, the people who planted it.</summary>
        public static string TreeEntry(int treeId, int deadId, string deadName, int factionId) =>
            treeId + "|" + deadId + "|" + Clean(deadName) + "|" + factionId;

        public static bool ParseTree(string entry, out int treeId, out int deadId, out string deadName, out int factionId)
        {
            treeId = deadId = factionId = -1;
            deadName = null;
            var parts = (entry ?? "").Split('|');
            if (parts.Length != 4 || !int.TryParse(parts[0], out treeId) || !int.TryParse(parts[1], out deadId) || !int.TryParse(parts[3], out factionId)) return false;
            deadName = parts[2];
            return treeId >= 0;
        }

        private static string Clean(string s) => (s ?? "?").Replace("|", "/");

        /// <summary>Adds a tree for the dead (the same tree again replaces its entry), the oldest let go past the cap.</summary>
        public static void KeepTree(List<string> trees, string entry)
        {
            if (trees == null || !ParseTree(entry, out int id, out _, out _, out _)) return;
            trees.RemoveAll(t => ParseTree(t, out int other, out _, out _, out _) && other == id);
            trees.Add(entry);
            while (trees.Count > MaxDeadTrees) trees.RemoveAt(0);
        }

        /// <summary>The entry of this tree, or null.</summary>
        public static string TreeOf(List<string> trees, int treeId)
        {
            if (trees == null) return null;
            foreach (var t in trees)
                if (ParseTree(t, out int id, out _, out _, out _) && id == treeId) return t;
            return null;
        }

        /// <summary>The Mossborn's note when the colony cuts down the tree they planted at a grave: a small wrong, under a debt's size.</summary>
        public const int FelledWeight = 4;
    }
}
