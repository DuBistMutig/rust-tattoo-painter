namespace RustTattooPainter.Core;

public readonly record struct PaintPoint(int X, int Y);

public readonly record struct PaintRect(int X, int Y, int Width, int Height);

public sealed record PaintStroke(int InkIndex, PaintPoint Start, PaintPoint End)
{
    public double Length
    {
        get
        {
            double dx = End.X - Start.X;
            double dy = End.Y - Start.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}

public sealed record PaintPass(int InkIndex, int FirstStroke, int StrokeCount);

public sealed class PaintPlan
{
    public IReadOnlyList<PaintStroke> Strokes { get; }
    public IReadOnlyList<PaintPass> Passes { get; }
    public int EventCount { get; }

    public PaintPlan(IReadOnlyList<PaintStroke> strokes, IReadOnlyList<PaintPass> passes, int eventCount)
    {
        Strokes = strokes;
        Passes = passes;
        EventCount = eventCount;
    }

    public TimeSpan Estimate(int paceMilliseconds)
    {
        return TimeSpan.FromMilliseconds((long)EventCount * paceMilliseconds);
    }
}

public static class StrokePlanner
{
    public static PaintPlan Build(
        CellPlan cells,
        Palette palette,
        PaintRect rect,
        double rotationDegrees,
        int stepPixels = 3)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(palette);
        if (stepPixels < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(stepPixels), "Step must be at least 1 pixel.");
        }

        double centerX = rect.X + rect.Width / 2.0;
        double centerY = rect.Y + rect.Height / 2.0;
        double radians = rotationDegrees * Math.PI / 180.0;
        double cos = Math.Cos(radians);
        double sin = Math.Sin(radians);
        int spacing = cells.RowSpacing;

        List<PaintStroke> strokes = new();
        List<PaintPass> passes = new();

        foreach (int ink in palette.PassOrderLightToDark())
        {
            int firstStroke = strokes.Count;

            for (int row = 0; row < cells.Rows; row++)
            {
                int rowBase = row * cells.Cols;
                bool leftToRight = row % 2 == 0;
                int col = 0;
                while (col < cells.Cols)
                {
                    if (cells.InkIndex[rowBase + col] != ink + 1)
                    {
                        col++;
                        continue;
                    }

                    int runStart = col;
                    while (col + 1 < cells.Cols && cells.InkIndex[rowBase + col + 1] == ink + 1)
                    {
                        col++;
                    }
                    int runEnd = col;
                    col++;

                    int firstCell = leftToRight ? runStart : runEnd;
                    int lastCell = leftToRight ? runEnd : runStart;

                    double startX = rect.X + firstCell * spacing + spacing / 2.0;
                    double startY = rect.Y + row * spacing + spacing / 2.0;
                    double endX = rect.X + lastCell * spacing + spacing / 2.0;
                    double endY = startY;

                    PaintPoint start = Rotate(startX, startY, centerX, centerY, cos, sin);
                    PaintPoint end = Rotate(endX, endY, centerX, centerY, cos, sin);
                    strokes.Add(new PaintStroke(ink, start, end));
                }
            }

            if (strokes.Count > firstStroke)
            {
                passes.Add(new PaintPass(ink, firstStroke, strokes.Count - firstStroke));
            }
        }

        int events = 0;
        foreach (PaintStroke stroke in strokes)
        {
            int steps = stroke.Length < 0.5
                ? 1
                : Math.Max(1, (int)Math.Ceiling(stroke.Length / stepPixels));
            events += steps + 3;
        }
        events += passes.Count * 3;

        return new PaintPlan(strokes, passes, events);
    }

    private static PaintPoint Rotate(
        double x,
        double y,
        double centerX,
        double centerY,
        double cos,
        double sin)
    {
        double dx = x - centerX;
        double dy = y - centerY;
        return new PaintPoint(
            (int)Math.Round(centerX + dx * cos - dy * sin),
            (int)Math.Round(centerY + dx * sin + dy * cos));
    }
}
