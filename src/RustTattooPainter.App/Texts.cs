namespace RustTattooPainter.App;

public static class Texts
{
    public const string AppTitle = "Rust Tattoo Painter";
    public const string SaveDesign = "Save design";
    public const string LoadDesign = "Load design";

    public const string PreviewLabel = "PREVIEW";
    public const string PreviewPlaceholder = "Load an image to begin";

    public const string SectionImage = "1   IMAGE";
    public const string SectionPalette = "2   PALETTE";
    public const string SectionPlace = "3   PLACE";
    public const string SectionPaint = "4   PAINT";

    public const string LoadImage = "Load image...";
    public const string ModeLabel = "MODE";
    public const string ModeColour = "Colour (Palette Match)";
    public const string ModeLineArt = "Line art (Black Only)";
    public const string ModePhoto = "Photo (Dithered Greys)";

    public const string CalibratePalette = "Calibrate palette  ·  F6";
    public const string PaletteStatusInitial = "Palette not calibrated.";
    public const string PaletteReferenceStatus =
        "Palette not calibrated. Press F6 in the tattoo editor before painting.";

    public const string PlaceOnBody = "Place on body  ·  F7";
    public const string DryRun = "Dry run  ·  F9";

    public const string DetailLabel = "DETAIL (row spacing)";
    public const string InputSpeedLabel = "INPUT SPEED";
    public const string AdvancedSettings = "Advanced settings";
    public const string ThresholdLabel = "DARKNESS THRESHOLD (line art)";
    public const string DragStepLabel = "DRAG STEP";
    public const string DragStepCurves = "3 px (curves)";
    public const string DragStepBalanced = "6 px (balanced)";
    public const string DragStepFast = "12 px (fast)";

    public const string EstimatePlaceholder = "—";
    public const string EstimateDetailPlaceholder = "Place the tattoo (F7) for the time estimate.";
    public const string Pause = "Pause  ·  F10";
    public const string Resume = "Resume  ·  F5";
    public const string Paint = "Paint tattoo  ·  F8";

    public const string LogLabel = "LOG";

    public const string OverlayHint =
        "Drag: move    Wheel: resize    Right-drag: rotate    Enter: confirm    Esc: cancel";
    public const string OverlayTitle = "Rust Tattoo Painter placement";
    public const string StatusTitle = "Rust Tattoo Painter status";

    public const string ChooseImageDialogTitle = "Choose a design image";
    public const string ImageFilter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All files|*.*";
    public const string SaveDesignDialogTitle = "Save design";
    public const string LoadDesignDialogTitle = "Load design";
    public const string DesignFilter = "Rust Tattoo Painter design|*.rusttattoo.json|All files|*.*";
    public const string DesignDefaultFileName = "design.rusttattoo.json";
    public const string AlreadyRunning = "Rust Tattoo Painter is already running.";
    public const string ErrorTitle = "Rust Tattoo Painter error";

    public static string AppStarted(string logPath) =>
        $"Rust Tattoo Painter started. Log file: {logPath}";

    public static string ImageLoaded(string fileName, int width, int height) =>
        $"Loaded {fileName} ({width}x{height}).";

    public static string ImageLoadFailed(string message) =>
        "Could not load image: " + message;

    public static string PreviewFailed(string message) =>
        "Preview failed: " + message;

    public static string EstimateValue(string duration) => $"≈ {duration}";

    public static string EstimateDetail(int inputs, int strokes) =>
        $"{inputs:N0} inputs · {strokes:N0} strokes";

    public static string EstimateFailed(string message) =>
        "Estimate failed: " + message;

    public static string Duration(TimeSpan span)
    {
        if (span.TotalHours >= 1)
        {
            return $"{(int)span.TotalHours} h {span.Minutes} min";
        }
        if (span.TotalMinutes >= 1)
        {
            return $"{(int)span.TotalMinutes} min {span.Seconds} s";
        }
        return $"{span.Seconds} s";
    }

    public static string DetailValue(int pixels) => $"{pixels} px between rows";

    public static string ThresholdValue(double value) => value.ToString("0.00");

    public static string SpeedValue(int milliseconds) => $"{milliseconds} ms per event";

    public static string PaletteCalibratedStatus(int width, int height) =>
        $"Palette calibrated for {width}x{height}";

    public const string ForegroundEditorRequired =
        "Open the tattoo editor in Rust and make Rust the foreground window first";
    public const string WaitForOperation = "Wait for the current operation to finish";
    public const string LoadImageFirst = "Load an image first";
    public const string ForegroundEditor = "Make Rust foreground with the tattoo editor open";
    public const string ForegroundRequired = "Make Rust foreground first";
    public const string PlaceFirst = "Place the tattoo with F7 first";
    public const string LoadAndPlaceFirst = "Load an image and place it first";
    public const string CalibrateFirst = "Calibrate the palette with F6 first";
    public const string NothingToPaint = "Nothing to paint";
    public const string RustLostFocusPainting = "Rust lost focus, painting cancelled";
    public const string PaintingStartFailed = "Painting could not start. Is Rust in foreground?";
    public const string DryRunStartFailed = "Dry run could not start. Is Rust in foreground?";
    public const string PaintingAborted = "Painting aborted";
    public const string NothingPainting = "Nothing is painting";
    public const string NothingToResume = "Nothing to resume";
    public const string ResumeFailed = "Resume failed";
    public const string LoadAndPlaceBeforeSave = "Load an image and place it before saving a design";

