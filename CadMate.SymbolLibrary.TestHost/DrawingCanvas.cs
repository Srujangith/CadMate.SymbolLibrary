using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using CadMate.SymbolLibrary.Contracts;
using CadMate.SymbolLibrary.Core.Drawing;
using CadMate.SymbolLibrary.Wpf.Rendering;

namespace CadMate.SymbolLibrary.TestHost;


public sealed class DrawingCanvas : FrameworkElement
{
    private sealed record Placed(RenderedSymbol Symbol, Matrix Transform, double Factor);

    private static readonly Brush DrawingBrush = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));
    private static readonly Brush PlacedBrush = new SolidColorBrush(Color.FromRgb(0x15, 0x65, 0xC0));

    private readonly List<Placed> _placed = new();
    private readonly Dictionary<string, RenderedSymbol> _cache = new(StringComparer.OrdinalIgnoreCase);

    private RenderedSymbol? _base;
    private string _units = "Millimeters";
    private double _scale = 1;
    private Vector _offset;
    private bool _autoFit = true;
    private bool _panning;
    private Point _panStart;
    private Vector _panOffsetStart;

    public DrawingCanvas()
    {
        AllowDrop = true;
        ClipToBounds = true;
        DrawingBrush.Freeze();
        PlacedBrush.Freeze();
    }

    public event Action<string>? StatusChanged;

    public void Open(string path)
    {
        var drawing = DxfSymbolReader.Load(path);
        _base = GeometryBuilder.Build(drawing);
        _units = drawing.Units;
        _placed.Clear();
        FitToView();
        StatusChanged?.Invoke($"{System.IO.Path.GetFileName(path)}  ({_units})");
    }

    public void ClearPlaced()
    {
        _placed.Clear();
        InvalidateVisual();
    }

    public void FitToView()
    {
        _autoFit = true;
        if (_base != null && ActualWidth > 0 && ActualHeight > 0)
        {
            var r = _base.Bounds;
            _scale = Math.Min(ActualWidth / Math.Max(r.Width, 1),
                              ActualHeight / Math.Max(r.Height, 1)) * 0.94;
            double cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            _offset = new Vector(ActualWidth / 2 - cx * _scale, ActualHeight / 2 - cy * _scale);
        }
        InvalidateVisual();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (_autoFit) FitToView();
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight));

        if (_base == null)
        {
            var hint = new FormattedText("Open a DXF drawing to begin", CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), 16, Brushes.Gray,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(hint, new Point(20, 20));
            return;
        }

        dc.PushTransform(new MatrixTransform(_scale, 0, 0, _scale, _offset.X, _offset.Y));

        DrawSymbol(dc, _base, DrawingBrush, 1.2 / _scale);

        foreach (var p in _placed)
        {
            dc.PushTransform(new MatrixTransform(p.Transform));
            DrawSymbol(dc, p.Symbol, PlacedBrush, 1.6 / (_scale * p.Factor));
            dc.Pop();
        }

        dc.Pop();
    }

    private static void DrawSymbol(DrawingContext dc, RenderedSymbol s, Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        dc.DrawGeometry(null, pen, s.Outline);
        dc.DrawGeometry(brush, null, s.Text);
    }

    // drop target
    protected override void OnDrop(DragEventArgs e)
    {
        e.Handled = true;
        if (_base == null)
        {
            StatusChanged?.Invoke("Open a drawing first.");
            return;
        }
        if (e.Data.GetData(SymbolDragFormat.Name) is not SymbolPlacement placement) return;

        try
        {
            // Read the geometry from the file in the placement, not from the panel.
            string key = placement.SourceFile + "|" + placement.BlockName;
            if (!_cache.TryGetValue(key, out var symbol))
            {
                symbol = GeometryBuilder.Build(DxfSymbolReader.Load(placement.SourceFile, placement.BlockName));
                _cache[key] = symbol;
            }

            // Mouse position (screen) -> view space.
            var pos = e.GetPosition(this);
            var view = new Point((pos.X - _offset.X) / _scale, (pos.Y - _offset.Y) / _scale);

            double factor = UnitConversion.Factor(placement.Units, _units);
            var b = symbol.Bounds;

            // The centre of the symbol's bounding box goes to the drop point.
            var m = Matrix.Identity;
            m.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
            m.Scale(factor, factor);
            m.Translate(view.X, view.Y);

            _placed.Add(new Placed(symbol, m, factor));
            InvalidateVisual();
            StatusChanged?.Invoke(
                $"Placed {placement.Name} at X={view.X:0}, Y={-view.Y:0} ({_units}) - {_placed.Count} placed");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke("Could not place symbol: " + ex.Message);
        }
    }
        protected override void OnMouseWheel(System.Windows.Input.MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_base == null) return;

        var m = e.GetPosition(this);
        double newScale = Math.Clamp(_scale * Math.Pow(1.0015, e.Delta), 1e-4, 1e3);
        double f = newScale / _scale;

        // Keep the drawing point under the cursor fixed while the scale changes.
        _offset = new Vector(m.X - (m.X - _offset.X) * f, m.Y - (m.Y - _offset.Y) * f);
        _scale = newScale;
        _autoFit = false;
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnMouseDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.ChangedButton == System.Windows.Input.MouseButton.Middle && _base != null)
        {
            _panning = true;
            _panStart = e.GetPosition(this);
            _panOffsetStart = _offset;
            CaptureMouse();
        }
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_panning) return;
        _offset = _panOffsetStart + (e.GetPosition(this) - _panStart);
        _autoFit = false;
        InvalidateVisual();
    }

    protected override void OnMouseUp(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (_panning && e.ChangedButton == System.Windows.Input.MouseButton.Middle)
        {
            _panning = false;
            ReleaseMouseCapture();
        }
    
}
}