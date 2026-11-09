using netDxf;
using netDxf.Entities;

namespace CadMate.SymbolLibrary.Core.Drawing;

public static class DxfSymbolReader
{
    private const int MaxInsertDepth = 16;
    private const double ArcStepDegrees = 3.0;

    // <param name="blockName">Block to draw, or null for the model space of the whole file.</param>
    public static SymbolDrawing Load(string path, string? blockName = null)
    {
        var doc = DxfDocument.Load(path)
                  ?? throw new InvalidDataException($"Cannot read DXF file: {path}");

        string units = doc.DrawingVariables.InsUnits.ToString();
        var items = new List<DrawItem>();

        if (blockName != null)
        {
            if (!doc.Blocks.Contains(blockName))
                throw new KeyNotFoundException($"Block '{blockName}' not found in {path}");
            var block = doc.Blocks[blockName];
            AddEntities(block.Entities, Affine2D.Translation(-block.Origin.X, -block.Origin.Y), items, 0);
        }
        else
        {
            AddEntities(doc.Entities.All, Affine2D.Identity, items, 0);
        }

        return new SymbolDrawing(items, units);
    }

    private static void AddEntities(IEnumerable<EntityObject> entities, Affine2D m,
                                    List<DrawItem> items, int depth)
    {
        if (depth > MaxInsertDepth) return;

        foreach (var e in entities)
        {
            switch (e)
            {
                case Line l:
                    items.Add(new PathItem(new[]
                    {
                        m.Apply(l.StartPoint.X, l.StartPoint.Y),
                        m.Apply(l.EndPoint.X, l.EndPoint.Y)
                    }, false));
                    break;

                case Circle c:
                    {
                        const int n = 120;
                        var pts = new List<Point2>(n);
                        for (int i = 0; i < n; i++)
                        {
                            double a = 2 * Math.PI * i / n;
                            pts.Add(m.Apply(c.Center.X + c.Radius * Math.Cos(a),
                                            c.Center.Y + c.Radius * Math.Sin(a)));
                        }
                        items.Add(new PathItem(pts, true));
                        break;
                    }

                case Arc a:
                    {
                        double sweep = a.EndAngle - a.StartAngle;
                        if (sweep <= 0) sweep += 360;
                        int n = Math.Max(2, (int)Math.Ceiling(sweep / ArcStepDegrees));
                        var pts = new List<Point2>(n + 1);
                        for (int i = 0; i <= n; i++)
                        {
                            double ang = (a.StartAngle + sweep * i / n) * Math.PI / 180;
                            pts.Add(m.Apply(a.Center.X + a.Radius * Math.Cos(ang),
                                            a.Center.Y + a.Radius * Math.Sin(ang)));
                        }
                        items.Add(new PathItem(pts, false));
                        break;
                    }

                case Polyline2D pl:
                    AddPolyline(pl, m, items);
                    break;

                case Text t:
                    AddText(t, m, items);
                    break;

                case Insert ins:
                    {
                        var block = ins.Block;
                        if (block == null) break;
                        var im = Affine2D.ForInsert(
                            ins.Position.X, ins.Position.Y, ins.Rotation,
                            ins.Scale.X, ins.Scale.Y,
                            block.Origin.X, block.Origin.Y);
                        AddEntities(block.Entities, m.After(im), items, depth + 1);
                        break;
                    }
            }
        }
    }

    private static void AddPolyline(Polyline2D pl, Affine2D m, List<DrawItem> items)
    {
        var v = pl.Vertexes;
        int count = v.Count;
        if (count < 2) return;

        bool closed = pl.IsClosed;
        int segments = closed ? count : count - 1;   // closed: last vertex connects back to first
        var pts = new List<Point2>();

        for (int i = 0; i < segments; i++)
        {
            var p1 = v[i];
            var p2 = v[(i + 1) % count];
            pts.Add(m.Apply(p1.Position.X, p1.Position.Y));

            if (Math.Abs(p1.Bulge) > 1e-9)
                foreach (var (x, y) in BulgePoints(p1.Position.X, p1.Position.Y,
                                                   p2.Position.X, p2.Position.Y, p1.Bulge))
                    pts.Add(m.Apply(x, y));
        }

        if (!closed)
        {
            var last = v[count - 1];
            pts.Add(m.Apply(last.Position.X, last.Position.Y));
        }

        items.Add(new PathItem(pts, closed));
    }

    // <summary>Points between the two ends of a bulge segment. bulge = tan(theta / 4).</summary>
    private static IEnumerable<(double X, double Y)> BulgePoints(
        double x1, double y1, double x2, double y2, double bulge)
    {
        double dx = x2 - x1, dy = y2 - y1;
        double chord = Math.Sqrt(dx * dx + dy * dy);
        if (chord < 1e-12) yield break;

        double theta = 4 * Math.Atan(bulge);                    // signed: + counter-clockwise
        double centerDist = (chord / 2) / Math.Tan(theta / 2);  // distance from chord midpoint to centre
        double nx = -dy / chord, ny = dx / chord;               // left normal of the chord
        double cx = (x1 + x2) / 2 + nx * centerDist;
        double cy = (y1 + y2) / 2 + ny * centerDist;
        double r = Math.Sqrt((x1 - cx) * (x1 - cx) + (y1 - cy) * (y1 - cy));
        double a1 = Math.Atan2(y1 - cy, x1 - cx);

        int steps = Math.Max(2, (int)Math.Ceiling(Math.Abs(theta) * 180 / Math.PI / ArcStepDegrees));
        for (int k = 1; k < steps; k++)
        {
            double a = a1 + theta * k / steps;
            yield return (cx + r * Math.Cos(a), cy + r * Math.Sin(a));
        }
    }

    private static void AddText(Text t, Affine2D m, List<DrawItem> items)
    {
        if (string.IsNullOrWhiteSpace(t.Value)) return;

        string align = t.Alignment.ToString();
        var h = align.Contains("Right") ? TextHAlign.Right
              : align.Contains("Center") ? TextHAlign.Center
              : TextHAlign.Left;
        var v = align.Contains("Top") ? TextVAlign.Top
              : align.Contains("Middle") ? TextVAlign.Middle
              : align.Contains("Bottom") ? TextVAlign.Bottom
              : TextVAlign.Baseline;
        if (align == "Middle") { h = TextHAlign.Center; v = TextVAlign.Middle; }

        items.Add(new TextItem(
            t.Value,
            m.Apply(t.Position.X, t.Position.Y),
            t.Height * m.ScaleX,
            t.Rotation + m.RotationDegrees,
            h, v));
    }
}