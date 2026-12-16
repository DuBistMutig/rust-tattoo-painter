using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using RustTattooPainter.App.Interop;
using RustTattooPainter.App.Painting;
using RustTattooPainter.Core;

namespace RustTattooPainter.App;

public partial class MainWindow : Window
{
    private readonly Settings _settings = Settings.Load();
    private readonly GameWindow _game = new();
    private readonly PaletteCalibrator _calibrator;
    private readonly Painter _painter;
    private readonly DispatcherTimer _previewDebounce;
    private readonly DispatcherTimer _statusHideTimer;

    private Hotkeys? _hotkeys;
    private StatusWindow? _statusWindow;
    private ImageData? _image;
    private string? _imagePath;
    private Palette _palette;
    private Placement? _placement;
    private PaintPlan? _paintPlan;
    private bool _busy;
    private bool _initializing = true;
    private bool _closing;

    public MainWindow()
    {
        InitializeComponent();

        _calibrator = new PaletteCalibrator(_game);
        _painter = new Painter(_game);
        _palette = LoadPaletteFromSettings();

        _painter.Status += OnPainterStatus;
        _painter.Progress += OnPainterProgress;
        _painter.StateChanged += OnPainterStateChanged;

        _previewDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _previewDebounce.Tick += (_, _) =>
        {
            _previewDebounce.Stop();
            RefreshPreview();
        };

        _statusHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        _statusHideTimer.Tick += (_, _) =>
        {
            _statusHideTimer.Stop();
            HideStatus();
        };

        SourceInitialized += OnSourceInitialized;
        Closing += OnClosing;
        Loaded += OnLoaded;
    }

    private Palette LoadPaletteFromSettings()
    {
        if (_settings.Calibration is not null)
        {
            try
            {
                return Palette.CreateCalibrated(_settings.Calibration);
            }
            catch
            {
            }
        }
        return Palette.CreateReference();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        int darkTitleBar = 1;
        NativeMethods.DwmSetWindowAttribute(handle, 20, ref darkTitleBar, sizeof(int));
        int roundedCorners = 2;
        NativeMethods.DwmSetWindowAttribute(handle, 33, ref roundedCorners, sizeof(int));
        HwndSource? source = HwndSource.FromHwnd(handle);
        source?.AddHook(WndProc);
        _hotkeys = new Hotkeys(handle, OnHotkey);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_hotkeys is not null && _hotkeys.HandleMessage(msg, wParam))
        {
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ModeComboBox.SelectedIndex = (int)_settings.Mode;
        DetailSlider.Value = Math.Clamp(_settings.RowSpacing, 1, 4);
        ThresholdSlider.Value = Math.Clamp(_settings.LineArtThreshold, 0.30, 0.85);
        SpeedSlider.Value = Math.Clamp(_settings.PaceMilliseconds, 1, 50);
        DragStepComboBox.SelectedIndex = _settings.DragStepPixels switch
        {
            6 => 1,
            12 => 2,
            _ => 0,
        };
        _initializing = false;

        UpdateOptionLabels();
        UpdatePaletteStatus();
        UpdateButtons();
        Log(Texts.AppStarted(AppLog.FilePath));

        if (!string.IsNullOrEmpty(_settings.LastImagePath) && File.Exists(_settings.LastImagePath))
        {
            LoadImage(_settings.LastImagePath);
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (MaximizeGlyph is null || RestoreGlyph is null)
        {
            return;
        }
        bool maximized = WindowState == WindowState.Maximized;
        MaximizeGlyph.Visibility = maximized ? Visibility.Collapsed : Visibility.Visible;
        RestoreGlyph.Visibility = maximized ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _closing = true;
        _statusHideTimer.Stop();
        _painter.Abort();
        _hotkeys?.Dispose();
        _statusWindow?.Close();
        _settings.Save();

        Application.Current.Shutdown();
    }

    private void OnLoadImageClick(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            Title = Texts.ChooseImageDialogTitle,
            Filter = Texts.ImageFilter,
        };
        if (dialog.ShowDialog(this) == true)
        {
            LoadImage(dialog.FileName);
        }
    }

