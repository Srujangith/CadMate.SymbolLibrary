using System;
using System.Windows;
using System.Windows.Media;

namespace CadMate.SymbolLibrary.Wpf.Rendering;

public static class ThumbnailRenderer
{
    // summarySquare vector thumbnail with the symbol fitted insidesummary
    public static ImageSource Create(RenderedSymbol symbol, double size = 96, double padding = 6)
    {
        var b = symbol.Bounds;
        double w = Math.Max(b.Width, 1), h = Math.Max(b.Height, 1);
        double scale = Math.Min((size - 2 * padding) / w, (size - 2 * padding) / h);
        double cx = b.X + b.Width / 2, cy = b.Y + b.Height / 2;

        var m = Matrix.Identity;
        m.Translate(-cx, -cy);
        m.Scale(scale, scale);
        m.Translate(size / 2, size / 2);

        var pen = new Pen(Brushes.Black, 1.3 / scale)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };

        var inner = new DrawingGroup { Transform = new MatrixTransform(m) };
        inner.Children.Add(new GeometryDrawing(null, pen, symbol.Outline));
        inner.Children.Add(new GeometryDrawing(Brushes.Black, null, symbol.Text));

        var outer = new DrawingGroup();
        outer.Children.Add(new GeometryDrawing(Brushes.Transparent, null,
            new RectangleGeometry(new Rect(0, 0, size, size))));
        outer.Children.Add(inner);

        var image = new DrawingImage(outer);
        image.Freeze();
        return image;
    }
}