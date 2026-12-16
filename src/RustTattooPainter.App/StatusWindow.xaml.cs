using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using RustTattooPainter.App.Interop;

namespace RustTattooPainter.App;

public partial class StatusWindow : Window
{
    public StatusWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyWindowStyles();
    }

    private void ApplyWindowStyles()
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        style |= NativeMethods.WS_EX_TOOLWINDOW
                 | NativeMethods.WS_EX_NOACTIVATE
                 | NativeMethods.WS_EX_TRANSPARENT;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
    }

    public void ShowMessage(string text, GameWindowSnapshot? snapshot)
    {
        ShowProgress(text, null, snapshot);
    }

    public void ShowProgress(string text, double? progress, GameWindowSnapshot? snapshot)
    {
        StatusText.Text = text;
        if (progress.HasValue)
        {
            StatusProgress.Visibility = Visibility.Visible;
            StatusProgress.Value = Math.Clamp(progress.Value, 0.0, 1.0);
        }
        else
        {
            StatusProgress.Visibility = Visibility.Collapsed;
        }

        if (!IsVisible)
        {
            Show();
        }
        UpdateLayout();
        Reposition(snapshot);
    }

    public void SetText(string text, GameWindowSnapshot? snapshot)
    {
        StatusText.Text = text;
        if (!IsVisible)
        {
            Show();
        }
        UpdateLayout();
        Reposition(snapshot);
    }

    public void SetProgress(double progress)
    {
        if (!IsVisible)
        {
            return;
        }
        StatusProgress.Visibility = Visibility.Visible;
        StatusProgress.Value = Math.Clamp(progress, 0.0, 1.0);
    }

    public void HideMessage()
    {
        Hide();
    }

    private void Reposition(GameWindowSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return;
        }

        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }
        if (!NativeMethods.GetWindowRect(handle, out NativeMethods.RECT rect))
        {
            return;
        }

        int width = rect.Right - rect.Left;
        int x;
        int y;

        IntPtr monitor = NativeMethods.MonitorFromWindow(
            snapshot.Value.Handle,
            NativeMethods.MONITOR_DEFAULTTONEAREST);
        NativeMethods.MONITORINFO monitorInfo = new()
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.MONITORINFO>(),
        };
        if (monitor != IntPtr.Zero && NativeMethods.GetMonitorInfoW(monitor, ref monitorInfo))
        {
            x = monitorInfo.rcMonitor.Left
                + (monitorInfo.rcMonitor.Right - monitorInfo.rcMonitor.Left - width) / 2;
            y = monitorInfo.rcMonitor.Top + 32;
        }
        else
        {
            x = snapshot.Value.ClientX + (snapshot.Value.ClientWidth - width) / 2;
            y = snapshot.Value.ClientY + 18;
        }

        NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HWND_TOPMOST,
            x,
            y,
            0,
            0,
            NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }
}