    private void LoadImage(string path)
    {
        try
        {
            using FileStream stream = File.OpenRead(path);
            BitmapDecoder decoder = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);
            BitmapSource frame = decoder.Frames[0];
            BitmapSource bgra = frame.Format == PixelFormats.Bgra32
                ? frame
                : new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);

            int width = bgra.PixelWidth;
            int height = bgra.PixelHeight;
            byte[] pixels = new byte[width * height * 4];
            bgra.CopyPixels(pixels, width * 4, 0);

            _image = new ImageData(width, height, pixels);
            _imagePath = path;
            _settings.LastImagePath = path;
            _settings.Save();

            _placement = null;
            _paintPlan = null;
            PreviewPlaceholder.Visibility = Visibility.Collapsed;
            Log(Texts.ImageLoaded(Path.GetFileName(path), width, height));
            RefreshPreview();
        }
        catch (Exception exception)
        {
            Log(Texts.ImageLoadFailed(exception.Message));
        }
    }

    private PipelineOptions BuildOptions()
    {
        return new PipelineOptions
        {
            Mode = (PaintMode)Math.Clamp(ModeComboBox.SelectedIndex, 0, 2),
            RowSpacing = (int)Math.Round(DetailSlider.Value),
            LineArtThreshold = ThresholdSlider.Value,
            WhiteCutoff = _settings.WhiteCutoff,
            UseAlpha = true,
        };
    }

    private void RefreshPreview()
    {
        if (_image is null)
        {
            PreviewImage.Source = null;
            return;
        }

        try
        {
            PipelineOptions options = BuildOptions();
            double scale = Math.Min(1.0, 1400.0 / Math.Max(_image.Width, _image.Height));
            int width = Math.Max(1, (int)Math.Round(_image.Width * scale));
            int height = Math.Max(1, (int)Math.Round(_image.Height * scale));
            CellPlan previewPlan = ImagePipeline.Build(_image, width, height, options, _palette);
            PreviewImage.Source = PreviewRenderer.CreateBitmap(previewPlan);
            RenderOptions.SetBitmapScalingMode(PreviewImage, BitmapScalingMode.NearestNeighbor);
        }
        catch (Exception exception)
        {
            Log(Texts.PreviewFailed(exception.Message));
        }

        UpdateEstimate();
    }

    private void UpdateEstimate()
    {
        if (_image is null || _placement is null)
        {
            _paintPlan = null;
            EstimateText.Text = Texts.EstimatePlaceholder;
            EstimateDetailText.Text = Texts.EstimateDetailPlaceholder;
            return;
        }

        try
        {
            CellPlan cells = ImagePipeline.Build(
                _image,
                _placement.Width,
                _placement.Height,
                BuildOptions(),
                _palette);
            _paintPlan = StrokePlanner.Build(
                cells,
                _palette,
                _placement.ToPaintRect(),
                _placement.RotationDegrees,
                SelectedDragStep());
            TimeSpan estimate = _paintPlan.Estimate((int)Math.Round(SpeedSlider.Value));
            EstimateText.Text = Texts.EstimateValue(Texts.Duration(estimate));
            EstimateDetailText.Text = Texts.EstimateDetail(_paintPlan.EventCount, _paintPlan.Strokes.Count);
        }
        catch (Exception exception)
        {
            _paintPlan = null;
            EstimateText.Text = Texts.EstimatePlaceholder;
            EstimateDetailText.Text = Texts.EstimateFailed(exception.Message);
        }
    }

    private void OnModeChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyOptionChange();
    }

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        ApplyOptionChange();
    }

    private void ApplyOptionChange()
    {
        if (_initializing)
        {
            return;
        }

        UpdateOptionLabels();
        _settings.Mode = (PaintMode)Math.Clamp(ModeComboBox.SelectedIndex, 0, 2);
        _settings.RowSpacing = (int)Math.Round(DetailSlider.Value);
        _settings.LineArtThreshold = ThresholdSlider.Value;
        _settings.PaceMilliseconds = (int)Math.Round(SpeedSlider.Value);
        _settings.Save();

        _previewDebounce.Stop();
        _previewDebounce.Start();
        UpdateEstimate();
    }

    private void UpdateOptionLabels()
    {
        DetailValueText.Text = Texts.DetailValue((int)Math.Round(DetailSlider.Value));
        ThresholdValueText.Text = Texts.ThresholdValue(ThresholdSlider.Value);
        SpeedValueText.Text = Texts.SpeedValue((int)Math.Round(SpeedSlider.Value));
        ThresholdSlider.IsEnabled = ModeComboBox.SelectedIndex == (int)PaintMode.LineArt;
    }

    private void UpdatePaletteStatus()
    {
        if (_palette.IsCalibrated && _palette.Calibration is not null)
        {
            PaletteStatusText.Text = Texts.PaletteCalibratedStatus(
                _palette.Calibration.ClientWidth, _palette.Calibration.ClientHeight);
        }
        else
        {
            PaletteStatusText.Text = Texts.PaletteReferenceStatus;
        }
    }

    private void UpdateButtons()
    {
        bool painting = _painter.State == PainterState.Running || _painter.State == PainterState.Paused;
        CalibrateButton.IsEnabled = !_busy && !painting;
        PlaceButton.IsEnabled = !_busy && !painting;
        DryRunButton.IsEnabled = !_busy && !painting;
        PaintButton.IsEnabled = !_busy && !painting;
        PauseButton.IsEnabled = _painter.State == PainterState.Running || _painter.State == PainterState.Paused;
        ResumeButton.IsEnabled = _painter.State == PainterState.Paused;
    }

    private void OnHotkey(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.Calibrate:
                _ = RunCalibrationAsync();
                break;
            case HotkeyAction.Place:
                PlaceTattoo();
                break;
            case HotkeyAction.Paint:
                Paint();
                break;
            case HotkeyAction.DryRun:
                DryRun();
                break;
            case HotkeyAction.Pause:
                PauseOrAbort();
                break;
            case HotkeyAction.Resume:
                ResumePainting();
                break;
        }
    }

    private void OnCalibrateClick(object sender, RoutedEventArgs e)
    {
        _ = RunCalibrationAsync();
    }

    private async Task RunCalibrationAsync()
    {
        if (_busy || _painter.IsBusy)
        {
            return;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            Log(Texts.ForegroundEditorRequired);
            return;
        }

        _busy = true;
        UpdateButtons();
        try
        {
            ShowStatusMessage(Texts.CalibrationTopLeftPrompt, snapshot);
            Palette? result = await _calibrator.RunAsync(message => ShowStatusMessage(message, snapshot));
            if (result is not null)
            {
                _palette = result;
                _settings.Calibration = result.Calibration!.Clone();
                _settings.Save();
                UpdatePaletteStatus();
                RefreshPreview();
                Log(Texts.PaletteCalibratedLog(result.Calibration!.ClientWidth, result.Calibration!.ClientHeight));
            }
        }
        catch (Exception exception)
        {
            Log(Texts.CalibrationFailed(exception.Message));
        }
        finally
        {
            _busy = false;
            HideStatus();
            UpdateButtons();
        }
    }

    private void OnPlaceClick(object sender, RoutedEventArgs e)
    {
        PlaceTattoo();
    }

    private void PlaceTattoo()
    {
        if (_busy || _painter.IsBusy)
        {
            Log(Texts.WaitForOperation);
            return;
        }
        if (_image is null)
        {
            Log(Texts.LoadImageFirst);
            return;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            Log(Texts.ForegroundEditor);
            return;
        }

        Placement initial = _placement?.Clone() ?? CreateDefaultPlacement(snapshot, _image);
        CellPlan previewPlan = ImagePipeline.Build(
            _image,
            initial.Width,
            initial.Height,
            BuildOptions(),
            _palette);
        PlacementOverlay overlay = new(snapshot, initial, PreviewRenderer.CreateBitmap(previewPlan));

        _busy = true;
        UpdateButtons();
        try
        {
            bool? confirmed = overlay.ShowDialog();
            if (confirmed == true && overlay.Result is not null)
            {
                _placement = overlay.Result;
                Log(Texts.PlacementLog(
                _placement.Width, _placement.Height, _placement.X, _placement.Y, _placement.RotationDegrees));
                UpdateEstimate();
            }
        }
        finally
        {
            _busy = false;
            UpdateButtons();
        }

        GameWindow.Activate(snapshot.Handle);
    }

    private static Placement CreateDefaultPlacement(GameWindowSnapshot client, ImageData image)
    {
        int height = (int)Math.Round(client.ClientHeight * 0.55);
        double aspect = image.Width / (double)image.Height;
        int width = (int)Math.Round(height * aspect);
        if (width > client.ClientWidth * 0.8)
        {
            width = (int)Math.Round(client.ClientWidth * 0.8);
            height = (int)Math.Round(width / aspect);
        }
        width = Math.Max(16, width);
        height = Math.Max(16, height);

        return new Placement
        {
            Width = width,
            Height = height,
            X = client.ClientX + (client.ClientWidth - width) / 2,
            Y = client.ClientY + (client.ClientHeight - height) / 2,
        };
    }

    private void OnDryRunClick(object sender, RoutedEventArgs e)
    {
        DryRun();
    }

    private void DryRun()
    {
        if (_busy || _painter.IsBusy)
        {
            Log(Texts.WaitForOperation);
            return;
        }
        if (_placement is null)
        {
            Log(Texts.PlaceFirst);
            return;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            Log(Texts.ForegroundRequired);
            return;
        }

        ShowStatusMessage(Texts.PainterTracing, snapshot);
        if (!_painter.TraceOutline(_placement.ToPaintRect(), (int)Math.Round(SpeedSlider.Value)))
        {
            Log(Texts.DryRunStartFailed);
        }
    }

    private void OnPaintClick(object sender, RoutedEventArgs e)
    {
        Paint();
    }

    private async void Paint()
    {
        if (_busy || _painter.IsBusy)
        {
            return;
        }
        if (_image is null || _placement is null)
        {
            Log(Texts.LoadAndPlaceFirst);
            return;
        }
        if (!_palette.IsCalibrated)
        {
            Log(Texts.CalibrateFirst);
            return;
        }
        if (!_game.TryGetForeground(out GameWindowSnapshot snapshot))
        {
            Log(Texts.ForegroundEditor);
            return;
        }

        UpdateEstimate();
        if (_paintPlan is null || _paintPlan.Strokes.Count == 0)
        {
            Log(Texts.NothingToPaint);
            return;
        }

        int pace = (int)Math.Round(SpeedSlider.Value);
        int dragStep = SelectedDragStep();

        _busy = true;
        UpdateButtons();
        try
        {
            for (int seconds = 3; seconds >= 1; seconds--)
            {
                ShowStatusMessage(Texts.PaintingStartsIn(seconds), snapshot);
                await Task.Delay(1000);
            }

            if (!_game.TryGetForeground(out GameWindowSnapshot current)
                || !current.HasSameBounds(snapshot))
            {
                Log(Texts.RustLostFocusPainting);
                return;
            }

            Log(Texts.PaintingLog(_paintPlan.Strokes.Count, _paintPlan.Passes.Count, pace, dragStep));
            if (!_painter.Start(_paintPlan, _palette, pace, dragStep))
            {
                Log(Texts.PaintingStartFailed);
            }
        }
        finally
        {
            _busy = false;
            UpdateButtons();
            if (_painter.State is PainterState.Idle or PainterState.Aborted)
            {
                HideStatus();
            }
        }
    }

    private void OnPauseClick(object sender, RoutedEventArgs e)
    {
        PauseOrAbort();
    }

    private void PauseOrAbort()
    {
        if (_painter.State == PainterState.Running)
        {
            _painter.Pause();
        }
        else if (_painter.State == PainterState.Paused)
        {
            _painter.Abort();
            Log(Texts.PaintingAborted);
        }
        else
        {
            Log(Texts.NothingPainting);
        }
    }

    private void OnResumeClick(object sender, RoutedEventArgs e)
    {
        ResumePainting();
    }

    private void ResumePainting()
    {
        if (_painter.State != PainterState.Paused)
        {
            Log(Texts.NothingToResume);
            return;
        }
        if (!_game.TryGetForeground(out _))
        {
            Log(Texts.ForegroundRequired);
            return;
        }
        if (!_painter.Resume())
        {
            Log(Texts.ResumeFailed);
        }
    }

    private void OnPainterStatus(string message)
    {
        if (_closing)
        {
            return;
        }
        Dispatcher.BeginInvoke(() =>
        {
            Log(message);
            _statusWindow ??= new StatusWindow();
            GameWindowSnapshot? snapshot = _game.TryGetForeground(out GameWindowSnapshot current)
                ? current
                : null;
            _statusWindow.SetText(message, snapshot);
        });
    }

    private void OnPainterProgress(double progress)
    {
        if (_closing)
        {
            return;
        }
        Dispatcher.BeginInvoke(() => _statusWindow?.SetProgress(progress));
    }

    private void OnPainterStateChanged(PainterState state)
    {
        if (_closing)
        {
            return;
        }
        Dispatcher.BeginInvoke(() =>
        {
            if (state is PainterState.Done or PainterState.Aborted)
            {
                _statusHideTimer.Stop();
                _statusHideTimer.Start();
            }
            else
            {
                _statusHideTimer.Stop();
            }
            UpdateButtons();
        });
    }

    private void ShowStatusMessage(string text, GameWindowSnapshot snapshot)
    {
        _statusWindow ??= new StatusWindow();
        _statusWindow.ShowMessage(text, snapshot);
    }

    private void HideStatus()
    {
        _statusHideTimer.Stop();
        _statusWindow?.HideMessage();
    }

    private int SelectedDragStep()
    {
        return DragStepComboBox.SelectedIndex switch
        {
            1 => 6,
            2 => 12,
            _ => 3,
        };
    }

    private void OnDragStepChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing)
        {
            return;
        }
        _settings.DragStepPixels = SelectedDragStep();
        _settings.Save();
        UpdateEstimate();
    }

    private void OnSaveDesignClick(object sender, RoutedEventArgs e)
    {
        if (_imagePath is null || _placement is null)
        {
            Log(Texts.LoadAndPlaceBeforeSave);
            return;
        }

        SaveFileDialog dialog = new()
        {
            Title = Texts.SaveDesignDialogTitle,
            Filter = Texts.DesignFilter,
            FileName = Texts.DesignDefaultFileName,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        Design design = new()
        {
            ImagePath = _imagePath,
            Mode = (PaintMode)Math.Clamp(ModeComboBox.SelectedIndex, 0, 2),
            RowSpacing = (int)Math.Round(DetailSlider.Value),
            LineArtThreshold = ThresholdSlider.Value,
            WhiteCutoff = _settings.WhiteCutoff,
            PlacementX = _placement.X,
            PlacementY = _placement.Y,
            PlacementWidth = _placement.Width,
            PlacementHeight = _placement.Height,
            RotationDegrees = _placement.RotationDegrees,
        };
        design.Save(dialog.FileName);
        Log(Texts.DesignSaved(dialog.FileName));
    }

    private void OnLoadDesignClick(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            Title = Texts.LoadDesignDialogTitle,
            Filter = Texts.DesignFilter,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            Design design = Design.Load(dialog.FileName);
            if (string.IsNullOrEmpty(design.ImagePath) || !File.Exists(design.ImagePath))
            {
                Log(Texts.DesignImageNotFound(design.ImagePath ?? string.Empty));
                return;
            }

            LoadImage(design.ImagePath);
            ModeComboBox.SelectedIndex = (int)design.Mode;
            DetailSlider.Value = Math.Clamp(design.RowSpacing, 1, 4);
            ThresholdSlider.Value = Math.Clamp(design.LineArtThreshold, 0.30, 0.85);
            _placement = new Placement
            {
                X = design.PlacementX,
                Y = design.PlacementY,
                Width = design.PlacementWidth,
                Height = design.PlacementHeight,
                RotationDegrees = design.RotationDegrees,
            };
            UpdateEstimate();
            Log(Texts.DesignLoaded(dialog.FileName));
        }
        catch (Exception exception)
        {
            Log(Texts.DesignLoadFailed(exception.Message));
        }
    }

    private void Log(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => Log(message));
            return;
        }
        AppLog.Write(message);
        LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogBox.ScrollToEnd();
    }
}
