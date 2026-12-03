using System;
using System.IO;
using ColonyCouncil;

/// <summary>
/// A round portrait's strips on whole screen pixels (UI/CircleStripsMath.cs, UiKit.DrawInCircle). The player, 3 December
/// 2026: pawn images "are still often displaying with these strange lines inbetween ... whenever it's in this circle". Each
/// strip must start on the row where the one above it ends (no row left between them, none drawn twice), stay inside the
/// circle, and cover it all but its edge (which the ring covers).
/// </summary>
public static class CircleStripsTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "round portraits' strips: " + what);
        }

        foreach (int size in new[] { 12, 17, 22, 31, 36, 47, 58, 64, 90, 113, 160 })
        {
            int step = CircleStripsMath.RowsPerStrip(size);
            int strips = 0, nextTop = 0, covered = 0;
            bool joined = true, inside = true, whole = true;
            for (int top = 0; top < size; top += step)
            {
                int rows = Math.Min(step, size - top);
                // The strips join: each starts on the row after the last one (none skipped, none twice).
                if (top != nextTop) joined = false;
                nextTop = top + rows;
                if (!CircleStripsMath.Strip(size, size, top, rows, out int left, out int cols)) continue;
                strips++;
                // Whole pixels, inside the circle at both corners of the strip's narrower end.
                float c = size / 2f;
                float dy = Math.Max(Math.Abs(top - c), Math.Abs(top + rows - c));
                foreach (float x in new[] { (float)left, (float)(left + cols) })
                    if ((x - c) * (x - c) + dy * dy > c * c + 0.01f) inside = false;
                if (left < 0 || left + cols > size || cols <= 0) whole = false;
                covered += rows * cols;
            }
            C(joined && nextTop == size, "a " + size + " px circle's strips join row on row, from its top to its foot");
            C(inside && whole, "a " + size + " px circle's strips stay inside it, on whole pixels");
            C(strips >= 3 && strips <= CircleStripsMath.MostStrips, "a " + size + " px circle is cut into a few strips, not too many (" + strips + ")");
            // Most of the disc is filled; what is left is its edge, under the ring (the ring covers the outer fifth).
            double disc = Math.PI * size * size / 4.0;
            C(covered >= (size >= 30 ? 0.8 : 0.7) * disc, "a " + size + " px circle is mostly filled (" + covered + " of " + (int)disc + " pixels)");
        }

        C(CircleStripsMath.RowsPerStrip(20) == 1 && CircleStripsMath.RowsPerStrip(28) == 1 && CircleStripsMath.RowsPerStrip(29) == 2 && CircleStripsMath.RowsPerStrip(56) == 2
            && CircleStripsMath.RowsPerStrip(57) == 3 && CircleStripsMath.RowsPerStrip(280) == 10,
            "one row a strip for a small circle, more for a large one so it stays at 28 strips or fewer");
        C(!CircleStripsMath.Strip(40, 40, -2, 2, out _, out _) && !CircleStripsMath.Strip(0, 40, 0, 2, out _, out _), "nothing outside the circle, nothing for an empty one");
        C(CircleStripsMath.Strip(40, 40, 19, 2, out int midLeft, out int midCols) && midLeft <= 1 && midCols >= 38, "the middle strip runs nearly the circle's width");

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string kit = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "UiKit.cs"));
        int at = kit.IndexOf("public static void DrawInCircle(Rect r, Texture tex, Rect view)", StringComparison.Ordinal);
        string body = at < 0 ? "" : kit.Substring(at, Math.Min(1800, kit.Length - at));
        C(body.Contains("OnScreenPixels(r, out int wPx, out int hPx)"), "the circle is set on whole screen pixels first");
        int on = kit.IndexOf("private static Rect OnScreenPixels(Rect r, out int wPx, out int hPx)", StringComparison.Ordinal);
        string onBody = on < 0 ? "" : kit.Substring(on, Math.Min(2200, kit.Length - on));
        C(onBody.Contains("GUIUtility.GUIToScreenPoint") && onBody.Contains("GUIUtility.ScreenToGUIPoint") && !kit.Contains("GUIUtility.AlignRectToDevice("),
            "by the screen's own points, which 1.6 and 1.7 both have (1.7 has no AlignRectToDevice with pixel counts)");
        C(onBody.Contains("Mathf.Abs(m.m01) <= 1e-4f") && onBody.Contains("wPx = Mathf.Max(1, Mathf.RoundToInt(r.width));"),
            "a turned picture, or anything odd from the screen, is cut on whole units and still drawn");
        C(body.Contains("CircleStripsMath.RowsPerStrip(hPx)") && body.Contains("CircleStripsMath.Strip(wPx, hPx, top, rows"), "and cut on whole pixel rows");
        C(body.Contains("fy = 1f - (float)(top + rows) / hPx") && body.Contains("fh = (float)rows / hPx"), "each strip's part of the picture read from the same rows");
        C(kit.Contains("public static void DrawInCircle(Rect r, Texture tex, float right = 0f, float down = 0f) => DrawInCircle(r, tex, new Rect(-right, down, 1f, 1f));"),
            "the head moved on its body goes the same way");
        C(!kit.Contains("r.height / 2.5f"), "no strips cut at fractions of a pixel");
        return n;
    }
}
