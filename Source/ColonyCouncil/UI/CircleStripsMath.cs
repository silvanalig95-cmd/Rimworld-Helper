using System;

namespace ColonyCouncil
{
    /// <summary>
    /// A round picture's strips in whole screen pixels (UiKit.DrawInCircle). The player, 3 December 2026: "pawn images are
    /// still often displaying with these strange lines inbetween. it always looks good on the pawn overview and the bottom
    /// left large image, i guess just whenever it's in this circle." The strips had been cut at fractions of a pixel, and the
    /// screen puts each strip on whole pixels by itself, so two strips could leave a row between them (the disc behind
    /// showing through) or overlap, and the picture in them was off by part of a pixel. Cut on whole pixel rows, each strip
    /// starts on the row where the one above it ends, and its part of the picture is read from those same rows.
    /// </summary>
    public static class CircleStripsMath
    {
        /// <summary>Most strips a circle is cut into.</summary>
        public const int MostStrips = 28;

        /// <summary>
        /// The pixel rows of one strip for a circle this many pixels tall: one row each for a small one (its top and foot then
        /// reach under the ring), more for a large one so it has no more than <see cref="MostStrips"/> strips.
        /// </summary>
        public static int RowsPerStrip(int heightPx) => Math.Max(1, (heightPx + MostStrips - 1) / MostStrips);

        /// <summary>
        /// The strip from row <paramref name="top"/> down <paramref name="rows"/> rows of a circle (an ellipse for a rect that
        /// isn't square) <paramref name="widthPx"/> by <paramref name="heightPx"/> pixels: its first column and its columns,
        /// inside the circle at the strip's narrower end, so nothing pokes out; false for a strip with nothing inside.
        /// </summary>
        public static bool Strip(int widthPx, int heightPx, int top, int rows, out int left, out int cols)
        {
            left = 0;
            cols = 0;
            if (widthPx <= 0 || heightPx <= 0 || rows <= 0) return false;
            float ry = heightPx / 2f, rx = widthPx / 2f;
            float dy = Math.Max(Math.Abs(top - ry), Math.Abs(top + rows - ry));
            if (dy >= ry) return false;
            float share = dy / ry;
            float half = rx * (float)Math.Sqrt(1.0 - share * share);
            left = Math.Max(0, (int)Math.Ceiling(rx - half - 1e-3f));
            int right = Math.Min(widthPx, (int)Math.Floor(rx + half + 1e-3f));
            cols = right - left;
            return cols > 0;
        }
    }
}
