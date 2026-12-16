using System.Diagnostics;
using RustTattooPainter.App.Interop;
using RustTattooPainter.Core;

namespace RustTattooPainter.App.Painting;

internal enum PainterState
{
    Idle,
    Running,
    Paused,
    Done,
    Aborted,
}

internal sealed class Painter
{
    private readonly GameWindow _game;
    private readonly Stopwatch _clock = new();

    private PaintPlan? _plan;
    private Palette? _palette;
    private int _paceMilliseconds = 32;
    private int _stepPixels = 3;
    private GameWindowSnapshot _startSnapshot;
    private PaintRect _traceRect;

    private int _passIndex;
    private int _strokeIndex;
    private int _eventsSent;
    private int _eventCounter;
    private int _lastExpectedX;
    private int _lastExpectedY;
    private bool _hasExpected;
    private long _nextEventAt;

    private Thread? _thread;
    private volatile bool _pauseRequested;
    private volatile bool _abortRequested;

    public Painter(GameWindow game)
    {
        _game = game;
    }

    public event Action<string>? Status;
    public event Action<double>? Progress;
    public event Action<PainterState>? StateChanged;

    public PainterState State { get; private set; } = PainterState.Idle;
    public bool IsBusy => State == PainterState.Running || State == PainterState.Paused;

    public bool Start(PaintPlan plan, Palette palette, int paceMilliseconds, int stepPixels)
    {
        if (IsBusy)
        {
            return false;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            return false;
        }

        _plan = plan;
        _palette = palette;
        _paceMilliseconds = paceMilliseconds;
        _stepPixels = stepPixels;
        _startSnapshot = snapshot;
        _passIndex = 0;
        _strokeIndex = 0;
        _eventsSent = 0;
        _eventCounter = 0;
        _hasExpected = false;
        _clock.Restart();
        _nextEventAt = 0;

        Launch();
        return true;
    }

    public bool Resume()
    {
        if (State != PainterState.Paused || _plan is null || _palette is null)
        {
            return false;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            return false;
        }

        _startSnapshot = snapshot;
        _hasExpected = false;
        _eventCounter = 0;
        _clock.Restart();
        _nextEventAt = 0;

        Launch();
        return true;
    }

    public void Pause()
    {
        if (State == PainterState.Running)
        {
            _pauseRequested = true;
        }
    }

    public void Abort()
    {
        _abortRequested = true;
        if (State == PainterState.Paused)
        {
            SetState(PainterState.Aborted, Texts.PainterAborted);
        }
    }

    public bool TraceOutline(PaintRect rect, int paceMilliseconds)
    {
        if (IsBusy)
        {
            return false;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            return false;
        }

        _plan = null;
        _paceMilliseconds = paceMilliseconds;
        _startSnapshot = snapshot;
        _traceRect = rect;
        _eventCounter = 0;
        _hasExpected = false;
        _clock.Restart();
        _nextEventAt = 0;

        _pauseRequested = false;
        _abortRequested = false;
        SetState(PainterState.Running, Texts.PainterTracing);
        _thread = new Thread(TraceThread) { IsBackground = true, Name = "TattooPainterTrace" };
        _thread.Start();
        return true;
    }

    private void Launch()
    {
        _pauseRequested = false;
        _abortRequested = false;
        SetState(PainterState.Running, Texts.PainterPainting);
        _thread = new Thread(Run) { IsBackground = true, Name = "TattooPainterPaint" };
        _thread.Start();
    }

