namespace RustTattooPainter.Core;

public static class ImageSampling
{
    public static Rgb SampleAverage(ImageData image, int x, int y, int radius)
    {
        ArgumentNullException.ThrowIfNull(image);
        int x0 = Math.Max(0, x - radius);
        int x1 = Math.Min(image.Width - 1, x + radius);
        int y0 = Math.Max(0, y - radius);
        int y1 = Math.Min(image.Height - 1, y + radius);

        long sumB = 0;
        long sumG = 0;
        long sumR = 0;
        int count = 0;
        for (int yy = y0; yy <= y1; yy++)
        {
            int rowOffset = yy * image.Width * 4;
            for (int xx = x0; xx <= x1; xx++)
            {
                int offset = rowOffset + xx * 4;
                sumB += image.Bgra[offset];
                sumG += image.Bgra[offset + 1];
                sumR += image.Bgra[offset + 2];
                count++;
            }
        }

        if (count == 0)
        {
            return default;
        }
        return new Rgb((byte)(sumR / count), (byte)(sumG / count), (byte)(sumB / count));
    }
}
