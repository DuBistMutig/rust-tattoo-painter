namespace RustTattooPainter.Core;

public sealed class ImageData
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Bgra { get; }

    public ImageData(int width, int height, byte[] bgra)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Image dimensions must be positive.");
        }
        if (bgra.Length != width * height * 4)
        {
            throw new ArgumentException("Pixel buffer length does not match width * height * 4.", nameof(bgra));
        }
        Width = width;
        Height = height;
        Bgra = bgra;
    }

    public bool HasTransparency()
    {
        for (int i = 3; i < Bgra.Length; i += 4)
        {
            if (Bgra[i] < 255)
            {
                return true;
            }
        }
        return false;
    }
}
