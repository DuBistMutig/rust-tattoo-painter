namespace RustTattooPainter.Core;

public sealed record PaletteInk(int Index, Rgb Color, Lab Lab, double Luminance, double Tone);

public sealed class Palette
{
    public const int Columns = 4;
    public const int Rows = 8;
    public const int Count = Columns * Rows;

    public static readonly uint[] ReferenceHex =
    {
        0x222226, 0x6a6e70, 0xb3b7b7, 0x492a1c,
        0x6a2e22, 0xa4471c, 0xc08a4f, 0x6e2258,
        0x6e0d22, 0xa3161c, 0xe31622, 0xf0402a,
        0xee5f0d, 0xf28a0d, 0xf6b21c, 0xf9dd0d,
        0xc9dc2a, 0x7dc242, 0x2ea042, 0x0d6a2a,
        0x1c492a, 0x16bfa0, 0x0d7f86, 0x16b5c9,
        0x56c0ff, 0x1c5bc6, 0x1c2a6a, 0x3b2a8f,
        0x5f409e, 0x9a62c9, 0xc2228a, 0xd45b88,
    };

    public IReadOnlyList<PaletteInk> Inks { get; }
    public bool IsCalibrated { get; }
    public PaletteCalibrationData? Calibration { get; }

    private Palette(IReadOnlyList<Rgb> colors, PaletteCalibrationData? calibration)
    {
        Inks = colors
            .Select((color, index) =>
            {
                Lab lab = ColorMath.ToLab(color);
                return new PaletteInk(index, color, lab, ColorMath.LinearLuminance(color), lab.L / 100.0);
            })
            .ToArray();
        Calibration = calibration;
        IsCalibrated = calibration is not null;
    }

    public static Palette CreateReference()
    {
        return new Palette(ReferenceHex.Select(Rgb.FromHex).ToArray(), null);
    }

    public static Palette CreateCalibrated(PaletteCalibrationData calibration)
    {
        ArgumentNullException.ThrowIfNull(calibration);
        if (calibration.Colors.Length != Count
            || calibration.OffsetX.Length != Count
            || calibration.OffsetY.Length != Count)
        {
            throw new ArgumentException("Calibration must contain exactly 32 swatches.", nameof(calibration));
        }
        return new Palette(calibration.Colors.Select(Rgb.FromHex).ToArray(), calibration);
    }

    public int NearestInkIndex(Rgb color)
    {
        Lab lab = ColorMath.ToLab(color);
        int best = 0;
        double bestDistance = double.MaxValue;
        for (int i = 0; i < Inks.Count; i++)
        {
            double distance = ColorMath.DeltaE76(lab, Inks[i].Lab);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }
        return best;
    }

    public int[] PassOrderLightToDark()
    {
        return Enumerable.Range(0, Count)
            .OrderByDescending(index => Inks[index].Luminance)
            .ToArray();
    }

    public int DarkestInkIndex()
    {
        int best = 0;
        for (int i = 1; i < Count; i++)
        {
            if (Inks[i].Luminance < Inks[best].Luminance)
            {
                best = i;
            }
        }
        return best;
    }

    public int[] GrayRampIndices()
    {
        return Enumerable.Range(0, Count)
            .Where(index => ColorMath.Chroma(Inks[index].Lab) < 12.0)
            .OrderByDescending(index => Inks[index].Tone)
            .ToArray();
    }

    public int CountMatchingInks(IReadOnlyList<Rgb> sampled, double maxDeltaE)
    {
        if (sampled.Count != Count)
        {
            throw new ArgumentException("Expected 32 sampled colours.", nameof(sampled));
        }
        int matches = 0;
        for (int i = 0; i < Count; i++)
        {
            if (ColorMath.DeltaE76(ColorMath.ToLab(sampled[i]), Inks[i].Lab) <= maxDeltaE)
            {
                matches++;
            }
        }
        return matches;
    }

    public static (int[] X, int[] Y) ComputeCenters(int firstX, int firstY, int lastX, int lastY)
    {
        return ComputeCenters(firstX, firstY, lastX, lastY, Columns, Rows);
    }

    public static (int[] X, int[] Y) ComputeCenters(
        int firstX,
        int firstY,
        int lastX,
        int lastY,
        int columns,
        int rows)
    {
        if (columns < 1 || rows < 1 || columns * rows != Count)
        {
            throw new ArgumentOutOfRangeException(nameof(columns), "Layout must cover exactly 32 swatches.");
        }
        double stepX = (lastX - firstX) / (double)(columns - 1);
        double stepY = (lastY - firstY) / (double)(rows - 1);
        int[] xs = new int[Count];
        int[] ys = new int[Count];
        for (int i = 0; i < Count; i++)
        {
            xs[i] = (int)Math.Round(firstX + stepX * (i % columns));
            ys[i] = (int)Math.Round(firstY + stepY * (i / columns));
        }
        return (xs, ys);
    }

    public int[] MapSampledCells(IReadOnlyList<Rgb> sampledCells, double maxDeltaE)
    {
        if (sampledCells.Count != Count)
        {
            throw new ArgumentException("Expected 32 sampled colours.", nameof(sampledCells));
        }

        Lab[] sampledLabs = sampledCells.Select(ColorMath.ToLab).ToArray();
        List<(double Distance, int Reference, int Cell)> pairs = new(Count * Count);
        for (int reference = 0; reference < Count; reference++)
        {
            for (int cell = 0; cell < Count; cell++)
            {
                pairs.Add((
                    ColorMath.DeltaE76(Inks[reference].Lab, sampledLabs[cell]),
                    reference,
                    cell));
            }
        }
        pairs.Sort((left, right) => left.Distance.CompareTo(right.Distance));

        int[] mapping = Enumerable.Repeat(-1, Count).ToArray();
        bool[] usedCells = new bool[Count];
        foreach ((double distance, int reference, int cell) in pairs)
        {
            if (distance > maxDeltaE)
            {
                break;
            }
            if (mapping[reference] >= 0 || usedCells[cell])
            {
                continue;
            }
            mapping[reference] = cell;
            usedCells[cell] = true;
        }
        return mapping;
    }
}

public sealed class PaletteCalibrationData
{
    public int ClientWidth { get; set; }
    public int ClientHeight { get; set; }
    public int[] OffsetX { get; set; } = Array.Empty<int>();
    public int[] OffsetY { get; set; } = Array.Empty<int>();
    public uint[] Colors { get; set; } = Array.Empty<uint>();
    public int SwatchWidth { get; set; }
    public int SwatchHeight { get; set; }

    public PaletteCalibrationData Clone()
    {
        return new PaletteCalibrationData
        {
            ClientWidth = ClientWidth,
            ClientHeight = ClientHeight,
            OffsetX = (int[])OffsetX.Clone(),
            OffsetY = (int[])OffsetY.Clone(),
            Colors = (uint[])Colors.Clone(),
            SwatchWidth = SwatchWidth,
            SwatchHeight = SwatchHeight,
        };
    }
}