    private void Run()
    {
        NativeMethods.timeBeginPeriod(1);
        try
        {
            PaintPlan plan = _plan!;
            for (int passIdx = _passIndex; passIdx < plan.Passes.Count; passIdx++)
            {
                PaintPass pass = plan.Passes[passIdx];
                if (!SelectInk(pass.InkIndex))
                {
                    SetState(PainterState.Paused, Texts.PainterInkSelectFailed);
                    return;
                }
                if (!VerifyPaletteVisible())
                {
                    SetState(PainterState.Aborted, Texts.PainterPaletteNotVisible);
                    return;
                }

                int startStroke = passIdx == _passIndex ? _strokeIndex : 0;
                for (int strokeIdx = startStroke; strokeIdx < pass.StrokeCount; strokeIdx++)
                {
                    _passIndex = passIdx;
                    _strokeIndex = strokeIdx;
                    PaintStroke stroke = plan.Strokes[pass.FirstStroke + strokeIdx];
                    PaintStrokeInternal(stroke);
                    _strokeIndex = strokeIdx + 1;
                    Progress?.Invoke(plan.EventCount == 0
                        ? 1.0
                        : Math.Clamp((double)_eventsSent / plan.EventCount, 0.0, 1.0));
                }

                _strokeIndex = 0;
                _passIndex = passIdx + 1;
            }

            SetState(PainterState.Done, Texts.PainterDone);
        }
        catch (PainterStopException)
        {
        }
        catch (Exception exception)
        {
            SetState(PainterState.Aborted, Texts.PainterAbortedWith(exception.Message));
        }
        finally
        {
            NativeMethods.timeEndPeriod(1);
        }
    }

    private void TraceThread()
    {
        NativeMethods.timeBeginPeriod(1);
        try
        {
            int left = _traceRect.X;
            int top = _traceRect.Y;
            int right = _traceRect.X + _traceRect.Width - 1;
            int bottom = _traceRect.Y + _traceRect.Height - 1;
            (int X, int Y)[] points =
            {
                (left, top),
                (right, top),
                (right, bottom),
                (left, bottom),
                ((left + right) / 2, (top + bottom) / 2),
            };

            foreach ((int x, int y) in points)
            {
                SendMove(x, y);
                Thread.Sleep(250);
            }

            SetState(PainterState.Done, Texts.PainterDryRunFinished);
        }
        catch (PainterStopException)
        {
        }
        catch (Exception exception)
        {
            SetState(PainterState.Aborted, Texts.PainterDryRunFailed(exception.Message));
        }
        finally
        {
            NativeMethods.timeEndPeriod(1);
        }
    }

    private bool SelectInk(int inkIndex)
    {
        PaletteCalibrationData? calibration = _palette?.Calibration;
        if (calibration is null || inkIndex < 0 || inkIndex >= Palette.Count)
        {
            return false;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            return false;
        }

        int x = snapshot.ClientX + calibration.OffsetX[inkIndex];
        int y = snapshot.ClientY + calibration.OffsetY[inkIndex];
        Status?.Invoke(Texts.InkPass(inkIndex + 1, Palette.Count));
        SendMove(x, y);
        SendDown();
        SendUp();
        return true;
    }

