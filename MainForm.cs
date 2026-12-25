namespace NightRunDimmer;

internal sealed class MainForm : Form
{
    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_TOGGLE_DIM = 1001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;

    private readonly OverlayManager overlays = new();
    private readonly MonitorBrightnessService hardware = new();
    private readonly AppSettings settings = AppSettings.Load();
    private readonly Label header = new();
    private readonly Label dimValueLabel = new();
    private readonly Label statusLabel = new();
    private readonly Label monitorLabel = new();
    private readonly Label languageLabel = new();
    private readonly TrackBar dimSlider = new();
    private readonly ComboBox languageBox = new();
    private readonly CheckBox overlayCheck = new();
    private readonly CheckBox hardwareCheck = new();
    private readonly CheckBox preventSleepCheck = new();
    private readonly Button exitButton = new();
    private readonly Button restoreButton = new();
    private readonly Button nightButton = new();
    private readonly NotifyIcon trayIcon = new();
    private readonly ToolStripMenuItem trayOpenItem = new();
    private readonly ToolStripMenuItem trayToggleDimItem = new();
    private readonly ToolStripMenuItem trayNightItem = new();
    private readonly ToolStripMenuItem trayRestoreItem = new();
    private readonly ToolStripMenuItem trayExitItem = new();
    private readonly System.Windows.Forms.Timer refreshTimer = new();
    private readonly System.Windows.Forms.Timer hardwareApplyTimer = new();
    private readonly System.Windows.Forms.Timer settingsSaveTimer = new();
    private readonly Icon appIcon;
    private UiLanguage uiLanguage;
    private StatusKind statusKind = StatusKind.Ready;
    private HardwareStatusInfo hardwareStatus = new(HardwareStatusKind.Off);
    private bool suppressLanguageChanged;
    private bool hardwareApplyRunning;
    private int pendingHardwareBrightness;
    private bool allowClose;
    private bool initialized;
    private bool settingsSaveFailed;

    public MainForm()
    {
        uiLanguage = UiPreference.Resolve(settings.UiLanguage);
        appIcon = LoadAppIcon();
        Icon = appIcon;
        MinimumSize = new Size(420, 410);
        Size = new Size(460, 420);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 27, 31);
        ForeColor = Color.FromArgb(235, 239, 245);
        Font = new Font("Segoe UI", 9F);
        TopMost = true;

        BuildUi();
        // The fixed-pixel rows were designed at 96 DPI. Scale them with the display DPI so
        // 125%/150% scaling does not clip the labels, language selector, or status panel.
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildTray();
        ApplyUiLanguage();

        refreshTimer.Interval = 15000;
        refreshTimer.Tick += (_, _) => RefreshMonitorStatus();
        refreshTimer.Start();

        hardwareApplyTimer.Interval = 800;
        hardwareApplyTimer.Tick += (_, _) =>
        {
            hardwareApplyTimer.Stop();
            BeginHardwareApply();
        };

        settingsSaveTimer.Interval = 500;
        settingsSaveTimer.Tick += (_, _) =>
        {
            settingsSaveTimer.Stop();
            settings.Save();
            UpdateSettingsSaveState();
        };