    public static string CalibrationFailed(string message) =>
        "Calibration failed: " + message;

    public static string PaletteCalibratedLog(int width, int height) =>
        $"Palette calibrated for {width}x{height}.";

    public static string PlacementLog(int width, int height, int x, int y, double rotation) =>
        $"Placement: {width}x{height} at ({x}, {y}), rotation {rotation:0}°.";

    public static string PaintingStartsIn(int seconds) =>
        $"Painting starts in {seconds}. Do not move the mouse!";

    public static string PaintingLog(int strokes, int passes, int pace, int step) =>
        $"Painting {strokes:N0} strokes in {passes} ink passes at {pace} ms/event, {step} px step.";

    public static string DesignSaved(string path) => "Design saved: " + path;

    public static string DesignImageNotFound(string path) => "Design image not found: " + path;

    public static string DesignLoaded(string path) => "Design loaded: " + path;

    public static string DesignLoadFailed(string message) => "Could not load design: " + message;

    public static string UnhandledLog(Exception exception) => "UNHANDLED: " + exception;

    public const string PainterAborted = "Aborted.";
    public const string PainterTracing = "Dry run: tracing the design outline. Nothing is painted.";
    public const string PainterPainting = "Painting.";
    public const string PainterInkSelectFailed = "Paused: could not select the palette ink.";
    public const string PainterPaletteNotVisible = "Aborted: the tattoo palette is not visible.";
    public const string PainterDone = "Done. Click Save Changes in Rust yourself - the app never does.";
    public const string PainterDryRunFinished =
        "Dry run finished. If the path matches the design, press F8 to paint.";
    public const string PainterPausedHint =
        "Paused. F5 resumes from the current stroke, F10 again aborts.";
    public const string PainterPausedFocus = "Paused: Rust is not in the foreground.";
    public const string PainterPausedKeyboard = "Paused: keyboard input detected.";
    public const string PainterPausedPalette = "Paused: the tattoo palette is no longer visible.";
    public const string PainterPausedMouse = "Paused: the mouse was moved.";

    public static string PainterAbortedWith(string message) => "Aborted: " + message;

    public static string PainterDryRunFailed(string message) => "Dry run failed: " + message;

    public static string InkPass(int index, int total) => $"Ink pass {index} of {total}.";

    public static string PaletteCheckFailed(int matches) =>
        $"Palette check failed ({matches}/32 swatches visible).";

    public const string CalibrationTopLeftPrompt =
        "Calibration: click the TOP-LEFT colour swatch (first colour).";
    public const string CalibrationBottomRightPrompt =
        "Calibration: click the BOTTOM-RIGHT colour swatch (last colour).";
    public const string CalibrationForegroundRequired =
        "Rust must be the foreground window with the tattoo editor open.";
    public const string CalibrationWindowMoved =
        "The Rust window moved or lost focus during calibration.";
    public const string CalibrationLeftButtonStuck = "The left mouse button is stuck down.";
    public const string CalibrationLostFocus = "Rust lost focus during calibration.";
    public const string CalibrationCursorFailed = "Could not read the cursor position.";
    public const string CalibrationClickOutside = "The click was outside the Rust window.";

    public static string CalibrationLog(
        int clientWidth,
        int clientHeight,
        int firstX,
        int firstY,
        int lastX,
        int lastY,
        string layouts) =>
        $"Calibration: client {clientWidth}x{clientHeight}, first ({firstX},{firstY}) "
        + $"last ({lastX},{lastY}), {layouts}";

    public static string CalibrationSampled(string colors) => "Calibration sampled: " + colors;

    public static string PaletteNotRecognised(int mapped, int columns, int rows, string screenshotPath) =>
        $"Palette not recognised (best {mapped}/32 swatches, layout {columns}x{rows}). "
        + "Click the exact centres of the first and last swatch. "
        + "Screenshot: " + screenshotPath;

    public static string PaletteMatched(int mapped, int columns, int rows) =>
        $"Palette: {mapped}/32 swatches matched ({columns}x{rows} layout).";

    public static string CalibrationScreenshot(string path) => "Calibration screenshot: " + path;

    public static string CalibrationScreenshotFailed(string message) =>
        "Calibration screenshot failed: " + message;

    public const string SendInputFailed = "SendInput failed.";
    public const string CaptureSizePositive = "Capture size must be positive.";
    public const string GetDcFailed = "GetDC failed.";
    public const string CreateCompatibleDcFailed = "CreateCompatibleDC failed.";
    public const string CreateDibSectionFailed = "CreateDIBSection failed.";
    public const string BitBltFailed = "BitBlt failed.";
}
