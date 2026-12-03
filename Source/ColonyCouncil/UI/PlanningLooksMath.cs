using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The planning window's and the building windows' looks as plain numbers (UI/UiKitPlanning.cs draws them; Tools/Tests
    /// try them): chips wrapping into rows, a room count against its need as one bar, a now-and-after pair read as better or
    /// worse, a shelf's slots as cells, and what a material stock covers.
    /// </summary>
    public static class PlanningLooksMath
    {
        /// <summary>
        /// Chips of these widths laid left to right in a width, wrapping to a new row when the next would not fit (a chip
        /// wider than the width gets a row of its own, cut to it). Each chip's row and x; the rows used (0 for none).
        /// </summary>
        public static List<(int row, float x)> ChipRows(IList<float> widths, float width, float gap, out int rows)
        {
            var spots = new List<(int, float)>();
            rows = 0;
            if (widths == null || widths.Count == 0) return spots;
            int row = 0;
            float x = 0f;
            foreach (float raw in widths)
            {
                float w = Math.Min(Math.Max(0f, raw), Math.Max(0f, width));
                if (x > 0f && x + w > width + 0.01f)
                {
                    row++;
                    x = 0f;
                }
                spots.Add((row, x));
                x += w + gap;
            }
            rows = row + 1;
            return spots;
        }

        /// <summary>The height of chips in rows: each row's height and the gap between rows (0 for no rows).</summary>
        public static float RowsHeight(int rows, float rowH, float gap) => rows <= 0 ? 0f : rows * rowH + (rows - 1) * gap;

        /// <summary>
        /// A room count as one bar (building ahead's rows): the shares of the bar that are built and planned, and where the
        /// need and the need soon fall on it. The whole is the most of the need, the need soon and what there is, so nothing
        /// runs off the end; the shares are 0 to 1, and a need of nothing sits at 0.
        /// </summary>
        public static (float built, float planned, float needAt, float soonAt) StockShares(int built, int planned, int need, int soon)
        {
            built = Math.Max(0, built);
            planned = Math.Max(0, planned);
            need = Math.Max(0, need);
            soon = Math.Max(0, soon);
            float whole = Math.Max(1, Math.Max(Math.Max(need, soon), built + planned));
            return (built / whole, planned / whole, need / whole, soon / whole);
        }

        /// <summary>
        /// Whether a number reads better after than now: 1 better, -1 worse, 0 the same. For most of a room's walking
        /// (squeezes, pieces in the way, dead ends, steps) less is better; for the narrowest way and the open floor more is.
        /// </summary>
        public static int Better(float now, float after, bool moreIsBetter)
        {
            if (Math.Abs(after - now) < 0.5f) return 0;
            bool up = after > now;
            return up == moreIsBetter ? 1 : -1;
        }

        /// <summary>
        /// A shelf's slots as cells: how many to draw (its capacity, at most <paramref name="most"/>), how many are taken by
        /// reservations, and whether more are reserved than it has. A shelf of unknown size shows the reservations alone.
        /// </summary>
        public static (int cells, int filled, bool over) SlotCells(int reserved, int capacity, int most)
        {
            reserved = Math.Max(0, reserved);
            most = Math.Max(1, most);
            int cells = capacity > 0 ? capacity : reserved;
            cells = Math.Min(Math.Max(cells, 0), most);
            int filled = Math.Min(reserved, cells);
            return (cells, filled, capacity > 0 && reserved > capacity);
        }

        /// <summary>
        /// How well a stock covers what is needed of it: 2 with the margin to spare, 1 just enough, 0 short (the room planner's
        /// and the build menu's reading, Building/Materials.cs).
        /// </summary>
        public static int Cover(int have, float need, float margin)
        {
            if (need <= 0f) return 2;
            if (have >= (int)Math.Ceiling(need * margin)) return 2;
            return have >= need ? 1 : 0;
        }

        /// <summary>A have-against-want bar's fill, 0 to 1 (a want of nothing is full).</summary>
        public static float Fill(float have, float want) => want <= 0f ? 1f : Math.Max(0f, Math.Min(1f, have / want));

        /// <summary>
        /// A room stat's meter (impressiveness, beauty, space, cleanliness): how far along the stat's own stages the room is,
        /// 0 at the lowest stage and 1 at the highest, so any stat and any mod's stages read the same way.
        /// </summary>
        public static float StageFill(int index, int stages)
        {
            if (stages <= 1) return index > 0 ? 1f : 0f;
            return Math.Max(0f, Math.Min(1f, index / (float)(stages - 1)));
        }

        /// <summary>A stage meter's tone: 0 low (the lower third of the stages), 1 middling, 2 high (from three fifths up).</summary>
        public static int StageTone(float fill) => fill < 0.34f ? 0 : fill < 0.6f ? 1 : 2;
    }
}
