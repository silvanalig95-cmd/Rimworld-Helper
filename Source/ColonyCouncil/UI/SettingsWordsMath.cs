using System.Collections.Generic;
using System.Linq;

namespace ColonyCouncil
{
    /// <summary>
    /// A setting kept as a few words with commas between, each word on or off (a row of words in the settings window, such as
    /// "Painted expressions used"): which words the list holds (the case and spaces aside), whether a word is on, and the list
    /// with a word switched. A list holds the words turned on, or those turned off (<see cref="SettingEntry.listsOff"/>), so a
    /// word Rimfolk adds later starts off, or on, as its row wants. Without game types, so Tools/Tests try it.
    /// </summary>
    public static class SettingsWordsMath
    {
        private static readonly char[] Between = { ',', ';' };

        /// <summary>The words a list holds, trimmed and in small letters, each once, in its order (none for an empty list).</summary>
        public static List<string> Words(string list)
        {
            var words = new List<string>();
            if (string.IsNullOrWhiteSpace(list)) return words;
            foreach (var raw in list.Split(Between))
            {
                string w = raw.Trim().ToLowerInvariant();
                if (w.Length > 0 && !words.Contains(w)) words.Add(w);
            }
            return words;
        }

        /// <summary>Whether the list holds <paramref name="word"/>, the case and spaces aside.</summary>
        public static bool Has(string list, string word) =>
            !string.IsNullOrWhiteSpace(word) && Words(list).Contains(word.Trim().ToLowerInvariant());

        /// <summary>Whether a word is on: held by a list of the words on, or not held by a list of the words off.</summary>
        public static bool On(string list, string word, bool listsOff) => Has(list, word) != listsOff;

        /// <summary>
        /// The list with <paramref name="word"/> switched on or off (put in or taken out, as the list holds the words on or off):
        /// the words <paramref name="order"/> knows in its order, then any others it holds (written by a later Rimfolk) as
        /// they were, with a comma and a space between.
        /// </summary>
        public static string Switched(string list, string word, bool on, bool listsOff, IList<string> order)
        {
            var words = Words(list);
            string w = (word ?? "").Trim().ToLowerInvariant();
            if (w.Length > 0)
            {
                bool listed = on != listsOff;
                if (listed && !words.Contains(w)) words.Add(w);
                if (!listed) words.Remove(w);
            }
            var known = (order ?? new string[0]).Select(o => (o ?? "").Trim().ToLowerInvariant()).ToList();
            var sorted = known.Where(words.Contains).Distinct().ToList();
            sorted.AddRange(words.Where(x => !known.Contains(x)));
            return string.Join(", ", sorted);
        }

        /// <summary>The words of <paramref name="order"/> that are on, in its order.</summary>
        public static List<string> OnOf(string list, bool listsOff, IEnumerable<string> order) =>
            (order ?? Enumerable.Empty<string>()).Where(o => On(list, o, listsOff)).ToList();
    }
}
