namespace RustTattooPainter.App.Interop;

internal enum HotkeyAction
{
    Resume,
    Calibrate,
    Place,
    Paint,
    DryRun,
    Pause,
}

internal sealed class Hotkeys : IDisposable
{
    private const int BaseId = 0x4200;

    private static readonly (HotkeyAction Action, uint VirtualKey)[] Bindings =
    {
        (HotkeyAction.Resume, 0x74),
        (HotkeyAction.Calibrate, 0x75),
        (HotkeyAction.Place, 0x76),
        (HotkeyAction.Paint, 0x77),
        (HotkeyAction.DryRun, 0x78),
        (HotkeyAction.Pause, 0x79),
    };

    private readonly IntPtr _windowHandle;
    private readonly Action<HotkeyAction> _onPressed;
    private readonly List<int> _registeredIds = new();

    public Hotkeys(IntPtr windowHandle, Action<HotkeyAction> onPressed)
    {
        _windowHandle = windowHandle;
        _onPressed = onPressed;

        for (int i = 0; i < Bindings.Length; i++)
        {
            if (NativeMethods.RegisterHotKey(
                    windowHandle,
                    BaseId + i,
                    NativeMethods.MOD_NOREPEAT,
                    Bindings[i].VirtualKey))
            {
                _registeredIds.Add(BaseId + i);
            }
        }
    }

    public bool HandleMessage(int message, IntPtr wParam)
    {
        if (message != NativeMethods.WM_HOTKEY)
        {
            return false;
        }

        int index = wParam.ToInt32() - BaseId;
        if (index < 0 || index >= Bindings.Length)
        {
            return false;
        }

        _onPressed(Bindings[index].Action);
        return true;
    }

    public void Dispose()
    {
        foreach (int id in _registeredIds)
        {
            NativeMethods.UnregisterHotKey(_windowHandle, id);
        }
        _registeredIds.Clear();
    }
}
