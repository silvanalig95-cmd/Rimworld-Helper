using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The numbers behind the dialogs' looks (docs/ui-review/dialogs.md; UI/UiKitDialogs.cs): how a party's best in a skill
    /// is shaded and filled, which goods of a trade or a list come first as chips and how many more there are, how many faces
    /// go in a row, and which steps a journey's route has. Pure, so the tests can check it.
    /// </summary>
    public static class DialogsLooksMath
    {
        /// <summary>A skill's top level, and the levels from which it reads as fair and as good.</summary>
        public const int SkillMax = 20, SkillFair = 4, SkillGood = 8;

        /// <summary>How a skill level is shaded: 0 weak (or nobody has it), 1 fair, 2 good.</summary>
        public static int SkillTone(int level) => level >= SkillGood ? 2 : level >= SkillFair ? 1 : 0;

        /// <summary>A skill level as a bar's fill: its share of the top level, never below empty or past full.</summary>
        public static float SkillFill(int level) => level <= 0 ? 0f : level >= SkillMax ? 1f : level / (float)SkillMax;

        /// <summary>
        /// The places of the most worth, at most <paramref name="most"/>, biggest first (the earlier one first when two are
        /// the same), and how many are left out. Nothing worth nothing or less is shown or counted.
        /// </summary>
        public static List<int> Top(IList<float> worths, int most, out int more)
        {
            var order = new List<int>();
            more = 0;
            if (worths == null) return order;
            for (int i = 0; i < worths.Count; i++)
                if (worths[i] > 0f)
                    order.Add(i);
            order.Sort((a, b) =>
            {
                int c = worths[b].CompareTo(worths[a]);
                return c != 0 ? c : a.CompareTo(b);
            });
            if (most < 0) most = 0;
            if (order.Count > most)
            {
                more = order.Count - most;
                order.RemoveRange(most, order.Count - most);
            }
            return order;
        }

        /// <summary>How many faces of <paramref name="size"/> with <paramref name="gap"/> between fit in a row of <paramref name="width"/> (always one), and the rows they take.</summary>
        public static int FaceRows(int count, float width, float size, float gap, out int perRow)
        {
            perRow = Math.Max(1, (int)Math.Floor((width + gap) / Math.Max(1f, size + gap)));
            return count <= 0 ? 0 : (count + perRow - 1) / perRow;
        }

        /// <summary>The height of rows of faces, with the gap between the rows.</summary>
        public static float FacesHeight(int rows, float size, float gap) => rows <= 0 ? 0f : rows * size + (rows - 1) * gap;

        /// <summary>A step of a journey's route.</summary>
        public enum RouteStep
        {
            /// <summary>The party sets off from home.</summary>
            SetsOff,
            /// <summary>It reaches the place it goes to.</summary>
            There,
            /// <summary>It is back home.</summary>
            Home
        }

        /// <summary>
        /// The steps a journey's route shows: setting off, the place when there is one, and home again when it comes back (a
        /// journey with no place is always out and home again).
        /// </summary>
        public static RouteStep[] Route(bool hasPlace, bool andBack)
        {
            if (!hasPlace) return new[] { RouteStep.SetsOff, RouteStep.Home };
            return andBack ? new[] { RouteStep.SetsOff, RouteStep.There, RouteStep.Home } : new[] { RouteStep.SetsOff, RouteStep.There };
        }
    }
}