        RefreshMonitorStatus();
        ApplyDim();
        initialized = true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RegisterHotKey(Handle, HOTKEY_TOGGLE_DIM, MOD_CONTROL | MOD_SHIFT, (uint)Keys.D);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!allowClose)
        {
            e.Cancel = true;
            Hide();
            trayIcon.ShowBalloonTip(
                1800,
                T(UiTextKey.TrayBalloonTitle),
                T(UiTextKey.TrayBalloonText),
                ToolTipIcon.Info);
            return;
        }

        UnregisterHotKey(Handle, HOTKEY_TOGGLE_DIM);
        settings.Save();
        PowerManager.SetPreventSleep(false);
        overlays.Dispose();
        appIcon.Dispose();
        trayIcon.Dispose();
        refreshTimer.Dispose();
        hardwareApplyTimer.Dispose();
        settingsSaveTimer.Dispose();
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_DISPLAYCHANGE)
        {
            RefreshMonitorStatus();
        }
        else if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_TOGGLE_DIM)
        {
            overlayCheck.Checked = !overlayCheck.Checked;
            ApplyDim();
        }

        base.WndProc(ref m);
    }

    private string T(UiTextKey key, params object?[] args)
    {
        return UiStrings.Get(uiLanguage, key, args);
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(10),
            BackColor = BackColor,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        Controls.Add(root);

        header.Dock = DockStyle.Fill;
        header.Font = new Font("Segoe UI Semibold", 15F);
        header.ForeColor = Color.White;
        header.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(header, 0, 0);

        var sliderPanel = new Panel { Dock = DockStyle.Fill, BackColor = BackColor };
        dimValueLabel.Dock = DockStyle.Top;
        dimValueLabel.Height = 24;
        dimValueLabel.Font = new Font("Segoe UI Semibold", 11F);
        dimValueLabel.ForeColor = Color.FromArgb(160, 201, 255);
        dimSlider.Dock = DockStyle.Fill;
        dimSlider.Minimum = 0;
        dimSlider.Maximum = 90;
        dimSlider.TickFrequency = 10;
        dimSlider.Value = 65;
        dimSlider.Scroll += (_, _) => ApplyDim();
        sliderPanel.Controls.Add(dimSlider);
        sliderPanel.Controls.Add(dimValueLabel);
        root.Controls.Add(sliderPanel, 0, 1);

        var options = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = BackColor,
        };
        overlayCheck.Checked = true;
        overlayCheck.AutoSize = true;
        overlayCheck.Margin = new Padding(0, 6, 18, 0);
        overlayCheck.CheckedChanged += (_, _) => ApplyDim();
        hardwareCheck.AutoSize = true;
        hardwareCheck.Margin = new Padding(0, 6, 18, 0);
        hardwareCheck.CheckedChanged += (_, _) => ApplyDim();
        preventSleepCheck.AutoSize = true;
        preventSleepCheck.Margin = new Padding(0, 6, 0, 0);
        preventSleepCheck.CheckedChanged += (_, _) => ApplyDim();
        options.Controls.Add(overlayCheck);
        options.Controls.Add(hardwareCheck);
        options.Controls.Add(preventSleepCheck);
        root.Controls.Add(options, 0, 2);

        var languagePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = BackColor,
        };
        languageLabel.AutoSize = true;
        languageLabel.Margin = new Padding(0, 5, 8, 0);
        languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
        languageBox.Width = 140;
        languageBox.Margin = new Padding(0, 3, 0, 0);
        languageBox.Items.Add(string.Empty);
        languageBox.Items.Add(string.Empty);
        languageBox.Items.Add(string.Empty);
        languageBox.SelectedIndex = PreferenceToIndex(settings.UiLanguage);
        languageBox.SelectedIndexChanged += (_, _) => OnLanguageSelected();
        languagePanel.Controls.Add(languageLabel);
        languagePanel.Controls.Add(languageBox);
        root.Controls.Add(languagePanel, 0, 3);

        var infoPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(31, 35, 41),
            Padding = new Padding(10, 6, 10, 6),
        };
        monitorLabel.Dock = DockStyle.Top;
        monitorLabel.Height = 24;
        monitorLabel.ForeColor = Color.FromArgb(210, 218, 229);
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.ForeColor = Color.FromArgb(142, 154, 171);
        infoPanel.Controls.Add(statusLabel);
        infoPanel.Controls.Add(monitorLabel);
        root.Controls.Add(infoPanel, 0, 4);

        var commands = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = BackColor,
        };
        ConfigureButton(exitButton, (_, _) =>
        {
            allowClose = true;
            Close();
        });
        commands.Controls.Add(exitButton);
        ConfigureButton(restoreButton, (_, _) => RestoreAll());
        commands.Controls.Add(restoreButton);
        ConfigureButton(nightButton, (_, _) =>
        {
            dimSlider.Value = 75;
            overlayCheck.Checked = true;
            preventSleepCheck.Checked = true;
            ApplyDim();
        });
        commands.Controls.Add(nightButton);
        root.Controls.Add(commands, 0, 5);

        dimSlider.Value = Math.Clamp(settings.DimPercent, dimSlider.Minimum, dimSlider.Maximum);
        overlayCheck.Checked = settings.VisualDimEnabled;
        hardwareCheck.Checked = settings.HardwareBrightnessEnabled;
        preventSleepCheck.Checked = settings.PreventSleepEnabled;
    }

    private static void ConfigureButton(Button button, EventHandler click)
    {
        button.AutoSize = false;
        button.Width = 88;
        button.Height = 30;
        button.Margin = new Padding(8, 4, 0, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Color.FromArgb(39, 45, 53);
        button.ForeColor = Color.FromArgb(238, 242, 248);
        button.FlatAppearance.BorderColor = Color.FromArgb(70, 78, 90);
        button.Click += click;
    }

    private void BuildTray()
    {
        trayIcon.Icon = appIcon;
        trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, _) => ShowPanel();
        trayIcon.ContextMenuStrip = new ContextMenuStrip();
        trayOpenItem.Click += (_, _) => ShowPanel();
        trayToggleDimItem.Click += (_, _) =>
        {
            overlayCheck.Checked = !overlayCheck.Checked;
            ApplyDim();
            ShowPanel();
        };
        trayNightItem.Click += (_, _) =>
        {
            dimSlider.Value = 75;
            overlayCheck.Checked = true;
            preventSleepCheck.Checked = true;
            ApplyDim();
        };
        trayRestoreItem.Click += (_, _) => RestoreAll();
        trayExitItem.Click += (_, _) =>
        {
            allowClose = true;
            Close();
        };
        trayIcon.ContextMenuStrip.Items.AddRange(new ToolStripItem[]
        {
            trayOpenItem,
            trayToggleDimItem,
            trayNightItem,
            trayRestoreItem,
            trayExitItem,
        });
    }

    private static int PreferenceToIndex(string? preference)
    {
        return UiPreference.Normalize(preference) switch
        {
            UiPreference.ZhCn => 1,
            UiPreference.En => 2,
            _ => 0,
        };
    }

    private static string PreferenceFromIndex(int index)
    {
        return index switch
        {
            1 => UiPreference.ZhCn,
            2 => UiPreference.En,
            _ => UiPreference.Auto,
        };
    }

    private void OnLanguageSelected()
    {
        if (suppressLanguageChanged || languageBox.SelectedIndex < 0) return;

        settings.UiLanguage = PreferenceFromIndex(languageBox.SelectedIndex);
        uiLanguage = UiPreference.Resolve(settings.UiLanguage);
        ApplyUiLanguage();
        settings.Save();
        UpdateSettingsSaveState();
    }

    /// <summary>
    /// Re-renders every visible text from the catalogue and the stored state.
    /// Deliberately does not call ApplyDim(): switching language must not touch
    /// overlays, keep-awake, the hardware timer, or any brightness API.
    /// </summary>
    private void ApplyUiLanguage()
    {
        var lang = uiLanguage;
        Text = UiStrings.Get(lang, UiTextKey.AppTitle);
        header.Text = UiStrings.Get(lang, UiTextKey.HeaderTitle);
        trayIcon.Text = UiStrings.Get(lang, UiTextKey.TrayTitle);
        languageLabel.Text = UiStrings.Get(lang, UiTextKey.LanguageLabel);

        suppressLanguageChanged = true;
        try
        {
            languageBox.Items[0] = UiStrings.Get(lang, UiTextKey.LanguageAuto);
            languageBox.Items[1] = UiStrings.Get(lang, UiTextKey.LanguageZhCn);
            languageBox.Items[2] = UiStrings.Get(lang, UiTextKey.LanguageEnglish);
        }
        finally
        {
            suppressLanguageChanged = false;
        }

        overlayCheck.Text = UiStrings.Get(lang, UiTextKey.VisualDimOption);
        hardwareCheck.Text = UiStrings.Get(lang, UiTextKey.HardwareOption);
        preventSleepCheck.Text = UiStrings.Get(lang, UiTextKey.KeepAwakeOption);
        dimValueLabel.Text = UiStrings.Get(lang, UiTextKey.DimValue, dimSlider.Value);

        exitButton.Text = UiStrings.Get(lang, UiTextKey.ButtonExit);
        restoreButton.Text = UiStrings.Get(lang, UiTextKey.ButtonRestore);
        nightButton.Text = UiStrings.Get(lang, UiTextKey.ButtonNight75);

        trayOpenItem.Text = UiStrings.Get(lang, UiTextKey.TrayOpen);
        trayToggleDimItem.Text = UiStrings.Get(lang, UiTextKey.TrayToggleDim);
        trayNightItem.Text = UiStrings.Get(lang, UiTextKey.ButtonNight75);
        trayRestoreItem.Text = UiStrings.Get(lang, UiTextKey.ButtonRestore);
        trayExitItem.Text = UiStrings.Get(lang, UiTextKey.ButtonExit);

        dimSlider.AccessibleName = UiStrings.Get(lang, UiTextKey.A11yDimSlider);
        dimSlider.AccessibleDescription = UiStrings.Get(lang, UiTextKey.A11yDimSliderDescription);
        statusLabel.AccessibleName = UiStrings.Get(lang, UiTextKey.A11yStatus);
        languageBox.AccessibleName = UiStrings.Get(lang, UiTextKey.A11yLanguage);
        languageBox.AccessibleDescription = UiStrings.Get(lang, UiTextKey.A11yLanguageDescription);

        RenderMonitorSummary();
        RenderStatus();
    }

    private void ShowPanel()
    {
        Show();
        WindowState = FormWindowState.Normal;
        TopMost = true;
        BringToFront();
        Activate();
    }

    private void ApplyDim()
    {
        var dim = dimSlider.Value;
        dimValueLabel.Text = T(UiTextKey.DimValue, dim);

        overlays.SetEnabled(overlayCheck.Checked, dim, this);
        overlays.SetDim(dim, this);
        PowerManager.SetPreventSleep(preventSleepCheck.Checked);

        if (hardwareCheck.Checked)
        {
            pendingHardwareBrightness = Math.Clamp(100 - dim, 5, 100);
            hardwareStatus = new HardwareStatusInfo(HardwareStatusKind.Queued, Brightness: pendingHardwareBrightness);
            hardwareApplyTimer.Stop();
            hardwareApplyTimer.Start();
        }
        else
        {
            hardwareApplyTimer.Stop();
            hardwareStatus = new HardwareStatusInfo(HardwareStatusKind.Off);
        }

        statusKind = overlayCheck.Checked ? StatusKind.VisualDimOn : StatusKind.VisualDimOff;
        RenderStatus();

        settings.DimPercent = dim;
        settings.VisualDimEnabled = overlayCheck.Checked;
        settings.HardwareBrightnessEnabled = hardwareCheck.Checked;
        settings.PreventSleepEnabled = preventSleepCheck.Checked;
        if (initialized)
        {
            settingsSaveTimer.Stop();
            settingsSaveTimer.Start();
        }
        else
        {
            // Building the form raises CheckedChanged while loading saved state.
            // Do not write that state back until the user actually changes something.
            settingsSaveTimer.Stop();
        }
    }

    private void RestoreAll()
    {
        overlayCheck.Checked = false;
        overlays.SetEnabled(false, dimSlider.Value, this);
        PowerManager.SetPreventSleep(false);
        hardwareApplyTimer.Stop();
        statusKind = StatusKind.Restoring;
        RenderStatus();
        Task.Run(hardware.Restore).ContinueWith(task =>
        {
            if (IsDisposed) return;
            BeginInvoke(() =>
            {
                if (task.IsFaulted)
                {
                    hardwareStatus = new HardwareStatusInfo(
                        HardwareStatusKind.RestoreFailed,
                        Detail: task.Exception?.GetBaseException().Message);
                }
                else
                {
                    var result = task.Result;
                    hardwareStatus = result.Attempted == 0
                        ? new HardwareStatusInfo(HardwareStatusKind.NoSnapshot)
                        : new HardwareStatusInfo(
                            HardwareStatusKind.Restored,
                            Changed: result.Changed,
                            Attempted: result.Attempted);
                }

                statusKind = StatusKind.VisualDimOff;
                RenderStatus();
            });
        });
    }

    private void RefreshMonitorStatus()
    {
        overlays.Refresh(this);
        RenderMonitorSummary();
    }

    private void RenderMonitorSummary()
    {
        monitorLabel.Text = T(UiTextKey.MonitorSummary, Screen.AllScreens.Length);
    }

    private void RenderStatus()
    {
        var status = statusKind switch
        {
            StatusKind.VisualDimOn => T(UiTextKey.DimOnStatus, Screen.AllScreens.Length, RenderHardwareStatus()),
            StatusKind.VisualDimOff => T(UiTextKey.DimOffStatus, RenderHardwareStatus()),
            StatusKind.Restoring => T(UiTextKey.Restoring),
            _ => T(UiTextKey.Ready),
        };
        if (settingsSaveFailed)
        {
            status = $"{status} {T(UiTextKey.SettingsSaveFailed)}";
        }
        statusLabel.Text = status;
    }

    private void UpdateSettingsSaveState()
    {
        var failed = settings.LastSaveError is not null;
        if (settingsSaveFailed == failed) return;
        settingsSaveFailed = failed;
        RenderStatus();
    }

    private string RenderHardwareStatus()
    {
        return hardwareStatus.Kind switch
        {
            HardwareStatusKind.Queued => T(UiTextKey.HardwareQueued, hardwareStatus.Brightness),
            HardwareStatusKind.Applying => T(UiTextKey.HardwareApplying, hardwareStatus.Brightness),
            HardwareStatusKind.Target => T(
                UiTextKey.HardwareTarget,
                hardwareStatus.Brightness,
                hardwareStatus.Changed,
                hardwareStatus.Attempted,
                hardwareStatus.Failed),
            HardwareStatusKind.Failed => T(UiTextKey.HardwareFailed, hardwareStatus.Detail ?? string.Empty),
            HardwareStatusKind.RestoreFailed => T(
                UiTextKey.HardwareRestoreFailed,
                hardwareStatus.Detail ?? string.Empty),
            HardwareStatusKind.NoSnapshot => T(UiTextKey.HardwareNoSnapshot),
            HardwareStatusKind.Restored => T(
                UiTextKey.HardwareRestored,
                hardwareStatus.Changed,
                hardwareStatus.Attempted),
            _ => T(UiTextKey.HardwareOff),
        };
    }

    private void BeginHardwareApply()
    {
        if (!hardwareCheck.Checked || hardwareApplyRunning) return;

        var brightness = pendingHardwareBrightness;
        hardwareApplyRunning = true;
        hardwareStatus = new HardwareStatusInfo(HardwareStatusKind.Applying, Brightness: brightness);
        statusKind = overlayCheck.Checked ? StatusKind.VisualDimOn : StatusKind.VisualDimOff;
        RenderStatus();

        Task.Run(() => hardware.SetBrightnessPercent(brightness)).ContinueWith(task =>
        {
            if (IsDisposed) return;
            BeginInvoke(() =>
            {
                hardwareApplyRunning = false;
                if (task.IsFaulted)
                {
                    hardwareStatus = new HardwareStatusInfo(
                        HardwareStatusKind.Failed,
                        Detail: task.Exception?.GetBaseException().Message);
                }
                else
                {
                    var result = task.Result;
                    hardwareStatus = new HardwareStatusInfo(
                        HardwareStatusKind.Target,
                        Brightness: brightness,
                        Changed: result.Changed,
                        Attempted: result.Attempted,
                        Failed: result.Failed);
                }

                statusKind = overlayCheck.Checked ? StatusKind.VisualDimOn : StatusKind.VisualDimOff;
                RenderStatus();

                if (hardwareCheck.Checked && pendingHardwareBrightness != brightness)
                {
                    hardwareApplyTimer.Start();
                }
            });
        });
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(nint hWnd, int id);

    private static Icon LoadAppIcon()
    {
        try
        {
            var extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (extracted is not null) return extracted;
        }
        catch
        {
            // Fall back below.
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private enum StatusKind
    {
        Ready,
        VisualDimOn,
        VisualDimOff,
        Restoring,
    }

    private enum HardwareStatusKind
    {
        Off,
        Queued,
        Applying,
        Target,
        Failed,
        RestoreFailed,
        NoSnapshot,
        Restored,
    }

    private readonly record struct HardwareStatusInfo(
        HardwareStatusKind Kind,
        int Brightness = 0,
        int Changed = 0,
        int Attempted = 0,
        int Failed = 0,
        string? Detail = null);
}
