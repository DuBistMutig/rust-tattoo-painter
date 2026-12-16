using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RustTattooPainter.App.Interop;
using RustTattooPainter.Core;

namespace RustTattooPainter.App.Painting;

internal sealed class PaletteCalibrator
{
    private const double MatchDeltaE = 25.0;
    private const int MinimumMapped = 26;

    private readonly GameWindow _game;

    public PaletteCalibrator(GameWindow game)
    {
        _game = game;
    }

    private sealed record LayoutCandidate(
        int Columns,
        int Rows,
        int[] X,
        int[] Y,
        Rgb[] Sampled,
        int[] Mapping,
        int Mapped,
        int SwatchWidth,
        int SwatchHeight);

    public async Task<Palette?> RunAsync(Action<string> onStatus)
    {
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            throw new InvalidOperationException(
                Texts.CalibrationForegroundRequired);
        }

        onStatus(Texts.CalibrationTopLeftPrompt);
        (int firstX, int firstY) = await WaitForClickAsync(snapshot);

        onStatus(Texts.CalibrationBottomRightPrompt);
        (int lastX, int lastY) = await WaitForClickAsync(snapshot);

        if (!_game.TryGetForeground(out GameWindowSnapshot after) || !after.HasSameBounds(snapshot))
        {
            throw new InvalidOperationException(Texts.CalibrationWindowMoved);
        }

        ImageData screen = ScreenCapture.Capture(
            snapshot.ClientX,
            snapshot.ClientY,
            snapshot.ClientWidth,
            snapshot.ClientHeight);
        SaveCalibrationPng(screen);

        Palette reference = Palette.CreateReference();
        List<LayoutCandidate> candidates = new();

        foreach ((int columns, int rows) in new[] { (4, 8), (8, 4) })
        {
            (int[] xs, int[] ys) = Palette.ComputeCenters(
                firstX,
                firstY,
                lastX,
                lastY,
                columns,
                rows);
            int swatchWidth = Math.Max(4, (int)Math.Round((lastX - firstX) / (double)(columns - 1)));
            int swatchHeight = Math.Max(4, (int)Math.Round((lastY - firstY) / (double)(rows - 1)));
            int radius = Math.Max(2, Math.Min(swatchWidth, swatchHeight) / 4);

            Rgb[] sampled = new Rgb[Palette.Count];
            for (int i = 0; i < Palette.Count; i++)
            {
                sampled[i] = ImageSampling.SampleAverage(
                    screen,
                    xs[i] - snapshot.ClientX,
                    ys[i] - snapshot.ClientY,
                    radius);
            }

            int[] mapping = reference.MapSampledCells(sampled, MatchDeltaE);
            int mapped = mapping.Count(index => index >= 0);
            candidates.Add(new LayoutCandidate(
                columns,
                rows,
                xs,
                ys,
                sampled,
                mapping,
                mapped,
                swatchWidth,
                swatchHeight));
        }

        LayoutCandidate best = candidates
            .OrderByDescending(candidate => candidate.Mapped)
            .First();

        string layouts = string.Join(" / ", candidates.Select(c => $"{c.Columns}x{c.Rows}:{c.Mapped}/32"));
        AppLog.Write(Texts.CalibrationLog(
            snapshot.ClientWidth,
            snapshot.ClientHeight,
            firstX - snapshot.ClientX,
            firstY - snapshot.ClientY,
            lastX - snapshot.ClientX,
            lastY - snapshot.ClientY,
            layouts));
        AppLog.Write(Texts.CalibrationSampled(
            string.Join(",", best.Sampled.Select(color => color.ToHex().ToString("x6")))));

        if (best.Mapped < MinimumMapped)
        {
            throw new InvalidOperationException(Texts.PaletteNotRecognised(
                best.Mapped,
                best.Columns,
                best.Rows,
                Path.Combine(AppLog.DirectoryPath, "calibration.png")));
        }

        onStatus(Texts.PaletteMatched(best.Mapped, best.Columns, best.Rows));

        int[] offsetX = new int[Palette.Count];
        int[] offsetY = new int[Palette.Count];
        uint[] colors = new uint[Palette.Count];
        for (int referenceIndex = 0; referenceIndex < Palette.Count; referenceIndex++)
        {
            int cell = best.Mapping[referenceIndex];
            if (cell < 0)
            {
                cell = referenceIndex;
            }
            offsetX[referenceIndex] = best.X[cell] - snapshot.ClientX;
            offsetY[referenceIndex] = best.Y[cell] - snapshot.ClientY;
            colors[referenceIndex] = best.Sampled[cell].ToHex();
        }

        PaletteCalibrationData data = new()
        {
            ClientWidth = snapshot.ClientWidth,
            ClientHeight = snapshot.ClientHeight,
            OffsetX = offsetX,
            OffsetY = offsetY,
            Colors = colors,
            SwatchWidth = best.SwatchWidth,
            SwatchHeight = best.SwatchHeight,
        };

        return Palette.CreateCalibrated(data);
    }

    private async Task<(int X, int Y)> WaitForClickAsync(GameWindowSnapshot snapshot)
    {
        int releaseWait = 0;
        while ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0)
        {
            await Task.Delay(5);
            if (++releaseWait > 2000)
            {
                throw new InvalidOperationException(Texts.CalibrationLeftButtonStuck);
            }
        }

        bool wasDown = false;
        while (true)
        {
            await Task.Delay(5);

            bool down = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            if (down && !wasDown)
            {
                if (!_game.TryGetForeground(out GameWindowSnapshot current)
                    || !current.HasSameBounds(snapshot))
                {
                    throw new InvalidOperationException(Texts.CalibrationLostFocus);
                }
                if (!NativeMethods.GetCursorPos(out NativeMethods.POINT point))
                {
                    throw new InvalidOperationException(Texts.CalibrationCursorFailed);
                }
                if (point.X < snapshot.ClientX
                    || point.X >= snapshot.ClientX + snapshot.ClientWidth
                    || point.Y < snapshot.ClientY
                    || point.Y >= snapshot.ClientY + snapshot.ClientHeight)
                {
                    throw new InvalidOperationException(Texts.CalibrationClickOutside);
                }

                int clickX = point.X;
                int clickY = point.Y;
                int holdWait = 0;
                while ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0)
                {
                    await Task.Delay(5);
                    if (++holdWait > 2000)
                    {
                        break;
                    }
                }
                return (clickX, clickY);
            }
            wasDown = down;
        }
    }

    private static void SaveCalibrationPng(ImageData image)
    {
        try
        {
            BitmapSource bitmap = BitmapSource.Create(
                image.Width,
                image.Height,
                96,
                96,
                PixelFormats.Bgra32,
                null,
                image.Bgra,
                image.Width * 4);
            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            string path = Path.Combine(AppLog.DirectoryPath, "calibration.png");
            using FileStream stream = File.Create(path);
            encoder.Save(stream);
            AppLog.Write(Texts.CalibrationScreenshot(path));
        }
        catch (Exception exception)
        {
            AppLog.Write(Texts.CalibrationScreenshotFailed(exception.Message));
        }
    }
}
