namespace KeyboardTool;

public class KeyLoopEngine : IDisposable
{
    private System.Windows.Forms.Timer? _timer;
    private KeyMapping? _activeMapping;

    public KeyMapping? ActiveMapping => _activeMapping;
    public bool IsRunning => _timer?.Enabled ?? false;

    public event EventHandler<KeyMapping?>? LoopChanged;

    public void StartLoop(KeyMapping mapping)
    {
        StopLoop();
        _activeMapping = mapping;
        _timer = new System.Windows.Forms.Timer { Interval = Math.Max(1, mapping.IntervalMs) };
        _timer.Tick += OnTick;
        _timer.Start();
        LoopChanged?.Invoke(this, mapping);
    }

    public void SwitchLoop(KeyMapping mapping)
    {
        // Stop old timer silently
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Tick -= OnTick;
            _timer.Dispose();
            _timer = null;
        }

        // Start new loop
        _activeMapping = mapping;
        _timer = new System.Windows.Forms.Timer { Interval = Math.Max(1, mapping.IntervalMs) };
        _timer.Tick += OnTick;
        _timer.Start();
        LoopChanged?.Invoke(this, mapping);
    }

    public void StopLoop()
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Tick -= OnTick;
            _timer.Dispose();
            _timer = null;
        }
        _activeMapping = null;
        LoopChanged?.Invoke(this, null);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_activeMapping != null)
            KeySender.SendKey(_activeMapping.TargetKey);
    }

    public void Dispose()
    {
        StopLoop();
    }
}
