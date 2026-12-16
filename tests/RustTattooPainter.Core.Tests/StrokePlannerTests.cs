using RustTattooPainter.Core;

namespace RustTattooPainter.Core.Tests;

public class StrokePlannerTests
{
    private static readonly Palette Palette = Palette.CreateReference();

    private static CellPlan Cells(int rows, int cols, int spacing, int[] inkIndex)
    {
        int[] counts = new int[Palette.Count];
        foreach (int ink in inkIndex)
        {
            if (ink > 0)
            {
                counts[ink - 1]++;
            }
        }
        return new CellPlan(rows, cols, spacing, inkIndex, new byte[rows * cols * 4], counts);
    }

    [Fact]
    public void SingleRunBecomesOneStroke()
    {
        CellPlan cells = Cells(1, 4, 2, new[] { 2, 2, 2, 2 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(10, 20, 8, 2), 0);

        Assert.Single(plan.Strokes);
        PaintStroke stroke = plan.Strokes[0];
        Assert.Equal(1, stroke.InkIndex);
        Assert.Equal(new PaintPoint(11, 21), stroke.Start);
        Assert.Equal(new PaintPoint(17, 21), stroke.End);
        Assert.Single(plan.Passes);
    }

    [Fact]
    public void RowsAlternateDirection()
    {
        CellPlan cells = Cells(2, 2, 2, new[] { 2, 2, 2, 2 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(10, 20, 4, 4), 0);

        Assert.Equal(2, plan.Strokes.Count);
        Assert.Equal(new PaintPoint(11, 21), plan.Strokes[0].Start);
        Assert.Equal(new PaintPoint(13, 21), plan.Strokes[0].End);
        Assert.Equal(new PaintPoint(13, 23), plan.Strokes[1].Start);
        Assert.Equal(new PaintPoint(11, 23), plan.Strokes[1].End);
    }

    [Fact]
    public void RotationRotatesStrokeAroundRectCenter()
    {
        CellPlan cells = Cells(1, 2, 2, new[] { 2, 2 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(0, 0, 4, 2), 90);

        Assert.Single(plan.Strokes);
        Assert.Equal(new PaintPoint(2, 0), plan.Strokes[0].Start);
        Assert.Equal(new PaintPoint(2, 2), plan.Strokes[0].End);
    }

    [Fact]
    public void GapsSplitRunsIntoSeparateStrokes()
    {
        CellPlan cells = Cells(1, 5, 2, new[] { 2, 0, 2, 2, 0 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(0, 0, 10, 2), 0);

        Assert.Equal(2, plan.Strokes.Count);
        Assert.Equal(new PaintPoint(1, 1), plan.Strokes[0].Start);
        Assert.Equal(new PaintPoint(1, 1), plan.Strokes[0].End);
        Assert.Equal(new PaintPoint(5, 1), plan.Strokes[1].Start);
        Assert.Equal(new PaintPoint(7, 1), plan.Strokes[1].End);
    }

    [Fact]
    public void PassesRunLightToDark()
    {
        CellPlan cells = Cells(1, 2, 2, new[] { 1, 2 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(0, 0, 4, 2), 0);

        Assert.Equal(2, plan.Passes.Count);
        Assert.Equal(1, plan.Passes[0].InkIndex);
        Assert.Equal(0, plan.Passes[1].InkIndex);
        Assert.Equal(0, plan.Passes[0].FirstStroke);
        Assert.Equal(1, plan.Passes[1].FirstStroke);
        Assert.Equal(1, plan.Passes[0].StrokeCount);
        Assert.Equal(1, plan.Passes[1].StrokeCount);
    }

    [Fact]
    public void EmptyPlanHasNoStrokes()
    {
        CellPlan cells = Cells(2, 2, 2, new[] { 0, 0, 0, 0 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(0, 0, 4, 4), 0);

        Assert.Empty(plan.Strokes);
        Assert.Empty(plan.Passes);
        Assert.Equal(0, plan.EventCount);
    }

    [Fact]
    public void EstimateCountsMoveDownDragUpPerStroke()
    {
        CellPlan cells = Cells(1, 1, 2, new[] { 2 });
        PaintPlan plan = StrokePlanner.Build(cells, Palette, new PaintRect(0, 0, 2, 2), 0);

        Assert.Equal(1 + 1 + 1 + 1 + 3, plan.EventCount);
        Assert.Equal(TimeSpan.FromMilliseconds(7 * 32), plan.Estimate(32));
    }
}
