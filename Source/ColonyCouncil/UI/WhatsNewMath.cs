using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// Which of What's new's rounds the player missed (UI/WhatsNew.cs): the letter after an update shows the newest round's
    /// points and, when more than one update came since the version the player last saw, names the others too, so a player
    /// who skipped a few updates sees what each was about. Free of game types, so Tools/Tests can check it.
    /// </summary>
    public static class WhatsNewMath
    {
        /// <summary>At most this many earlier rounds are named in the letter; the rest are counted.</summary>
        public const int MostNamed = 8;

        /// <summary>
        /// Two versions ("0.360.0") compared part by part as numbers: below 0 if <paramref name="a"/> is older, 0 if the
        /// same, above 0 if newer; null when either is not a version of numbers.
        /// </summary>
        public static int? Compare(string a, string b)
        {
            var pa = Parts(a);
            var pb = Parts(b);
            if (pa == null || pb == null) return null;
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int x = i < pa.Length ? pa[i] : 0, y = i < pb.Length ? pb[i] : 0;
                if (x != y) return x < y ? -1 : 1;
            }
            return 0;
        }

        private static int[] Parts(string v)
        {
            if (string.IsNullOrEmpty(v)) return null;
            var raw = v.Trim().Split('.');
            var parts = new int[raw.Length];
            for (int i = 0; i < raw.Length; i++)
                if (!int.TryParse(raw[i], out parts[i]) || parts[i] < 0) return null;
            return parts;
        }

        /// <summary>
        /// The rounds after the newest (indexes into <paramref name="versions"/>, newest first) that are newer than
        /// <paramref name="lastSeen"/>: the updates the player missed besides the newest. None when the version last seen is
        /// unknown, isn't a version, or is no older than the newest round (a player going back to an older Rimfolk); it
        /// stops at the first round without a version or at the one last seen.
        /// </summary>
        public static List<int> MissedBesidesNewest(IList<string> versions, string lastSeen)
        {
            var missed = new List<int>();
            if (versions == null || versions.Count < 2 || string.IsNullOrEmpty(lastSeen)) return missed;
            int? newest = Compare(versions[0], lastSeen);
            if (newest == null || newest.Value <= 0) return missed;
            for (int i = 1; i < versions.Count; i++)
            {
                int? c = Compare(versions[i], lastSeen);
                if (c == null || c.Value <= 0) break;
                missed.Add(i);
            }
            return missed;
        }

        /// <summary>How many of the missed rounds are named (the rest are counted in one line).</summary>
        public static int Named(int missed) => Math.Min(Math.Max(0, missed), MostNamed);

        /// <summary>
        /// What loading a save brings when the version running may not be the one last seen (WhatsNewLetter.LoadedGame):
        /// nothing when it is the same (or the game gives no version); the version only marked as seen for a save Rimfolk
        /// was just added to (its welcome letter comes) or with the letter switched off; the welcome letter for a player
        /// who has never seen a version of Rimfolk on this computer (no version last seen) loading a save that already had
        /// it, such as a save passed on by a friend, rather than "updated since you last played" with the newest round;
        /// else the update letter.
        /// </summary>
        public static WhatsNewOnLoad OnLoad(string now, string lastSeen, bool welcomed, bool letterOn)
        {
            if (string.IsNullOrEmpty(now) || now == (lastSeen ?? "")) return WhatsNewOnLoad.Nothing;
            if (!welcomed || !letterOn) return WhatsNewOnLoad.MarkSeen;
            if (string.IsNullOrEmpty(lastSeen?.Trim())) return WhatsNewOnLoad.Welcome;
            return WhatsNewOnLoad.Update;
        }
    }

    /// <summary>What loading a save brings for the update letter (<see cref="WhatsNewMath.OnLoad"/>).</summary>
    public enum WhatsNewOnLoad
    {
        /// <summary>The version last seen is the one running: nothing.</summary>
        Nothing,
        /// <summary>The running version is marked as seen, without a letter.</summary>
        MarkSeen,
        /// <summary>The letter after an update, a little while after the load.</summary>
        Update,
        /// <summary>The welcome letter, for someone new to Rimfolk on this computer, a little while after the load.</summary>
        Welcome
    }
}
