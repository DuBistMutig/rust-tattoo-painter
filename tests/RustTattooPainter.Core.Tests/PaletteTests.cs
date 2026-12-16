using RustTattooPainter.Core;

namespace RustTattooPainter.Core.Tests;

public class PaletteTests
{
    private static readonly Palette Palette = Palette.CreateReference();

    [Fact]
    public void ReferencePaletteHas32Inks()
    {
        Assert.Equal(32, Palette.Inks.Count);
        Assert.Equal(32, Palette.ReferenceHex.Length);
        Assert.False(Palette.IsCalibrated);
    }

    [Fact]
    public void NearestInkReturnsExactSwatch()
    {
        for (int i = 0; i < Palette.Count; i++)
        {
            Assert.Equal(i, Palette.NearestInkIndex(Palette.Inks[i].Color));
        }
    }

    [Fact]
    public void DarkestInkIsTheTrueBlack()
    {
        int darkest = Palette.DarkestInkIndex();
        Assert.Equal(0x222226u, Palette.Inks[darkest].Color.ToHex());
    }

    [Fact]
    public void PassOrderRunsLightToDark()
    {
        int[] order = Palette.PassOrderLightToDark();
        Assert.Equal(32, order.Length);
        for (int i = 1; i < order.Length; i++)
        {
            Assert.True(
                Palette.Inks[order[i - 1]].Luminance >= Palette.Inks[order[i]].Luminance,
                "Pass order must be light to dark.");
        }
        Assert.Equal(Palette.DarkestInkIndex(), order[^1]);
    }

    [Fact]
    public void GrayRampContainsOnlyLowChromaInks()
    {
        int[] ramp = Palette.GrayRampIndices();
        Assert.NotEmpty(ramp);
        foreach (int index in ramp)
        {
            Assert.True(ColorMath.Chroma(Palette.Inks[index].Lab) < 12.0);
        }
        for (int i = 1; i < ramp.Length; i++)
        {
            Assert.True(Palette.Inks[ramp[i - 1]].Tone >= Palette.Inks[ramp[i]].Tone);
        }
    }

    [Fact]
    public void ComputeCentersInterpolatesGrid()
    {
        (int[] x, int[] y) = Palette.ComputeCenters(100, 200, 400, 900);
        Assert.Equal(100, x[0]);
        Assert.Equal(200, y[0]);
        Assert.Equal(400, x[31]);
        Assert.Equal(900, y[31]);
        Assert.Equal(100, x[4]);
        Assert.Equal(300, y[4]);
    }

    [Fact]
    public void ComputeCentersSupportsEightByFour()
    {
        (int[] x, int[] y) = Palette.ComputeCenters(100, 100, 700, 400, 8, 4);
        Assert.Equal(100, x[0]);
        Assert.Equal(100, y[0]);
        Assert.Equal(700, x[7]);
        Assert.Equal(100, y[7]);
        Assert.Equal(100, x[8]);
        Assert.Equal(200, y[8]);
        Assert.Equal(700, x[31]);
        Assert.Equal(400, y[31]);
    }

    [Fact]
    public void MapSampledCellsHandlesIdentity()
    {
        Rgb[] sampled = Palette.Inks.Select(ink => ink.Color).ToArray();
        int[] mapping = Palette.MapSampledCells(sampled, 25.0);
        for (int i = 0; i < 32; i++)
        {
            Assert.Equal(i, mapping[i]);
        }
    }

    [Fact]
    public void MapSampledCellsFollowsSwatchOrder()
    {
        Rgb[] sampled = new Rgb[32];
        int[] expected = new int[32];
        for (int i = 0; i < 32; i++)
        {
            int cell = (i * 7 + 3) % 32;
            sampled[cell] = Palette.Inks[i].Color;
            expected[i] = cell;
        }

        int[] mapping = Palette.MapSampledCells(sampled, 25.0);

        for (int i = 0; i < 32; i++)
        {
            Assert.Equal(expected[i], mapping[i]);
        }
    }

    [Fact]
    public void MapSampledCellsRejectsUnrelatedColours()
    {
        Rgb[] sampled = Enumerable.Repeat(new Rgb(0, 255, 0), 32).ToArray();
        int[] mapping = Palette.MapSampledCells(sampled, 25.0);
        Assert.All(mapping, cell => Assert.Equal(-1, cell));
    }

    [Fact]
    public void CountMatchingInksAcceptsExactColours()
    {
        Rgb[] sampled = Palette.Inks.Select(ink => ink.Color).ToArray();
        Assert.Equal(32, Palette.CountMatchingInks(sampled, 10.0));
    }

    [Fact]
    public void CountMatchingInksRejectsUnrelatedColours()
    {
        Rgb[] sampled = Enumerable.Repeat(new Rgb(0, 255, 0), 32).ToArray();
        Assert.True(Palette.CountMatchingInks(sampled, 10.0) < 4);
    }

    [Fact]
    public void CalibratedPaletteUsesSampledColours()
    {
        PaletteCalibrationData data = new()
        {
            ClientWidth = 1920,
            ClientHeight = 1080,
            OffsetX = Enumerable.Range(0, 32).Select(i => 100 + (i % 4) * 20).ToArray(),
            OffsetY = Enumerable.Range(0, 32).Select(i => 200 + (i / 4) * 20).ToArray(),
            Colors = Enumerable.Range(0, 32).Select(i => 0x102030u + (uint)i).ToArray(),
            SwatchWidth = 20,
            SwatchHeight = 20,
        };

        Palette calibrated = Palette.CreateCalibrated(data);

        Assert.True(calibrated.IsCalibrated);
        Assert.Equal(0x102030u, calibrated.Inks[0].Color.ToHex());
        Assert.Equal(0x10204Fu, calibrated.Inks[31].Color.ToHex());
        Assert.NotNull(calibrated.Calibration);
    }
}
