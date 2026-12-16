using System.ComponentModel;
using System.Runtime.InteropServices;
using RustTattooPainter.Core;

namespace RustTattooPainter.App.Interop;

internal static class ScreenCapture
{
    public static ImageData Capture(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), Texts.CaptureSizePositive);
        }

        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), Texts.GetDcFailed);
        }

        IntPtr memoryDc = IntPtr.Zero;
        IntPtr bitmap = IntPtr.Zero;
        IntPtr previousBitmap = IntPtr.Zero;
        try
        {
            memoryDc = NativeMethods.CreateCompatibleDC(screenDc);
            if (memoryDc == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), Texts.CreateCompatibleDcFailed);
            }

            NativeMethods.BITMAPINFO info = new()
            {
                bmiHeader = new NativeMethods.BITMAPINFOHEADER
                {
                    biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                    biWidth = width,
                    biHeight = -height,
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0,
                },
            };

            bitmap = NativeMethods.CreateDIBSection(
                screenDc,
                ref info,
                NativeMethods.DIB_RGB_COLORS,
                out IntPtr bits,
                IntPtr.Zero,
                0);
            if (bitmap == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), Texts.CreateDibSectionFailed);
            }

            previousBitmap = NativeMethods.SelectObject(memoryDc, bitmap);
            if (!NativeMethods.BitBlt(memoryDc, 0, 0, width, height, screenDc, x, y, NativeMethods.SRCCOPY))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), Texts.BitBltFailed);
            }

            byte[] pixels = new byte[width * height * 4];
            Marshal.Copy(bits, pixels, 0, pixels.Length);
            return new ImageData(width, height, pixels);
        }
        finally
        {
            if (previousBitmap != IntPtr.Zero)
            {
                NativeMethods.SelectObject(memoryDc, previousBitmap);
            }
            if (bitmap != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(bitmap);
            }
            if (memoryDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(memoryDc);
            }
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    public static Rgb SampleAverage(int x, int y, int radius)
    {
        int size = Math.Max(1, radius * 2 + 1);
        ImageData image = Capture(x - radius, y - radius, size, size);
        long sumB = 0;
        long sumG = 0;
        long sumR = 0;
        for (int i = 0; i < image.Bgra.Length; i += 4)
        {
            sumB += image.Bgra[i];
            sumG += image.Bgra[i + 1];
            sumR += image.Bgra[i + 2];
        }
        int count = size * size;
        return new Rgb((byte)(sumR / count), (byte)(sumG / count), (byte)(sumB / count));
    }
}
