namespace RustTattooPainter.Core;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb FromHex(uint hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);

    public uint ToHex() => ((uint)R << 16) | ((uint)G << 8) | B;
}

public readonly record struct Lab(double L, double A, double B);

public static class ColorMath
{
    private const double WhiteX = 0.95047;
    private const double WhiteY = 1.0;
    private const double WhiteZ = 1.08883;

    public static double SrgbToLinear(double channel)
    {
        return channel <= 0.04045
            ? channel / 12.92
            : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }

    public static Lab ToLab(Rgb color)
    {
        double r = SrgbToLinear(color.R / 255.0);
        double g = SrgbToLinear(color.G / 255.0);
        double b = SrgbToLinear(color.B / 255.0);

        double x = r * 0.4124564 + g * 0.3575761 + b * 0.1804375;
        double y = r * 0.2126729 + g * 0.7151522 + b * 0.0721750;
        double z = r * 0.0193339 + g * 0.1191920 + b * 0.9503041;

        double fx = LabF(x / WhiteX);
        double fy = LabF(y / WhiteY);
        double fz = LabF(z / WhiteZ);

        return new Lab(116.0 * fy - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz));
    }

    private static double LabF(double t)
    {
        return t > 0.008856 ? Math.Cbrt(t) : 7.787 * t + 16.0 / 116.0;
    }

    public static double DeltaE76(Lab a, Lab b)
    {
        double dl = a.L - b.L;
        double da = a.A - b.A;
        double db = a.B - b.B;
        return Math.Sqrt(dl * dl + da * da + db * db);
    }

    public static double LinearLuminance(Rgb color)
    {
        return 0.2126729 * SrgbToLinear(color.R / 255.0)
             + 0.7151522 * SrgbToLinear(color.G / 255.0)
             + 0.0721750 * SrgbToLinear(color.B / 255.0);
    }

    public static double Chroma(Lab lab)
    {
        return Math.Sqrt(lab.A * lab.A + lab.B * lab.B);
    }
}
