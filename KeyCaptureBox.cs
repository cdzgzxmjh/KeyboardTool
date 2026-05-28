namespace KeyboardTool;

public class KeyCaptureBox : TextBox
{
    private string _keyCode = "";
    private bool _capturing;

    public string KeyCode
    {
        get => _keyCode;
        set
        {
            _keyCode = value;
            Text = GetDisplayName(value);
            _capturing = false;
            UpdateAppearance();
        }
    }

    public bool IsCapturing => _capturing;

    public event EventHandler? KeyCaptured;

    public KeyCaptureBox()
    {
        ReadOnly = true;
        Cursor = Cursors.Hand;
        Text = "点击设置...";
        ForeColor = Color.Gray;
        TextAlign = HorizontalAlignment.Center;
        BorderStyle = BorderStyle.FixedSingle;
        UpdateAppearance();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (_capturing) return;

        if (GlobalKeyHook.ActiveCaptureBox != null && GlobalKeyHook.ActiveCaptureBox != this)
            GlobalKeyHook.ActiveCaptureBox.CancelCapture();

        GlobalKeyHook.ActiveCaptureBox = this;
        StartCapture();
    }

    public void StartCapture()
    {
        _capturing = true;
        Text = "按下按键...";
        ForeColor = Color.Black;
        UpdateAppearance();
        Focus();
    }

    public void SetCapturedKey(string keyCode)
    {
        KeyCode = keyCode;
        ForeColor = Color.Black;
        KeyCaptured?.Invoke(this, EventArgs.Empty);
    }

    public void CancelCapture()
    {
        _capturing = false;
        if (string.IsNullOrEmpty(_keyCode))
        {
            Text = "点击设置...";
            ForeColor = Color.Gray;
        }
        else
        {
            Text = GetDisplayName(_keyCode);
            ForeColor = Color.Black;
        }
        UpdateAppearance();
    }

    public void ClearKey()
    {
        _keyCode = "";
        Text = "点击设置...";
        ForeColor = Color.Gray;
        _capturing = false;
        UpdateAppearance();
    }

    private void UpdateAppearance()
    {
        if (_capturing)
            BackColor = Color.LightYellow;
        else if (!string.IsNullOrEmpty(_keyCode))
            BackColor = Color.FromArgb(200, 255, 200);
        else
            BackColor = SystemColors.Window;
    }

    public static string GetDisplayName(string keyCode)
    {
        if (string.IsNullOrEmpty(keyCode))
            return "点击设置...";

        return keyCode switch
        {
            "MouseMiddle" => "鼠标中键",
            "MouseXButton1" => "鼠标侧键4",
            "MouseXButton2" => "鼠标侧键5",
            _ => keyCode
        };
    }
}
