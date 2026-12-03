using System;
using System.Windows;

namespace WhereAreWe.Wpf
{
    internal static class PanRasterGrid
    {
        internal static Int32Rect[] Split(int width, int height, int maxSide)
        {
            // Validate input parameters
            if (width <= 0 || width > 8192 || height <= 0 || height > 8192 || maxSide < 256 || maxSide > 2048)
            {
                return new Int32Rect[0];
            }

            // Calculate number of rectangles needed in each dimension
            int cols = (width + maxSide - 1) / maxSide;  // Ceiling division for columns
            int rows = (height + maxSide - 1) / maxSide; // Ceiling division for rows

            Int32Rect[] result = new Int32Rect[cols * rows];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    int rectWidth = Math.Min(maxSide, width - x * maxSide);
                    int rectHeight = Math.Min(maxSide, height - y * maxSide);
                    int rectX = x * maxSide;
                    int rectY = y * maxSide;

                    result[y * cols + x] = new Int32Rect(rectX, rectY, rectWidth, rectHeight);
                }
            }

            return result;
        }
    }
}