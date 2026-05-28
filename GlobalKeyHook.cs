using System.Runtime.InteropServices;

namespace KeyboardTool;

public class HookKeyEventArgs : EventArgs
{
    public string KeyCode { get; init; } = "";
    public bool IsKeyboard { get; init; } = true;
}

public class GlobalKeyHook : IDisposable
{
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private IntPtr _mouseHookId = IntPtr.Zero;
    private NativeMethods.LowLevelHookProc? _keyboardProc;
    private NativeMethods.LowLevelHookProc? _mouseProc;
    private readonly Control _marshaller;
    private readonly HashSet<string> _pressedKeys = new();

    public static KeyCaptureBox? ActiveCaptureBox { get; set; }
    public Func<string, bool>? ShouldSuppress { get; set; }

    public event EventHandler<HookKeyEventArgs>? KeyDown;

    public GlobalKeyHook(Control marshaller)
    {
        _marshaller = marshaller;
    }

    public void Install()
    {
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;

        using var curProcess = System.Diagnostics.Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        var moduleHandle = NativeMethods.GetModuleHandle(curModule?.ModuleName);

        _keyboardHookId = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _keyboardProc, moduleHandle, 0);
        _mouseHookId = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_MOUSE_LL, _mouseProc, moduleHandle, 0);
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var kb = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
            var key = (Keys)kb.vkCode;
            string keyCode = key.ToString();

            if (wParam == NativeMethods.WM_KEYDOWN || wParam == NativeMethods.WM_SYSKEYDOWN)
            {
                if (_pressedKeys.Add(keyCode))
                {
                    bool suppress = ProcessKey(keyCode, true);
                    if (suppress) return (IntPtr)1;
                }
            }
            else if (wParam == NativeMethods.WM_KEYUP || wParam == NativeMethods.WM_SYSKEYUP)
            {
                _pressedKeys.Remove(keyCode);
            }
        }
        return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            string? keyCode = null;

            if (wParam == NativeMethods.WM_MBUTTONDOWN)
            {
                keyCode = "MouseMiddle";
            }
            else if (wParam == NativeMethods.WM_XBUTTONDOWN)
            {
                var ms = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                int xButton = (ms.mouseData >> 16) & 0xFFFF;
                keyCode = xButton == 1 ? "MouseXButton1" : "MouseXButton2";
            }

            if (keyCode != null)
            {
                if (_pressedKeys.Add(keyCode))
                {
                    bool suppress = ProcessKey(keyCode, false);
                    if (suppress) return (IntPtr)1;
                }
            }

            if (wParam == NativeMethods.WM_MBUTTONUP)
            {
                _pressedKeys.Remove("MouseMiddle");
            }
            else if (wParam == NativeMethods.WM_XBUTTONUP)
            {
                var ms = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                int xButton = (ms.mouseData >> 16) & 0xFFFF;
                _pressedKeys.Remove(xButton == 1 ? "MouseXButton1" : "MouseXButton2");
            }
        }
        return NativeMethods.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
    }

    private bool ProcessKey(string keyCode, bool isKeyboard)
    {
        var captureBox = ActiveCaptureBox;
        if (captureBox != null)
        {
            _marshaller.BeginInvoke(() =>
            {
                captureBox.SetCapturedKey(keyCode);
                ActiveCaptureBox = null;
            });
            return true;
        }

        bool suppress = ShouldSuppress?.Invoke(keyCode) ?? false;
        _marshaller.BeginInvoke(() =>
            KeyDown?.Invoke(this, new HookKeyEventArgs { KeyCode = keyCode, IsKeyboard = isKeyboard }));
        return suppress;
    }

    public void Dispose()
    {
        if (_keyboardHookId != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_keyboardHookId);
            _keyboardHookId = IntPtr.Zero;
        }
        if (_mouseHookId != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_mouseHookId);
            _mouseHookId = IntPtr.Zero;
        }
    }
}