    private bool VerifyPaletteVisible()
    {
        PaletteCalibrationData? calibration = _palette?.Calibration;
        if (calibration is null)
        {
            return false;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            return false;
        }

        try
        {
            ImageData screen = ScreenCapture.Capture(
                snapshot.ClientX,
                snapshot.ClientY,
                snapshot.ClientWidth,
                snapshot.ClientHeight);

            int radius = Math.Max(2, Math.Min(calibration.SwatchWidth, calibration.SwatchHeight) / 4);
            int matches = 0;
            for (int i = 0; i < Palette.Count; i++)
            {
                Rgb sampled = ImageSampling.SampleAverage(
                    screen,
                    calibration.OffsetX[i],
                    calibration.OffsetY[i],
                    radius);
                if (ColorMath.DeltaE76(ColorMath.ToLab(sampled), _palette!.Inks[i].Lab) <= 30.0)
                {
                    matches++;
                }
            }

            if (matches < 28)
            {
                Status?.Invoke(Texts.PaletteCheckFailed(matches));
                return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool VerifyPaletteQuick()
    {
        PaletteCalibrationData? calibration = _palette?.Calibration;
        if (calibration is null)
        {
            return false;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            return false;
        }

        int[] probes = { 0, 7, 15, 24 };
        int matches = 0;
        foreach (int index in probes)
        {
            try
            {
                Rgb sampled = ScreenCapture.SampleAverage(
                    snapshot.ClientX + calibration.OffsetX[index],
                    snapshot.ClientY + calibration.OffsetY[index],
                    4);
                if (ColorMath.DeltaE76(ColorMath.ToLab(sampled), _palette!.Inks[index].Lab) <= 30.0)
                {
                    matches++;
                }
            }
            catch
            {
                return false;
            }
        }
        return matches >= 3;
    }

    private void PaintStrokeInternal(PaintStroke stroke)
    {
        SendMove(stroke.Start.X, stroke.Start.Y);
        SendDown();

        double dx = stroke.End.X - stroke.Start.X;
        double dy = stroke.End.Y - stroke.Start.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        int steps = length < 0.5
            ? 1
            : Math.Max(1, (int)Math.Ceiling(length / _stepPixels));

        for (int i = 1; i <= steps; i++)
        {
            int x = (int)Math.Round(stroke.Start.X + dx * i / steps);
            int y = (int)Math.Round(stroke.Start.Y + dy * i / steps);
            SendMove(x, y);
        }

        SendUp();
    }

    private void SendMove(int x, int y)
    {
        Guard();
        NativeInput.MoveTo(x, y);
        _eventsSent++;
        _lastExpectedX = x;
        _lastExpectedY = y;
        _hasExpected = true;
        WaitForNextEvent();
    }

    private void SendDown()
    {
        Guard();
        NativeInput.LeftDown();
        _eventsSent++;
        WaitForNextEvent();
    }

    private void SendUp()
    {
        Guard();
        NativeInput.LeftUp();
        _eventsSent++;
        WaitForNextEvent();
    }

    private void WaitForNextEvent()
    {
        while (_clock.ElapsedMilliseconds < _nextEventAt)
        {
            Thread.Sleep(1);
        }
        _nextEventAt = Math.Max(_clock.ElapsedMilliseconds, _nextEventAt) + _paceMilliseconds;
    }

    private void Guard()
    {
        if (_abortRequested)
        {
            SetState(PainterState.Aborted, Texts.PainterAborted);
            throw new PainterStopException();
        }
        if (_pauseRequested)
        {
            SetState(PainterState.Paused, Texts.PainterPausedHint);
            throw new PainterStopException();
        }

        _eventCounter++;

        if (_eventCounter % 10 == 0)
        {
            if (!_game.TryGetForeground(out GameWindowSnapshot current)
                || !current.HasSameBounds(_startSnapshot))
            {
                SetState(PainterState.Paused, Texts.PainterPausedFocus);
                throw new PainterStopException();
            }
        }

        if (_eventCounter % 5 == 0 && NativeInput.AnyPhysicalKeyDown())
        {
            SetState(PainterState.Paused, Texts.PainterPausedKeyboard);
            throw new PainterStopException();
        }

        if (_eventCounter % 200 == 0 && !VerifyPaletteQuick())
        {
            SetState(PainterState.Paused, Texts.PainterPausedPalette);
            throw new PainterStopException();
        }

        if (_hasExpected && NativeInput.TryGetCursor(out int cursorX, out int cursorY))
        {
            if (Math.Abs(cursorX - _lastExpectedX) > 3 || Math.Abs(cursorY - _lastExpectedY) > 3)
            {
                SetState(PainterState.Paused, Texts.PainterPausedMouse);
                throw new PainterStopException();
            }
        }
    }

    private void SetState(PainterState state, string message)
    {
        State = state;
        Status?.Invoke(message);
        StateChanged?.Invoke(state);
    }

    private sealed class PainterStopException : Exception
    {
    }
}
