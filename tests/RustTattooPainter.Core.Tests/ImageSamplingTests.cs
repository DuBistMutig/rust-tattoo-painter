using RustTattooPainter.Core;

namespace RustTattooPainter.Core.Tests;

public class ImageSamplingTests
{
    [Fact]
    public void SampleAverageAveragesTheRegion()
    {
        byte[] pixels = new byte[4 * 1 * 4];
        for (int i = 0; i < 2; i++)
        {
            int offset = i * 4;
            pixels[offset + 3] = 255;
        }
        for (int i = 2; i < 4; i++)
        {
            int offset = i * 4;
            pixels[offset] = 255;
            pixels[offset + 1] = 255;
            pixels[offset + 2] = 255;
            pixels[offset + 3] = 255;
        }
        ImageData image = new(4, 1, pixels);

        Rgb average = ImageSampling.SampleAverage(image, 1, 0, 2);

        Assert.Equal(127, average.R);
        Assert.Equal(127, average.G);
        Assert.Equal(127, average.B);
    }

    [Fact]
    public void SampleAverageClipsToImageBounds()
    {
        ImageData image = new(2, 2, new byte[2 * 2 * 4]);
        Rgb average = ImageSampling.SampleAverage(image, 0, 0, 10);
        Assert.Equal(new Rgb(0, 0, 0), average);
    }
}
