using System;
using System.IO;
using ColonyCouncil;

/// <summary>
/// The Base page's little map drawn sharp (UI/BaseMiniMapMath.cs, UI/BaseMiniMap.cs). The player, 3 December 2026: "i like
/// the base image but it's very blurry". Each cell is a block of as many pixels as it takes on the screen, within a modest
/// texture.
/// </summary>
public static class BaseMiniMapSharpTests
{
    public static int Run(Action<bool, string> check)
    {
        int n = 0;
        void C(bool ok, string what)
        {
            n++;
            check(ok, "the base map's sharpness: " + what);
        }

        C(BaseMiniMapMath.PixelsPerCell(5.2f, 1f, 75, 74) == 6, "a 75-cell base in a 390-unit box: six pixels a cell, as it takes on the screen");
        C(BaseMiniMapMath.PixelsPerCell(5.2f, 1.5f, 75, 74) == 8, "more at a larger interface scale");
        C(BaseMiniMapMath.PixelsPerCell(5f, 1f, 75, 75) == 5, "a whole number stays as it is");
        C(BaseMiniMapMath.PixelsPerCell(0.8f, 1f, 400, 300) == 1, "a big base already smaller than its box: one pixel a cell");
        C(BaseMiniMapMath.PixelsPerCell(40f, 1f, 10, 10) == BaseMiniMapMath.MostPerCell, "a tiny base: no more than twelve pixels a cell");
        C(BaseMiniMapMath.PixelsPerCell(3f, 1f, 1000, 200) == 2 && 1000 * 2 <= BaseMiniMapMath.MostSide, "a very wide base kept within the largest picture");
        C(BaseMiniMapMath.PixelsPerCell(5f, 1f, 0, 10) == 1 && BaseMiniMapMath.PixelsPerCell(-1f, 0f, 10, 10) == 1, "nothing odd for an empty map or a wrong scale");

        string root = Directory.GetCurrentDirectory();
        while (root != null && !Directory.Exists(Path.Combine(root, "Defs", "RoomTemplateDefs"))) root = Path.GetDirectoryName(root);
        if (root == null)
        {
            C(false, "found the mod's folder");
            return n;
        }
        string map = File.ReadAllText(Path.Combine(root, "Source", "ColonyCouncil", "UI", "BaseMiniMap.cs"));
        C(map.Contains("BaseMiniMapMath.PixelsPerCell(scale, Prefs.UIScale, bounds.Width, bounds.Height)"), "the map asks how many pixels a cell takes in its box");
        C(map.Contains("tex == null || texPerCell != perCell") && map.Contains("tex = Picture(cellPx, bounds.Width, bounds.Height, perCell)"),
            "and makes its picture again only when that changes");
        C(map.Contains("private static Color32[] Make(Map map, List<BaseFinding> findings)") && !map.Contains("new Texture2D(bounds.Width, bounds.Height"),
            "the cells' colours worked out once per review, no picture of one pixel a cell");
        return n;
    }
}
