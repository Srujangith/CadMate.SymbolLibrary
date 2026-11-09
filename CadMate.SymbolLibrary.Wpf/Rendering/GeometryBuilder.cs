using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using CadMate.SymbolLibrary.Core.Drawing;

namespace CadMate.SymbolLibrary.Wpf.Rendering;

//summaryWPF geometry of a symbol in "view space": x = DXF x, y = -DXF y (Y axis flipped) summary
public sealed class RenderedSymbol
{
    public RenderedSymbol(Geometry outline, Geometry text, Rect bounds)
    {
        Outline = outline; Text = text; Bounds = bounds;
    }

    // summaryLines, arcs, circles, polylines: to be stroked.summary
    public Geometry Outline { get; }

    // summaryText outlines: to be filled.summary
    public Geometry Text { get; }

    public Rect Bounds { get; }
}

public static class GeometryBuilder
{
    private static readonly Typeface TextFace = new("Segoe UI");
    private const double CapHeightRatio = 0.72;

    public static RenderedSymbol Build(SymbolDrawing drawing)
    {
        var outline = new StreamGeometry();
        using (var ctx = outline.Open())
        {
            foreach (var path in drawing.Items.OfType<PathItem>())
            {
                if (path.Points.Count < 2) continue;
                ctx.BeginFigure(new Point(path.Points[0].X, -path.Points[0].Y), false, path.Closed);
                var rest = path.Points.Skip(1).Select(p => new Point(p.X, -p.Y)).ToList();
                ctx.PolyLineTo(rest, true, true);
            }
        }
        outline.Freeze();

        var text = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (var t in drawing.Items.OfType<TextItem>())
        {
            var g = BuildText(t);
            if (g != null) text.Children.Add(g);
        }
        if (text.CanFreeze) text.Freeze();

        Rect bounds = Rect.Union(outline.Bounds, text.Children.Count > 0 ? text.Bounds : Rect.Empty);
        if (bounds.IsEmpty) bounds = new Rect(0, 0, 1, 1);

        return new RenderedSymbol(outline, text, bounds);
    }

    private static Geometry? BuildText(TextItem t)
    {
        if (string.IsNullOrWhiteSpace(t.Text) || t.Height <= 0) return null;

        var ft = new FormattedText(
            t.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            TextFace, t.Height / CapHeightRatio, Brushes.Black, 1.0);

        var g = ft.BuildGeometry(new Point(0, 0));
        if (g == null || g.IsEmpty()) return null;

        double ax = t.HAlign switch { TextHAlign.Center => ft.Width / 2, TextHAlign.Right => ft.Width, _ => 0 };
        double ay = t.VAlign switch
        {
            TextVAlign.Middle => ft.Baseline - t.Height / 2,
            TextVAlign.Top => ft.Baseline - t.Height,
            _ => ft.Baseline
        };

        var tg = new TransformGroup();
        tg.Children.Add(new TranslateTransform(-ax, -ay));
        tg.Children.Add(new RotateTransform(-t.RotationDegrees));   // CAD is counter-clockwise, screen is Y-down
        tg.Children.Add(new TranslateTransform(t.Position.X, -t.Position.Y));
        g.Transform = tg;
        return g;
    }
}