namespace KeyboardTool;

public class MainForm : Form
{
    private GlobalKeyHook _hook = null!;
    private KeyLoopEngine _engine = null!;
    private readonly List<KeyMapping> _mappings = new();
    private string _toggleKey = "F8";
    private bool _listeningMode;

    private KeyCaptureBox _toggleKeyBox = null!;
    private Label _statusLabel = null!;
    private Label _activeLoopLabel = null!;
    private TableLayoutPanel _mappingsTable = null!;
    private Panel _mappingsScroll = null!;
    private NotifyIcon _trayIcon = null!;
    private ContextMenuStrip _trayMenu = null!;
    private bool _reallyClosing;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int RegisterWindowMessage(string lpString);

    private static readonly int WM_RESTORE_APP = RegisterWindowMessage("KeyboardMacroTool_Restore");

    private const int ROW_HEIGHT = 38;
    private const int HEADER_HEIGHT = 28;

    public MainForm()
    {
        InitializeComponent();
        LoadConfig();
        _engine = new KeyLoopEngine();
        _engine.LoopChanged += OnLoopChanged;
        _toggleKeyBox.KeyCode = _toggleKey;
        BuildMappingRows();
        UpdateStatusLabel();
        UpdateActiveLoopLabel();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _hook = new GlobalKeyHook(this);
        _hook.KeyDown += OnGlobalKeyDown;
        UpdateShouldSuppress();
        _hook.Install();
    }

    // ═══════════════════════════════════════════════════════════
    //  UI Layout
    // ═══════════════════════════════════════════════════════════

    private void InitializeComponent()
    {
        Text = "键盘宏工具";
        Size = new Size(820, 580);
        MinimumSize = new Size(660, 400);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9);
        FormClosing += OnFormClosing;

        // System tray
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("显示窗口", null, (_, _) => RestoreFromTray());
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add("退出", null, (_, _) => ReallyClose());

        _trayIcon = new NotifyIcon
        {
            Text = "键盘宏工具",
            Icon = SystemIcons.Application,
            ContextMenuStrip = _trayMenu,
            Visible = false
        };
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        Controls.Add(root);

        // Row 0: Settings bar (FlowLayoutPanel for natural sizing)
        root.Controls.Add(MakeSettingsBar(), 0, 0);

        // Row 1: Mappings panel (grid-based)
        root.Controls.Add(MakeMappingsPanel(), 0, 1);

