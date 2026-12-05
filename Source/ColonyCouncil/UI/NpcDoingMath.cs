using System;

namespace ColonyCouncil
{
    /// <summary>
    /// What other people are doing, in the inspect pane at the bottom left (UI/NpcDoing.cs; the player, 2 December 2026:
    /// "for each NPC, it's not my pawn, to, whenever possible, also see in the bottom left when I select them kind of what
    /// action they are doing"). The game writes the line of what someone is doing into the inspect text only for its own
    /// people and those it hosts (prisoners, guests), and not during a mental break, whose own line stands there; for
    /// everyone else (visitors, traders, campers, envoys, raiders, another people's animals and machines, the wild ones)
    /// it leaves it out. Rimfolk adds the same line for them. The rules, kept pure (no game types) for the tests.
    /// </summary>
    public static class NpcDoingMath
    {
        /// <summary>Where a group's words are found in the language files: by its duty, then by its lord's kind.</summary>
        public const string DutyKeyPrefix = "CC_Doing_Duty_", LordKeyPrefix = "CC_Doing_Lord_";

        /// <summary>The words for anyone on their way off the map, whatever group they are with.</summary>
        public const string LeavingKey = "CC_Doing_Leaving";

        /// <summary>A group's words away from the colony's home map, where the colony's own words would be wrong ("Fighting").</summary>
        public const string AwaySuffix = "_Away";

        /// <summary>
        /// The game's own rule: the line shows for its own people and those it hosts, and not during a mental break (the
        /// break's own line stands in the inspect text for everyone).
        /// </summary>
        public static bool GameShows(bool ofPlayer, bool hostedByPlayer, bool inMentalState) => (ofPlayer || hostedByPlayer) && !inMentalState;

        /// <summary>
        /// Whether Rimfolk adds the line: the setting on, someone alive on the map who has jobs, the game having left the line
        /// out, and not in a mental break (the game names the break for anyone).
        /// </summary>
        public static bool ShouldAdd(bool settingOn, bool spawned, bool dead, bool hasJobs, bool ofPlayer, bool hostedByPlayer, bool inMentalState) =>
            settingOn && spawned && !dead && hasJobs && !inMentalState && !GameShows(ofPlayer, hostedByPlayer, inMentalState);

        /// <summary>
        /// The game's jobs that only say someone stands, waits or walks about ("waiting.", "wandering."): for these the line
        /// says first what their group is there for ("Visiting the colony: wandering.").
        /// </summary>
        public static readonly string[] PlainJobs =
        {
            "Wait", "Wait_Wander", "Wait_MaintainPosture", "Wait_WithSleeping", "Wait_Combat", "GotoWander", "Goto", "StandAndBeSociallyActive",
            "GotoAndBeSociallyActive"
        };

        /// <summary>A job (by its defName) that says nothing more than standing, waiting or walking; no job at all counts too.</summary>
        public static bool IsPlain(string jobDefName) => jobDefName == null || Array.IndexOf(PlainJobs, jobDefName) >= 0;

        /// <summary>A duty that takes them off the map: the game's own exit duties, and Rimfolk's riders and carriers on their way out.</summary>
        public static bool IsLeaving(string dutyDefName) =>
            dutyDefName != null && (dutyDefName.StartsWith("ExitMap", StringComparison.Ordinal) || dutyDefName == "Rimfolk_CarrierLeave");

        /// <summary>The key for a duty's words (<see cref="DutyKeyPrefix"/> and its defName).</summary>
        public static string DutyKey(string dutyDefName) => string.IsNullOrEmpty(dutyDefName) ? null : DutyKeyPrefix + dutyDefName;

        /// <summary>The key for a lord's words (<see cref="LordKeyPrefix"/> and the lord job's class name, without its namespace).</summary>
        public static string LordKey(string lordTypeName) => string.IsNullOrEmpty(lordTypeName) ? null : LordKeyPrefix + lordTypeName;

