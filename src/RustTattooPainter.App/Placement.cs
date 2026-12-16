using RustTattooPainter.Core;

namespace RustTattooPainter.App;

public sealed class Placement
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double RotationDegrees { get; set; }

    public int CenterX => X + Width / 2;
    public int CenterY => Y + Height / 2;

    public PaintRect ToPaintRect()
    {
        return new PaintRect(X, Y, Width, Height);
    }

    public Placement Clone()
    {
        return new Placement
        {
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
            RotationDegrees = RotationDegrees,
        };
    }
}