        // Row 2: Bottom bar
        root.Controls.Add(MakeBottomBar(), 0, 2);
    }

    // ── Settings bar ──────────────────────────────────────────

    private Control MakeSettingsBar()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };

        bar.Controls.Add(new Label
        {
            Text = "开关按键:",
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 4, 10, 0)
        });

        _toggleKeyBox = new KeyCaptureBox
        {
            Width = 180,
            Margin = new Padding(0, 2, 16, 0)
        };
        _toggleKeyBox.KeyCaptured += (_, _) =>
        {
            _toggleKey = _toggleKeyBox.KeyCode;
            UpdateShouldSuppress();
        };
        bar.Controls.Add(_toggleKeyBox);

        _statusLabel = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold),
            Margin = new Padding(0, 4, 24, 0)
        };
        bar.Controls.Add(_statusLabel);

        var btnClear = new Button
        {
            Text = "清除全部",
            Width = 85,
            Height = 28,
            Margin = new Padding(0, 2, 0, 0)
        };
        btnClear.Click += (_, _) => ClearAll();
        bar.Controls.Add(btnClear);

        return bar;
    }

    // ── Mappings panel ────────────────────────────────────────

    private Control MakeMappingsPanel()
    {
        var outer = new Panel { Dock = DockStyle.Fill };

        _mappingsScroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BorderStyle = BorderStyle.FixedSingle
        };

        _mappingsTable = new TableLayoutPanel
        {
            Location = new Point(0, 0),
            Size = new Size(100, 100),
            AutoSize = false,
            ColumnCount = 6,
            RowCount = 0,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        _mappingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        _mappingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _mappingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34));
        _mappingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _mappingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        _mappingsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));

        _mappingsScroll.Controls.Add(_mappingsTable);
        outer.Controls.Add(_mappingsScroll);

        // On resize, recalculate column widths and table size
        _mappingsScroll.Resize += (_, _) => RefreshTableLayout();

        return outer;
    }

    // ── Bottom bar ────────────────────────────────────────────

    private Control MakeBottomBar()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true
        };

        var btnAdd = new Button { Text = "+ 添加映射", Width = 120, Height = 28 };
        btnAdd.Click += (_, _) => AddMapping();

        var btnSave = new Button { Text = "保存配置", Width = 100, Height = 28 };
        btnSave.Click += (_, _) => SaveConfig();

        var btnLoad = new Button { Text = "加载配置", Width = 100, Height = 28 };
        btnLoad.Click += (_, _) => LoadConfigAndRefresh();

        btnRow.Controls.Add(btnAdd);
        btnRow.Controls.Add(btnSave);
        btnRow.Controls.Add(btnLoad);

        _activeLoopLabel = new Label
        {
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 4, 0, 0)
        };

        bar.Controls.Add(btnRow);
        bar.Controls.Add(_activeLoopLabel);
        return bar;
    }

    // ═══════════════════════════════════════════════════════════
    //  Mapping row management
    // ═══════════════════════════════════════════════════════════

    private void RefreshTableLayout()
    {
        int available = _mappingsScroll.ClientSize.Width;
        if (available <= 0) return;

        // Fixed columns: index(42) + arrow(34) + interval(145) + remove(60) = 281
        // Remaining split equally between source and target columns
        int variable = Math.Max(0, available - 281);
        int half = variable / 2;

        _mappingsTable.ColumnStyles[0].Width = 42;
        _mappingsTable.ColumnStyles[1].Width = half;
        _mappingsTable.ColumnStyles[2].Width = 34;
        _mappingsTable.ColumnStyles[3].Width = variable - half;
        _mappingsTable.ColumnStyles[4].Width = 145;
        _mappingsTable.ColumnStyles[5].Width = 60;

        int totalHeight = HEADER_HEIGHT + _mappings.Count * ROW_HEIGHT;
        _mappingsTable.Size = new Size(available, Math.Max(1, totalHeight));
    }

    private void BuildMappingRows()
    {
        _mappingsTable.Controls.Clear();
        _mappingsTable.RowCount = 0;
        _mappingsTable.RowStyles.Clear();

        AddHeaderRow();

        for (int i = 0; i < _mappings.Count; i++)
            AppendMappingRow(_mappings[i], i);

        RefreshTableLayout();
    }

    private void AddHeaderRow()
    {
        int r = _mappingsTable.RowCount;
        _mappingsTable.RowCount++;
        _mappingsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, HEADER_HEIGHT));

        string[] texts = { "#", "源按键", "", "目标按键", "间隔(ms)", "" };
        for (int c = 0; c < 6; c++)
        {
            _mappingsTable.Controls.Add(new Label
            {
                Text = texts[c],
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(Font.FontFamily, 9, FontStyle.Bold),
                BackColor = SystemColors.ControlLight,
                Margin = new Padding(0)
            }, c, r);
        }
    }

    private void AppendMappingRow(KeyMapping mapping, int index)
    {
        int r = _mappingsTable.RowCount;
        _mappingsTable.RowCount++;
        _mappingsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, ROW_HEIGHT));

        // Col 0: row index
        var idxLabel = new Label
        {
            Text = $"{index + 1}",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(2)
        };
        _mappingsTable.Controls.Add(idxLabel, 0, r);

        // Col 1: source key
        var sourceBox = new KeyCaptureBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(2)
        };
        if (!string.IsNullOrEmpty(mapping.SourceKey))
            sourceBox.KeyCode = mapping.SourceKey;
        sourceBox.KeyCaptured += (_, _) =>
        {
            mapping.SourceKey = sourceBox.KeyCode;
            UpdateShouldSuppress();
        };
        _mappingsTable.Controls.Add(sourceBox, 1, r);

        // Col 2: arrow
        _mappingsTable.Controls.Add(new Label
        {
            Text = "\u2192",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 11),
            Margin = new Padding(1)
        }, 2, r);

        // Col 3: target key
        var targetBox = new KeyCaptureBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(2)
        };
        if (!string.IsNullOrEmpty(mapping.TargetKey))
            targetBox.KeyCode = mapping.TargetKey;
        targetBox.KeyCaptured += (_, _) => mapping.TargetKey = targetBox.KeyCode;
        _mappingsTable.Controls.Add(targetBox, 3, r);

        // Col 4: interval
        var intervalNud = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 60000,
            Value = mapping.IntervalMs,
            Dock = DockStyle.Fill,
            TextAlign = HorizontalAlignment.Right,
            Margin = new Padding(6, 4, 6, 4)
        };
        intervalNud.ValueChanged += (_, _) =>
        {
            mapping.IntervalMs = (int)intervalNud.Value;
            if (_engine.IsRunning && _engine.ActiveMapping == mapping)
                _engine.StartLoop(mapping);
        };
        _mappingsTable.Controls.Add(intervalNud, 4, r);

        // Col 5: remove button
        var removeBtn = new Button
        {
            Text = "\u2715",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Red,
            Cursor = Cursors.Hand,
            Font = new Font(Font.FontFamily, 10),
            Margin = new Padding(4)
        };
        removeBtn.FlatAppearance.BorderSize = 0;
        removeBtn.Click += (_, _) => RemoveMapping(mapping);
        _mappingsTable.Controls.Add(removeBtn, 5, r);
    }

    private void AddMapping()
    {
        var mapping = new KeyMapping { SourceKey = "", TargetKey = "", IntervalMs = 100 };
        _mappings.Add(mapping);
        AppendMappingRow(mapping, _mappings.Count - 1);
        RefreshTableLayout();
        UpdateShouldSuppress();
        _mappingsScroll.ScrollControlIntoView(_mappingsTable);
    }

    private void RemoveMapping(KeyMapping mapping)
    {
        if (_engine.IsRunning && _engine.ActiveMapping == mapping)
            _engine.StopLoop();
        _mappings.Remove(mapping);
        UpdateShouldSuppress();
        BuildMappingRows();
    }

    private void ClearAll()
    {
        _listeningMode = false;
        _engine.StopLoop();
        _mappings.Clear();
        BuildMappingRows();
        UpdateShouldSuppress();
        UpdateStatusLabel();
        UpdateActiveLoopLabel();
    }

    // ═══════════════════════════════════════════════════════════
    //  Hook & engine logic
    // ═══════════════════════════════════════════════════════════

    private void UpdateShouldSuppress()
    {
        if (_hook == null) return;
        _hook.ShouldSuppress = (keyCode) =>
        {
            if (GlobalKeyHook.ActiveCaptureBox != null) return false;
            if (!_listeningMode) return false;
            return keyCode == _toggleKey || _mappings.Any(m => m.SourceKey == keyCode);
        };
    }

    private void OnGlobalKeyDown(object? sender, HookKeyEventArgs e)
    {
        if (e.KeyCode == _toggleKey)
        {
            ToggleListeningMode();
            return;
        }

        if (!_listeningMode) return;

        var mapping = _mappings.FirstOrDefault(m => m.SourceKey == e.KeyCode);
        if (mapping == null) return;

        if (_engine.IsRunning && _engine.ActiveMapping == mapping)
        {
            _engine.StopLoop();
            SoundService.PlayLoopStop();
        }
        else if (_engine.IsRunning)
        {
            _engine.SwitchLoop(mapping);
            SoundService.PlayLoopSwitch();
        }
        else
        {
            _engine.StartLoop(mapping);
            SoundService.PlayLoopStart();
        }
    }

    private void ToggleListeningMode()
    {
        _listeningMode = !_listeningMode;
        if (!_listeningMode) _engine.StopLoop();
        UpdateShouldSuppress();
        UpdateStatusLabel();

        if (_listeningMode)
            SoundService.PlayToggleOn();
        else
            SoundService.PlayToggleOff();
    }

    private void OnLoopChanged(object? sender, KeyMapping? mapping)
    {
        if (InvokeRequired)
            BeginInvoke(() => UpdateActiveLoopLabel());
        else
            UpdateActiveLoopLabel();
    }

    // ═══════════════════════════════════════════════════════════
    //  Config
    // ═══════════════════════════════════════════════════════════

    private void LoadConfig()
    {
        var config = ConfigManager.Load();
        _toggleKey = config.ToggleKey;
        _mappings.Clear();
        _mappings.AddRange(config.Mappings);
    }

    private void LoadConfigAndRefresh()
    {
        LoadConfig();
        _listeningMode = false;
        _engine.StopLoop();
        _toggleKeyBox.KeyCode = _toggleKey;
        UpdateShouldSuppress();
        UpdateStatusLabel();
        UpdateActiveLoopLabel();
        BuildMappingRows();
    }

    private void SaveConfig()
    {
        ConfigManager.Save(new AppConfig
        {
            ToggleKey = _toggleKey,
            Mappings = _mappings.ToList()
        });
        MessageBox.Show("配置已保存。", "键盘宏工具",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ═══════════════════════════════════════════════════════════
    //  Status
    // ═══════════════════════════════════════════════════════════

    private void UpdateStatusLabel()
    {
        _statusLabel.Text = _listeningMode ? "\u25cf  监听中" : "\u25cb  空闲";
        _statusLabel.ForeColor = _listeningMode ? Color.Green : Color.Gray;
        _trayIcon.Text = _listeningMode ? "键盘工具 - 监听中" : "键盘工具 - 空闲";
    }

    private void UpdateActiveLoopLabel()
    {
        if (_engine.IsRunning && _engine.ActiveMapping != null)
        {
            var m = _engine.ActiveMapping;
            string src = KeyCaptureBox.GetDisplayName(m.SourceKey);
            string tgt = KeyCaptureBox.GetDisplayName(m.TargetKey);
            _activeLoopLabel.Text = $"当前连按: {src} \u2192 {tgt}  ({m.IntervalMs}ms)";
            _activeLoopLabel.ForeColor = Color.DarkGreen;
        }
        else
        {
            _activeLoopLabel.Text = "无活跃连按";
            _activeLoopLabel.ForeColor = Color.Gray;
        }
    }

    // ═══════════════════════════════════════════════════════════
    //  Tray / close behaviour
    // ═══════════════════════════════════════════════════════════

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_reallyClosing) return;

        e.Cancel = true;

        var page = new TaskDialogPage
        {
            Caption = "键盘宏工具",
            Heading = "关闭程序",
            Text = "请选择操作",
            Icon = TaskDialogIcon.Information,
            Buttons = { new TaskDialogButton("隐藏到后台") }
        };
        var exitBtn = new TaskDialogButton("退出程序");
        var cancelBtn = TaskDialogButton.Cancel;
        page.Buttons.Add(exitBtn);
        page.Buttons.Add(cancelBtn);

        var result = TaskDialog.ShowDialog(this, page);
        if (result == exitBtn)
        {
            ReallyClose();
        }
        else if (result == cancelBtn || result == null)
        {
            // do nothing, stay open
        }
        else
        {
            // hide to tray
            Hide();
            _trayIcon.Visible = true;
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        _trayIcon.Visible = false;
    }

    private void ReallyClose()
    {
        _reallyClosing = true;
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _engine.Dispose();
        _hook?.Dispose();
        Application.Exit();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_RESTORE_APP)
            RestoreFromTray();
        base.WndProc(ref m);
    }
}
