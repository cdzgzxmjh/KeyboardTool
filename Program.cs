using System.Runtime.InteropServices;

namespace KeyboardTool;

internal static class Program
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern IntPtr PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int RegisterWindowMessage(string lpString);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    private const int SW_RESTORE = 9;

    private static readonly int WM_RESTORE_APP = RegisterWindowMessage("KeyboardMacroTool_Restore");

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Global\KeyboardMacroTool_SingleInstance", out bool createdNew);

        if (!createdNew)
        {
            ActivateExistingInstance();
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.Run(new MainForm());
    }

    private static void ActivateExistingInstance()
    {
        var hWnd = FindWindow(null, "键盘宏工具");
        if (hWnd != IntPtr.Zero)
        {
            // Make visible first, then let the existing instance activate itself
            ShowWindow(hWnd, SW_RESTORE);
            PostMessage(hWnd, WM_RESTORE_APP, IntPtr.Zero, IntPtr.Zero);
            // Also try direct activation as fallback
            SetForegroundWindow(hWnd);
        }
    }
}
