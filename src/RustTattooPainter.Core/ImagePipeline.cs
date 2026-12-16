namespace RustTattooPainter.Core;

public enum PaintMode
{
    Color,
    LineArt,
    Photo,
}

public sealed class PipelineOptions
{
    public PaintMode Mode { get; init; } = PaintMode.Color;

    public int RowSpacing { get; init; } = 2;

    public double LineArtThreshold { get; init; } = 0.62;

    public double WhiteCutoff { get; init; } = 0.93;

    public bool UseAlpha { get; init; } = true;
}

public sealed class CellPlan
{
    public int Rows { get; }
    public int Cols { get; }
    public int RowSpacing { get; }

    public int[] InkIndex { get; }

    public byte[] PreviewBgra { get; }

    public int[] InkCellCounts { get; }
    public int PaintedCellCount { get; }

    public CellPlan(int rows, int cols, int rowSpacing, int[] inkIndex, byte[] previewBgra, int[] inkCellCounts)
    {
        Rows = rows;
        Cols = cols;
        RowSpacing = rowSpacing;
        InkIndex = inkIndex;
        PreviewBgra = previewBgra;
        InkCellCounts = inkCellCounts;
        PaintedCellCount = inkIndex.Count(value => value > 0);
    }
}

public static class ImagePipeline
{
    public static CellPlan Build(ImageData source, int targetWidthPx, int targetHeightPx, PipelineOptions options, Palette palette)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(palette);
        if (targetWidthPx <= 0 || targetHeightPx <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetWidthPx), "Target size must be positive.");
        }
        if (options.RowSpacing < 1 || options.RowSpacing > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Row spacing must be between 1 and 8.");
        }

        int cols = Math.Max(1, (targetWidthPx + options.RowSpacing - 1) / options.RowSpacing);
        int rows = Math.Max(1, (targetHeightPx + options.RowSpacing - 1) / options.RowSpacing);
        int cells = rows * cols;

        long[] sumB = new long[cells];
        long[] sumG = new long[cells];
        long[] sumR = new long[cells];
        long[] sumA = new long[cells];
        long[] sumWeightedB = new long[cells];
        long[] sumWeightedG = new long[cells];
        long[] sumWeightedR = new long[cells];
        int[] counts = new int[cells];

        byte[] pixels = source.Bgra;
        int width = source.Width;
        int height = source.Height;

        for (int y = 0; y < height; y++)
        {
            int cellRow = (int)((long)y * rows / height);
            int rowBase = cellRow * cols;
            int pixelRow = y * width * 4;
            for (int x = 0; x < width; x++)
            {
                int cell = rowBase + (int)((long)x * cols / width);
                int offset = pixelRow + x * 4;
                byte b = pixels[offset];
                byte g = pixels[offset + 1];
                byte r = pixels[offset + 2];
                byte a = pixels[offset + 3];

                sumB[cell] += b;
                sumG[cell] += g;
                sumR[cell] += r;
                sumA[cell] += a;
                sumWeightedB[cell] += b * (long)a;
                sumWeightedG[cell] += g * (long)a;
                sumWeightedR[cell] += r * (long)a;
                counts[cell]++;
            }
        }

        double[] luminance = new double[cells];
        double[] tone = new double[cells];
        bool[] paintable = new bool[cells];
        Rgb[] cellColor = new Rgb[cells];

        for (int cell = 0; cell < cells; cell++)
        {
            long count = Math.Max(1, counts[cell]);
            double meanAlpha = sumA[cell] / (double)count;

            Rgb color;
            if (options.UseAlpha && sumA[cell] > 0)
            {
                color = new Rgb(
                    (byte)(sumWeightedR[cell] / sumA[cell]),
                    (byte)(sumWeightedG[cell] / sumA[cell]),
                    (byte)(sumWeightedB[cell] / sumA[cell]));
            }
            else
            {
                color = new Rgb(
                    (byte)(sumR[cell] / count),
                    (byte)(sumG[cell] / count),
                    (byte)(sumB[cell] / count));
            }

            cellColor[cell] = color;
            luminance[cell] = ColorMath.LinearLuminance(color);
            tone[cell] = ColorMath.ToLab(color).L / 100.0;
            paintable[cell] = !(options.UseAlpha && meanAlpha < 128.0)
                              && luminance[cell] <= options.WhiteCutoff;
        }

        int[] inkIndex = new int[cells];

        switch (options.Mode)
        {
            case PaintMode.Color:
            {
                for (int cell = 0; cell < cells; cell++)
                {
                    if (paintable[cell])
                    {
                        inkIndex[cell] = palette.NearestInkIndex(cellColor[cell]) + 1;
                    }
                }
                break;
            }

            case PaintMode.LineArt:
            {
                int ink = palette.DarkestInkIndex() + 1;
                for (int cell = 0; cell < cells; cell++)
                {
                    if (paintable[cell] && luminance[cell] < options.LineArtThreshold)
                    {
                        inkIndex[cell] = ink;
                    }
                }
                break;
            }

            case PaintMode.Photo:
            {
                ApplyPhotoDither(rows, cols, tone, paintable, palette, inkIndex);
                break;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(options), "Unknown paint mode.");
        }

        byte[] preview = new byte[cells * 4];
        int[] inkCellCounts = new int[Palette.Count];
        for (int cell = 0; cell < cells; cell++)
        {
            int ink = inkIndex[cell];
            if (ink > 0)
            {
                Rgb color = palette.Inks[ink - 1].Color;
                int offset = cell * 4;
                preview[offset] = color.B;
                preview[offset + 1] = color.G;
                preview[offset + 2] = color.R;
                preview[offset + 3] = 255;
                inkCellCounts[ink - 1]++;
            }
        }

        return new CellPlan(rows, cols, options.RowSpacing, inkIndex, preview, inkCellCounts);
    }

    private static void ApplyPhotoDither(
        int rows,
        int cols,
        double[] tone,
        bool[] paintable,
        Palette palette,
        int[] inkIndex)
    {
        int[] rampInks = palette.GrayRampIndices();
        double[] rampTones = new double[rampInks.Length];
        for (int i = 0; i < rampInks.Length; i++)
        {
            rampTones[i] = palette.Inks[rampInks[i]].Tone;
        }

        double[] currentError = new double[cols];
        double[] nextError = new double[cols];

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                int cell = row * cols + col;
                double target = paintable[cell] ? tone[cell] : 1.0;
                double value = Math.Clamp(target + currentError[col], 0.0, 1.0);

                int chosenInk = -1;
                double chosenTone = 1.0;
                double bestDistance = Math.Abs(value - 1.0);
                for (int i = 0; i < rampInks.Length; i++)
                {
                    double distance = Math.Abs(value - rampTones[i]);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        chosenInk = rampInks[i];
                        chosenTone = rampTones[i];
                    }
                }

                if (paintable[cell] && chosenInk >= 0)
                {
                    inkIndex[cell] = chosenInk + 1;
                }

                double error = value - chosenTone;
                if (col + 1 < cols)
                {
                    currentError[col + 1] += error * 7.0 / 16.0;
                }
                if (row + 1 < rows)
                {
                    if (col > 0)
                    {
                        nextError[col - 1] += error * 3.0 / 16.0;
                    }
                    nextError[col] += error * 5.0 / 16.0;
                    if (col + 1 < cols)
                    {
                        nextError[col + 1] += error * 1.0 / 16.0;
                    }
                }
            }

            (currentError, nextError) = (nextError, currentError);
            Array.Clear(nextError);
        }
    }
}
