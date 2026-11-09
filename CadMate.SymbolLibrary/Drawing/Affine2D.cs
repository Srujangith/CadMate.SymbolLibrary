namespace CadMate.SymbolLibrary.Core.Drawing;

// <summary>x' = A·x + C·y + E ; y' = B·x + D·y + F</summary>
internal readonly record struct Affine2D(double A, double B, double C, double D, double E, double F)
{
    public static Affine2D Identity => new(1, 0, 0, 1, 0, 0);

    public static Affine2D Translation(double dx, double dy) => new(1, 0, 0, 1, dx, dy);

    // <summary>world = pos + Rotate(rot) * Scale(sx, sy) * (p - origin)</summary>
    public static Affine2D ForInsert(double posX, double posY, double rotDeg,
                                     double sx, double sy, double ox, double oy)
    {
        double r = rotDeg * Math.PI / 180, cos = Math.Cos(r), sin = Math.Sin(r);
        double a = cos * sx, b = sin * sx, c = -sin * sy, d = cos * sy;
        return new Affine2D(a, b, c, d, posX - (a * ox + c * oy), posY - (b * ox + d * oy));
    }

    public Point2 Apply(double x, double y) => new(A * x + C * y + E, B * x + D * y + F);

    // <summary>"Apply inner first, then this."</summary>
    public Affine2D After(Affine2D inner) => new(
        A * inner.A + C * inner.B,
        B * inner.A + D * inner.B,
        A * inner.C + C * inner.D,
        B * inner.C + D * inner.D,
        A * inner.E + C * inner.F + E,
        B * inner.E + D * inner.F + F);

    public double ScaleX => Math.Sqrt(A * A + B * B);
    public double RotationDegrees => Math.Atan2(B, A) * 180 / Math.PI;
}