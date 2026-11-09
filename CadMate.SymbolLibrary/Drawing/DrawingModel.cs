namespace CadMate.SymbolLibrary.Core.Drawing;

public readonly record struct Point2(double X, double Y);

public enum TextHAlign { Left, Center, Right }
public enum TextVAlign { Baseline, Bottom, Middle, Top }

public abstract record DrawItem;

// <summary>A flattened polyline: lines, arcs, circles and bulges all become points.</summary>
public sealed record PathItem(IReadOnlyList<Point2> Points, bool Closed) : DrawItem;

public sealed record TextItem(
    string Text, Point2 Position, double Height, double RotationDegrees,
    TextHAlign HAlign, TextVAlign VAlign) : DrawItem;

public sealed class SymbolDrawing
{
    public SymbolDrawing(IReadOnlyList<DrawItem> items, string units)
    {
        Items = items;
        Units = units;

        double minX = double.MaxValue, minY = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue;

        void Add(double x, double y)
        {
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
        }

        foreach (var item in items)
        {
            if (item is PathItem p)
            {
                foreach (var pt in p.Points) Add(pt.X, pt.Y);
            }
            else if (item is TextItem t)
            {
                // Approximate text box: 0.6 * height per character.
                double w = t.Text.Length * t.Height * 0.6, h = t.Height;
                double x0 = t.HAlign switch { TextHAlign.Center => -w / 2, TextHAlign.Right => -w, _ => 0 };
                double y0 = t.VAlign switch { TextVAlign.Middle => -h / 2, TextVAlign.Top => -h, _ => 0 };
                double cos = Math.Cos(t.RotationDegrees * Math.PI / 180);
                double sin = Math.Sin(t.RotationDegrees * Math.PI / 180);
                foreach (var (cx, cy) in new[] { (x0, y0), (x0 + w, y0), (x0 + w, y0 + h), (x0, y0 + h) })
                    Add(t.Position.X + cx * cos - cy * sin, t.Position.Y + cx * sin + cy * cos);
            }
        }

        if (minX > maxX) { minX = minY = maxX = maxY = 0; }
        MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY;
    }

    public IReadOnlyList<DrawItem> Items { get; }
    public string Units { get; }
    public double MinX { get; }
    public double MinY { get; }
    public double MaxX { get; }
    public double MaxY { get; }
    public double Width => MaxX - MinX;
    public double Height => MaxY - MinY;
}