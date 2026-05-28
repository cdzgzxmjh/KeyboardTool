using System.Runtime.InteropServices;

namespace KeyboardTool;

public static class KeySender
{
    public static void SendKey(string keyCode)
    {
        if (keyCode.StartsWith("Mouse"))
            SendMouseButton(keyCode);
        else
            SendKeyboardKey(keyCode);
    }

    private static void SendKeyboardKey(string keyCode)
    {
        if (!Enum.TryParse<Keys>(keyCode, out var key))
            return;

        ushort vk = (ushort)key;
        uint flags = IsExtendedKey(key) ? NativeMethods.KEYEVENTF_EXTENDEDKEY : 0u;

        var inputs = new NativeMethods.INPUT[2];

        inputs[0].type = NativeMethods.INPUT_KEYBOARD;
        inputs[0].ki.wVk = vk;
        inputs[0].ki.dwFlags = (int)flags;

        inputs[1].type = NativeMethods.INPUT_KEYBOARD;
        inputs[1].ki.wVk = vk;
        inputs[1].ki.dwFlags = (int)(flags | NativeMethods.KEYEVENTF_KEYUP);

        NativeMethods.SendInput(2, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static bool IsExtendedKey(Keys key)
    {
        return key is Keys.Left or Keys.Right or Keys.Up or Keys.Down
            or Keys.Insert or Keys.Delete or Keys.Home or Keys.End
            or Keys.PageUp or Keys.PageDown
            or Keys.LControlKey or Keys.RControlKey
            or Keys.LMenu or Keys.RMenu
            or Keys.NumLock or Keys.Snapshot
            or Keys.Divide or Keys.Return;
    }

    private static void SendMouseButton(string keyCode)
    {
        int downFlag, upFlag, data = 0;

        switch (keyCode)
        {
            case "MouseMiddle":
                downFlag = NativeMethods.MOUSEEVENTF_MIDDLEDOWN;
                upFlag = NativeMethods.MOUSEEVENTF_MIDDLEUP;
                break;
            case "MouseXButton1":
                downFlag = NativeMethods.MOUSEEVENTF_XDOWN;
                upFlag = NativeMethods.MOUSEEVENTF_XUP;
                data = 0x0001;
                break;
            case "MouseXButton2":
                downFlag = NativeMethods.MOUSEEVENTF_XDOWN;
                upFlag = NativeMethods.MOUSEEVENTF_XUP;
                data = 0x0002;
                break;
            default:
                return;
        }

        var inputs = new NativeMethods.INPUT[2];

        inputs[0].type = NativeMethods.INPUT_MOUSE;
        inputs[0].mi.dwFlags = downFlag;
        inputs[0].mi.mouseData = data;

        inputs[1].type = NativeMethods.INPUT_MOUSE;
        inputs[1].mi.dwFlags = upFlag;
        inputs[1].mi.mouseData = data;

        NativeMethods.SendInput(2, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }
}
