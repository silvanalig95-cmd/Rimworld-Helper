using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules of the region window's looks from its review (3 December 2026; UI/UiKitRegion.cs draws them): a
    /// change's words cut into its signed amount and what it is ("+100" and "wood"), the people or town a change names found
    /// by the longest name standing in its words, how many faces of a band fit in a width, which of a history line's parties
    /// gives it its people's mark, and the sizes of the web's marks. Plain .NET, so the tests run them as they are.
    /// </summary>
    public static class UiKitRegionMath
    {
        /// <summary>How many labels the pictures found for them are kept for (the world events' chips); the cache starts again past it.</summary>
        public const int CacheMost = 256;

        /// <summary>A people's mark in the web of who stands with whom: its icon's size, and larger for the people chosen.</summary>
        public const float WebIcon = 15f, WebIconChosen = 19f;

        /// <summary>A face in the band of a caravan on Here and away, and the room between two.</summary>
        public const float BandFace = 22f, BandGap = 3f;

        private static bool IsSign(char c) => c == '+' || c == '-' || c == '−';

        /// <summary>
        /// A change's words cut into its signed amount and what it is: "+100 wood" into "+100" and "wood", "-4 goodwill with the
        /// Lanterns" into "-4" and "goodwill with the Lanterns". False (and both null) for words that don't begin with a sign
        /// and a number followed by something.
        /// </summary>
        public static bool SplitChange(string item, out string amount, out string rest)
        {
            amount = rest = null;
            if (string.IsNullOrEmpty(item)) return false;
            string t = item.Trim();
            if (t.Length < 3 || !IsSign(t[0]) || !char.IsDigit(t[1])) return false;
            int i = 1;
            while (i < t.Length && (char.IsDigit(t[i]) || t[i] == ',' || t[i] == '.' && i + 1 < t.Length && char.IsDigit(t[i + 1]))) i++;
            if (i >= t.Length || t[i] != ' ') return false;
            string r = t.Substring(i + 1).Trim();
            if (r.Length == 0) return false;
            amount = t.Substring(0, i);
            rest = r;
            return true;
        }

        /// <summary>
        /// Which of the names stands in the words whole (not inside a longer word), the longest where several do ("the Iron
        /// League" before "Iron"): its index, or -1 for none. Names compared as they are written.
        /// </summary>
        public static int LongestNamed(string text, IList<string> names)
        {
            if (string.IsNullOrEmpty(text) || names == null) return -1;
            int best = -1, bestLen = 0;
            for (int n = 0; n < names.Count; n++)
            {
                string name = names[n];
                if (string.IsNullOrEmpty(name) || name.Length <= bestLen) continue;
                int at = 0;
                while ((at = text.IndexOf(name, at, StringComparison.Ordinal)) >= 0)
                {
                    bool before = at == 0 || !char.IsLetterOrDigit(text[at - 1]);
                    int end = at + name.Length;
                    bool after = end >= text.Length || !char.IsLetterOrDigit(text[end]);
                    if (before && after)
                    {
                        best = n;
                        bestLen = name.Length;
                        break;
                    }
                    at++;
                }
            }
            return best;
        }

        /// <summary>
        /// How many faces of a band of <paramref name="count"/> fit in <paramref name="width"/> at <paramref name="size"/> with
        /// <paramref name="gap"/> between them, keeping room for a "+N" of <paramref name="moreW"/> when not all fit;
        /// <paramref name="more"/> is how many are left over.
        /// </summary>
        public static int BandFits(int count, float width, float size, float gap, float moreW, out int more)
        {
            more = 0;
            if (count <= 0 || size <= 0f || width < size) return 0;
            int all = (int)((width + gap) / (size + gap));
            if (all >= count) return count;
            int fit = Math.Max(0, (int)((width - moreW + gap) / (size + gap)));
            fit = Math.Min(fit, count);
            more = count - fit;
            return fit;
        }

        /// <summary>
        /// Which of a history line's parties gives the line its people's mark: the first people among them, else the first
        /// town (its people's mark); -1 for none. <paramref name="kinds"/> are the parties' kinds in order (its place first,
        /// then those who took part), <paramref name="people"/> and <paramref name="town"/> the kinds that count.
        /// </summary>
        public static int LeadParty(IList<int> kinds, int people, int town)
        {
            if (kinds == null) return -1;
            for (int i = 0; i < kinds.Count; i++)
                if (kinds[i] == people)
                    return i;
            for (int i = 0; i < kinds.Count; i++)
                if (kinds[i] == town)
                    return i;
            return -1;
        }
    }
}
