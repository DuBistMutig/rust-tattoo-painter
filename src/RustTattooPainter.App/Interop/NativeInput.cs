using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RustTattooPainter.App.Interop;

internal static class NativeInput
{
    private static readonly object Sync = new();

    public static void MoveTo(int x, int y)
    {
        int left = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
        int top = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
        int width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
        int height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);

        int normalizedX = (int)Math.Round(65535.0 * (x - left) / Math.Max(1, width - 1));
        int normalizedY = (int)Math.Round(65535.0 * (y - top) / Math.Max(1, height - 1));

        Send(new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_MOUSE,
            mi = new NativeMethods.MOUSEINPUT
            {
                dx = normalizedX,
                dy = normalizedY,
                dwFlags = NativeMethods.MOUSEEVENTF_MOVE
                          | NativeMethods.MOUSEEVENTF_ABSOLUTE
                          | NativeMethods.MOUSEEVENTF_VIRTUALDESK,
            },
        });
    }

    public static void LeftDown()
    {
        Send(new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_MOUSE,
            mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN },
        });
    }

    public static void LeftUp()
    {
        Send(new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_MOUSE,
            mi = new NativeMethods.MOUSEINPUT { dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP },
        });
    }

    public static bool TryGetCursor(out int x, out int y)
    {
        if (NativeMethods.GetCursorPos(out NativeMethods.POINT point))
        {
            x = point.X;
            y = point.Y;
            return true;
        }
        x = 0;
        y = 0;
        return false;
    }

    public static bool AnyPhysicalKeyDown()
    {
        int[] keys =
        {
            NativeMethods.VK_W,
            NativeMethods.VK_A,
            NativeMethods.VK_S,
            NativeMethods.VK_D,
            NativeMethods.VK_SPACE,
            NativeMethods.VK_ESCAPE,
            NativeMethods.VK_SHIFT,
            NativeMethods.VK_CONTROL,
            NativeMethods.VK_MENU,
        };
        foreach (int key in keys)
        {
            if ((NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0)
            {
                return true;
            }
        }
        return false;
    }

    private static void Send(NativeMethods.INPUT input)
    {
        lock (Sync)
        {
            NativeMethods.INPUT[] inputs = { input };
            uint sent = NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
            if (sent != 1)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), Texts.SendInputFailed);
            }
        }
    }
}
