using System.Drawing;

namespace SideSnap;

internal static class SelectionGeometry
{
    public static Rectangle Between(Point start, Point end, Rectangle bounds)
    {
        var raw = Rectangle.FromLTRB(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
        return Rectangle.Intersect(raw, bounds);
    }

    public static bool IsUsable(Rectangle rectangle) => rectangle.Width >= 2 && rectangle.Height >= 2;

    public static Point Clamp(Point point, Rectangle bounds) => new(
        Math.Clamp(point.X, bounds.Left, bounds.Right),
        Math.Clamp(point.Y, bounds.Top, bounds.Bottom));
}
