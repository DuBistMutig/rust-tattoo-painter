using System.IO;
using System.Text;

namespace RustTattooPainter.App.Interop;

public readonly record struct GameWindowSnapshot(
    uint ProcessId,
    IntPtr Handle,
    int ClientX,
    int ClientY,
    int ClientWidth,
    int ClientHeight)
{
    public bool HasSameBounds(GameWindowSnapshot other)
    {
        return ClientX == other.ClientX
               && ClientY == other.ClientY
               && ClientWidth == other.ClientWidth
               && ClientHeight == other.ClientHeight;
    }
}

internal sealed class GameWindow
{
    public const string ProcessName = "RustClient.exe";

    private readonly Dictionary<uint, bool> _rustProcesses = new();

    public bool TryGetForeground(out GameWindowSnapshot snapshot)
    {
        snapshot = default;

        IntPtr handle = NativeMethods.GetForegroundWindow();
        if (handle == IntPtr.Zero)
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(handle, out uint processId);
        if (processId == 0 || !IsRustProcess(processId))
        {
            return false;
        }

        if (!NativeMethods.GetClientRect(handle, out NativeMethods.RECT clientRect))
        {
            return false;
        }

        NativeMethods.POINT origin = new() { X = 0, Y = 0 };
        if (!NativeMethods.ClientToScreen(handle, ref origin))
        {
            return false;
        }

        int width = clientRect.Right - clientRect.Left;
        int height = clientRect.Bottom - clientRect.Top;
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        snapshot = new GameWindowSnapshot(processId, handle, origin.X, origin.Y, width, height);
        return true;
    }

    public bool IsForegroundRust()
    {
        return TryGetForeground(out _);
    }

    public bool IsRustProcess(uint processId)
    {
        if (_rustProcesses.TryGetValue(processId, out bool cached))
        {
            return cached;
        }

        bool isRust = false;
        IntPtr process = NativeMethods.OpenProcess(
            NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION,
            false,
            processId);
        if (process != IntPtr.Zero)
        {
            try
            {
                StringBuilder name = new(1024);
                uint size = (uint)name.Capacity;
                if (NativeMethods.QueryFullProcessImageNameW(process, 0, name, ref size))
                {
                    isRust = string.Equals(
                        Path.GetFileName(name.ToString()),
                        ProcessName,
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            finally
            {
                NativeMethods.CloseHandle(process);
            }
        }

        _rustProcesses[processId] = isRust;
        return isRust;
    }

    public static void Activate(IntPtr handle)
    {
        if (handle != IntPtr.Zero)
        {
            NativeMethods.SetForegroundWindow(handle);
        }
    }
}