        /// <summary>
        /// The line with why they are at it, in brackets before its full stop ("At their camp: hunting a deer (the camp has
        /// food for a day)."); as it was with no reason.
        /// </summary>
        public static string WithWhy(string line, string why)
        {
            why = why?.Trim();
            if (string.IsNullOrEmpty(line) || string.IsNullOrEmpty(why)) return line;
            string t = line.TrimEnd();
            return t.EndsWith(".") ? t.Substring(0, t.Length - 1) + " (" + why + ")." : t + " (" + why + ")";
        }

        /// <summary>
        /// The line: the group's words before the job's ("Visiting the colony: wandering."), or either alone, capitalized as
        /// the game writes its own. Null when there is nothing to say.
        /// </summary>
        public static string Compose(string group, string job)
        {
            group = group?.Trim();
            job = job?.Trim();
            bool hasGroup = !string.IsNullOrEmpty(group), hasJob = !string.IsNullOrEmpty(job);
            if (!hasGroup && !hasJob) return null;
            if (!hasGroup) return Cap(job);
            if (!hasJob) return Cap(group.TrimEnd('.', ':')) + ".";
            return Cap(group.TrimEnd('.', ':')) + ": " + job;
        }

        /// <summary>
        /// The line in RimHUD's panel, drawn as RimHUD draws its own Activity line for the colony's people (the player, 4 December
        /// 2026: "they should be exactly the same as my colonists, left-aligned and in bold"): RimHUD's word, then the line in
        /// bold without its closing full stop ("Activity: <b>At their camp: standing</b>"). A RimHUD line with no label is drawn
        /// from the left over the whole width; one with a label puts its value on the right. Null when there is nothing to say.
        /// </summary>
        public static string HudLine(string word, string line)
        {
            line = line?.Trim().TrimEnd('.').TrimEnd();
            if (string.IsNullOrEmpty(line)) return null;
            word = string.IsNullOrWhiteSpace(word) ? "Activity" : word.Trim();
            return word + ": <b>" + line + "</b>";
        }

        /// <summary>
        /// Whether the inspect text already says it (the game, in a version that shows the line for everyone, or another mod
        /// that does): the job's own words found in it, whatever their case.
        /// </summary>
        public static bool AlreadyShown(string text, string job)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(job)) return false;
            string words = job.Trim();
            return words.Length >= 3 && text.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// The inspect text with the line where the game puts its own colonists' line: under what they are carrying, else
        /// under what they hold, else at the end. The prefixes are the game's own words for those lines ("Carrying:",
        /// "Equipped:").
        /// </summary>
        public static string Insert(string text, string line, string carryingPrefix, string equippedPrefix)
        {
            if (string.IsNullOrEmpty(line)) return text;
            if (string.IsNullOrEmpty(text)) return line;
            int at = EndOfLineStarting(text, carryingPrefix);
            if (at < 0) at = EndOfLineStarting(text, equippedPrefix);
            if (at < 0 || at >= text.Length) return text.TrimEnd('\n', '\r') + "\n" + line;
            return text.Substring(0, at) + "\n" + line + text.Substring(at);
        }

        /// <summary>Where the first line starting with the prefix ends (its newline), or -1 when no line does.</summary>
        private static int EndOfLineStarting(string text, string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return -1;
            int i = 0;
            while (i < text.Length)
            {
                int end = text.IndexOf('\n', i);
                if (end < 0) end = text.Length;
                if (end - i >= prefix.Length && string.CompareOrdinal(text, i, prefix, 0, prefix.Length) == 0)
                {
                    // A line ending "\r\n" ends at its "\r"; the last line ends at the end of the text.
                    return end < text.Length && end > i && text[end - 1] == '\r' ? end - 1 : end;
                }
                i = end + 1;
            }
            return -1;
        }

        private static string Cap(string s) => string.IsNullOrEmpty(s) || !char.IsLower(s[0]) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
