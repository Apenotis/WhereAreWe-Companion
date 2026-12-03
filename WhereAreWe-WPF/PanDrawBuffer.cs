using System;
using System.Windows;

namespace WhereAreWe.Wpf
{
    internal static class PanDrawBuffer
    {
        internal static Rect ToLocal(Rect screen, Point origin)
        {
            if (screen.IsEmpty)
                return Rect.Empty;

            // Subtract origin X/Y from a COPY of the rectangle
            return new Rect(
                screen.X - origin.X,
                screen.Y - origin.Y,
                screen.Width,
                screen.Height);
        }

        internal static Rect AddMargin(Rect local)
        {
            if (local.IsEmpty)
                return Rect.Empty;

            // Calculate margin size: Math.Clamp(Math.Min(local.Width, local.Height) / 8, 24, 112)
            double minDimension = Math.Min(local.Width, local.Height);
            double margin = Math.Clamp(minDimension / 8, 24, 112);

            // Expand equally on all sides
            return new Rect(
                local.X - margin,
                local.Y - margin,
                local.Width + (margin * 2),
                local.Height + (margin * 2));
        }

        internal static Rect SelectCoverage(Rect viewport, Rect fullMap, DpiScale dpi,
            double pixelSideLimit = 2048, double pixelAreaLimit = 2500000)
        {
            // Empty viewport returns Rect.Empty
            if (viewport.IsEmpty)
                return Rect.Empty;

            // Empty fullMap means no known map, so return AddMargin(viewport)
            if (fullMap.IsEmpty)
                return AddMargin(viewport);

            // Nonfinite or nonpositive DPI values use guarded viewport (do not use whole)
            if (!double.IsFinite(dpi.DpiScaleX) || !double.IsFinite(dpi.DpiScaleY) ||
                dpi.DpiScaleX <= 0 || dpi.DpiScaleY <= 0)
                return AddMargin(viewport);

            // Check if fullMap is finite positive width/height
            if (!double.IsFinite(fullMap.Width) || !double.IsFinite(fullMap.Height) ||
                fullMap.Width <= 0 || fullMap.Height <= 0)
                return AddMargin(viewport);

            // Calculate physical size at supplied DPI
            double physicalWidth = Math.Abs(fullMap.Width) * dpi.DpiScaleX;
            double physicalHeight = Math.Abs(fullMap.Height) * dpi.DpiScaleY;
            double physicalArea = physicalWidth * physicalHeight;

            // If projected physical size does not exceed limits, use fullMap
            if (physicalWidth <= pixelSideLimit && physicalHeight <= pixelSideLimit && physicalArea <= pixelAreaLimit)
                return fullMap;

            // Otherwise return AddMargin(viewport)
            return AddMargin(viewport);
        }
    }
}