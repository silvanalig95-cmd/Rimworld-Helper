using System;

namespace ColonyCouncil
{
    /// <summary>
    /// How sharp the Base page's little map is drawn (UI/BaseMiniMap.cs). The player, 3 December 2026: "i like the base image
    /// but it's very blurry". It had been a picture of one pixel a cell, stretched five or six times to fill its box, so a
    /// smoothing filter (the game's, or any other mod's) blurred every wall. Now each cell is a block of as many pixels as it
    /// takes on the screen, so it stays sharp however the picture is drawn.
    /// </summary>
    public static class BaseMiniMapMath
    {
        /// <summary>The picture's largest side in pixels, so a large base stays a modest texture.</summary>
        public const int MostSide = 2048;

        /// <summary>Most pixels a cell gets.</summary>
        public const int MostPerCell = 12;

        /// <summary>
        /// Pixels a cell for a map of <paramref name="widthCells"/> by <paramref name="heightCells"/> cells drawn at
        /// <paramref name="unitsPerCell"/> of the interface's units a cell, at the interface's scale: what a cell takes on
        /// the screen, rounded up, kept within <see cref="MostPerCell"/> and the picture within <see cref="MostSide"/>.
        /// </summary>
        public static int PixelsPerCell(float unitsPerCell, float uiScale, int widthCells, int heightCells)
        {
            if (widthCells <= 0 || heightCells <= 0) return 1;
            float onScreen = Math.Max(0f, unitsPerCell) * (uiScale > 0f ? uiScale : 1f);
            int k = Math.Min(MostPerCell, Math.Max(1, (int)Math.Ceiling(onScreen - 0.01f)));
            int side = Math.Max(widthCells, heightCells);
            while (k > 1 && side * k > MostSide) k--;
            return k;
        }
    }
}
