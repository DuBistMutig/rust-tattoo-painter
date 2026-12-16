using RustTattooPainter.Core;

namespace RustTattooPainter.Core.Tests;

public class ImagePipelineTests
{
    private static readonly Palette Palette = Palette.CreateReference();

    private static ImageData Solid(int width, int height, byte b, byte g, byte r, byte a)
    {
        byte[] pixels = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++)
        {
            pixels[i * 4] = b;
            pixels[i * 4 + 1] = g;
            pixels[i * 4 + 2] = r;
            pixels[i * 4 + 3] = a;
        }
        return new ImageData(width, height, pixels);
    }

    private static ImageData Build(int width, int height, Func<int, int, (byte B, byte G, byte R, byte A)> pixel)
    {
        byte[] pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                (byte b, byte g, byte r, byte a) = pixel(x, y);
                int offset = (y * width + x) * 4;
                pixels[offset] = b;
                pixels[offset + 1] = g;
                pixels[offset + 2] = r;
                pixels[offset + 3] = a;
            }
        }
        return new ImageData(width, height, pixels);
    }

    [Fact]
    public void WhiteImageProducesNoInk()
    {
        CellPlan plan = ImagePipeline.Build(
            Solid(8, 8, 255, 255, 255, 255), 8, 8,
            new PipelineOptions { Mode = PaintMode.Color, RowSpacing = 1 }, Palette);

        Assert.Equal(64, plan.InkIndex.Length);
        Assert.All(plan.InkIndex, ink => Assert.Equal(0, ink));
        Assert.Equal(0, plan.PaintedCellCount);
    }

    [Fact]
    public void TransparentImageProducesNoInk()
    {
        CellPlan plan = ImagePipeline.Build(
            Solid(8, 8, 0, 0, 0, 0), 8, 8,
            new PipelineOptions { Mode = PaintMode.LineArt, RowSpacing = 1 }, Palette);

        Assert.All(plan.InkIndex, ink => Assert.Equal(0, ink));
    }

    [Fact]
    public void BlackImageLineArtPaintsDarkestInkEverywhere()
    {
        CellPlan plan = ImagePipeline.Build(
            Solid(8, 8, 0, 0, 0, 255), 8, 8,
            new PipelineOptions { Mode = PaintMode.LineArt, RowSpacing = 1 }, Palette);

        int expected = Palette.DarkestInkIndex() + 1;
        Assert.All(plan.InkIndex, ink => Assert.Equal(expected, ink));
        Assert.Equal(64, plan.PaintedCellCount);
    }

    [Fact]
    public void LineArtThresholdSeparatesBlackAndWhiteHalves()
    {
        ImageData image = Build(8, 8, (x, _) => x < 4 ? ((byte)0, (byte)0, (byte)0, (byte)255) : ((byte)255, (byte)255, (byte)255, (byte)255));

        CellPlan plan = ImagePipeline.Build(
            image, 8, 8,
            new PipelineOptions { Mode = PaintMode.LineArt, RowSpacing = 1 }, Palette);

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                int ink = plan.InkIndex[y * 8 + x];
                if (x < 4)
                {
                    Assert.True(ink > 0);
                }
                else
                {
                    Assert.Equal(0, ink);
                }
            }
        }
    }

    [Fact]
    public void PureRedSnapsToRedPaletteInk()
    {
        CellPlan plan = ImagePipeline.Build(
            Solid(4, 4, 0, 0, 255, 255), 4, 4,
            new PipelineOptions { Mode = PaintMode.Color, RowSpacing = 1 }, Palette);

        Assert.All(plan.InkIndex, ink => Assert.Equal(11, ink));
        Assert.Equal(0xe31622u, Palette.Inks[10].Color.ToHex());
    }

    [Fact]
    public void LightGreyAboveCutoffIsBareSkin()
    {
        ImageData image = Build(2, 1, (x, _) => x == 0
            ? ((byte)240, (byte)240, (byte)240, (byte)255)
            : ((byte)250, (byte)250, (byte)250, (byte)255));

        CellPlan plan = ImagePipeline.Build(
            image, 2, 1,
            new PipelineOptions { Mode = PaintMode.Color, RowSpacing = 1 }, Palette);

        Assert.True(plan.InkIndex[0] > 0);
        Assert.Equal(0, plan.InkIndex[1]);
    }

    [Fact]
    public void LowAlphaCellsAreBareSkin()
    {
        ImageData image = Build(2, 1, (x, _) => x == 0
            ? ((byte)0, (byte)0, (byte)0, (byte)100)
            : ((byte)0, (byte)0, (byte)0, (byte)200));

        CellPlan plan = ImagePipeline.Build(
            image, 2, 1,
            new PipelineOptions { Mode = PaintMode.LineArt, RowSpacing = 1 }, Palette);

        Assert.Equal(0, plan.InkIndex[0]);
        Assert.True(plan.InkIndex[1] > 0);
    }

    [Fact]
    public void RowSpacingDefinesCellGrid()
    {
        CellPlan plan = ImagePipeline.Build(
            Solid(8, 8, 0, 0, 0, 255), 8, 8,
            new PipelineOptions { Mode = PaintMode.LineArt, RowSpacing = 2 }, Palette);

        Assert.Equal(4, plan.Cols);
        Assert.Equal(4, plan.Rows);
        Assert.Equal(16, plan.InkIndex.Length);
        Assert.Equal(16 * 4, plan.PreviewBgra.Length);
    }

    [Fact]
    public void PhotoModeDithersGradientAcrossSeveralInks()
    {
        ImageData image = Build(32, 1, (x, _) =>
        {
            byte value = (byte)(x * 8);
            return (value, value, value, (byte)255);
        });

        CellPlan plan = ImagePipeline.Build(
            image, 32, 1,
            new PipelineOptions { Mode = PaintMode.Photo, RowSpacing = 1 }, Palette);

        int usedInks = plan.InkCellCounts.Count(count => count > 0);
        Assert.True(usedInks >= 2, $"Expected at least two gray inks, got {usedInks}.");
        Assert.True(plan.PaintedCellCount > 0);
        Assert.True(plan.PaintedCellCount < 32, "Bright end of the gradient must stay bare skin.");
    }

    [Fact]
    public void PreviewMarksPaintedCellsOpaque()
    {
        CellPlan plan = ImagePipeline.Build(
            Solid(2, 1, 0, 0, 0, 255), 2, 1,
            new PipelineOptions { Mode = PaintMode.LineArt, RowSpacing = 1 }, Palette);

        Assert.Equal(255, plan.PreviewBgra[3]);
        Assert.Equal(255, plan.PreviewBgra[7]);
    }
}
