using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RustTattooPainter.App.Interop;

namespace RustTattooPainter.App;

public partial class PlacementOverlay : Window
{
    private enum DragMode
    {
        None,
        Move,
        Rotate,
    }

    private readonly GameWindowSnapshot _client;
    private readonly Placement _placement;
    private DragMode _mode;
    private int _dragStartX;
    private int _dragStartY;
    private Placement? _startPlacement;
    private double _startAngle;
    private double _startRotation;
    private double _scale = 1.0;

    public Placement? Result { get; private set; }

    public PlacementOverlay(GameWindowSnapshot client, Placement placement, BitmapSource preview)
    {
        InitializeComponent();
        _client = client;
        _placement = placement.Clone();
        DesignImage.Source = preview;
        RenderOptions.SetBitmapScalingMode(DesignImage, BitmapScalingMode.NearestNeighbor);

        SourceInitialized += (_, _) => ApplyWindowStyles();
        Loaded += OnLoaded;
        KeyDown += OnKeyDown;
        DesignBorder.MouseLeftButtonDown += OnLeftButtonDown;
        DesignBorder.MouseRightButtonDown += OnRightButtonDown;
        DesignBorder.MouseMove += OnMouseMove;
        DesignBorder.MouseLeftButtonUp += OnMouseButtonUp;
        DesignBorder.MouseRightButtonUp += OnMouseButtonUp;
        DesignBorder.MouseWheel += OnMouseWheel;
        DesignBorder.LostMouseCapture += (_, _) => _mode = DragMode.None;
    }

    private void ApplyWindowStyles()
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        style |= NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HWND_TOPMOST,
            _client.ClientX,
            _client.ClientY,
            _client.ClientWidth,
            _client.ClientHeight,
            NativeMethods.SWP_SHOWWINDOW);
        _scale = Math.Max(1.0, NativeMethods.GetDpiForWindow(handle) / 96.0);

        ApplyPlacement();
        UpdateLayout();
        Canvas.SetLeft(HintBorder, Math.Max(12, (ActualWidth - HintBorder.ActualWidth) / 2));
        Canvas.SetTop(HintBorder, 14);
        Activate();
        Focus();
    }

    private void ApplyPlacement()
    {
        Canvas.SetLeft(DesignBorder, (_placement.X - _client.ClientX) / _scale);
        Canvas.SetTop(DesignBorder, (_placement.Y - _client.ClientY) / _scale);
        DesignBorder.Width = _placement.Width / _scale;
        DesignBorder.Height = _placement.Height / _scale;
        DesignBorder.RenderTransformOrigin = new Point(0.5, 0.5);
        DesignBorder.RenderTransform = new RotateTransform(_placement.RotationDegrees);
    }

    private void OnLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _mode = DragMode.Move;
        NativeInput.TryGetCursor(out _dragStartX, out _dragStartY);
        _startPlacement = _placement.Clone();
        DesignBorder.CaptureMouse();
        e.Handled = true;
    }

    private void OnRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        _mode = DragMode.Rotate;
        if (NativeInput.TryGetCursor(out int x, out int y))
        {
            _startAngle = AngleTo(x, y);
        }
        _startRotation = _placement.RotationDegrees;
        _startPlacement = _placement.Clone();
        DesignBorder.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_mode == DragMode.None || _startPlacement is null)
        {
            return;
        }
        if (!NativeInput.TryGetCursor(out int x, out int y))
        {
            return;
        }

        if (_mode == DragMode.Move)
        {
            _placement.X = _startPlacement.X + (x - _dragStartX);
            _placement.Y = _startPlacement.Y + (y - _dragStartY);
        }
        else
        {
            double angle = AngleTo(x, y);
            _placement.RotationDegrees = _startRotation + (angle - _startAngle);
        }
        ApplyPlacement();
    }

    private void OnMouseButtonUp(object sender, MouseButtonEventArgs e)
    {
        _mode = DragMode.None;
        DesignBorder.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        double factor = Math.Pow(1.1, e.Delta / 120.0);
        int newWidth = (int)Math.Round(_placement.Width * factor);
        int newHeight = (int)Math.Round(_placement.Height * factor);
        newWidth = Math.Clamp(newWidth, 16, _client.ClientWidth * 3);
        newHeight = Math.Clamp(newHeight, 16, _client.ClientHeight * 3);

        int centerX = _placement.CenterX;
        int centerY = _placement.CenterY;
        _placement.Width = newWidth;
        _placement.Height = newHeight;
        _placement.X = centerX - newWidth / 2;
        _placement.Y = centerY - newHeight / 2;

        ApplyPlacement();
        e.Handled = true;
    }

    private double AngleTo(int x, int y)
    {
        return Math.Atan2(y - _placement.CenterY, x - _placement.CenterX) * 180.0 / Math.PI;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Result = _placement.Clone();
            DialogResult = true;
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Result = null;
            DialogResult = false;
            e.Handled = true;
        }
    }
}
