namespace ClairSnap;

/// <summary>常驻托盘：持有快捷键，负责把截图、贴图、结果窗口、设置串起来。</summary>
sealed class TrayApp : ApplicationContext
{
    const int CaptureId = 1, TranslateId = 2;

    readonly NotifyIcon tray;
    readonly HotkeyWindow hotkeys = new();
    readonly Settings settings;
    readonly List<PinForm> pins = new();
    readonly SynchronizationContext ui;
    CaptureOverlay? overlay;
    SettingsForm? settingsForm;
    bool grabbing;

    public TrayApp()
    {
        bool firstRun = !Settings.Exists;
        settings = Settings.Load();
        L.Apply(settings.UiLanguage);
        AutoStart.RefreshPath();
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        tray = new NotifyIcon { Icon = Ui.TrayIcon, Text = "ClairSnap", Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) StartCapture(); };
        BuildMenu();

        var problem = ApplyHotkeys();
        if (problem != null) Balloon(problem);
        else if (firstRun)
        {
            settings.TrySave();
            Balloon(L.T(
                $"按 {HotkeyBox.Format(settings.HotkeyKeys)} 截图。右键这个图标可以打开设置。",
                $"Press {HotkeyBox.Format(settings.HotkeyKeys)} to capture. Right-click this icon for settings."));
        }
    }

    void BuildMenu()
    {
        var menu = new ContextMenuStrip();
        var capture = new ToolStripMenuItem(L.T("截图", "Capture"), null, (_, _) => StartCapture())
        {
            ShortcutKeyDisplayString = HotkeyBox.Format(settings.HotkeyKeys),
        };
        var translate = new ToolStripMenuItem(L.T("翻译…", "Translate…"), null, (_, _) => OpenTranslator(null))
        {
            ShortcutKeyDisplayString = (settings.TranslateHotkeyKeys & Keys.KeyCode) == Keys.None ? "" : HotkeyBox.Format(settings.TranslateHotkeyKeys),
        };
        var closePins = new ToolStripMenuItem(L.T("关闭所有贴图", "Close all pins"), null, (_, _) => { foreach (var p in pins.ToList()) p.Close(); });
        var autoStart = new ToolStripMenuItem(L.T("开机自启", "Start with Windows"), null, (_, _) => ToggleAutoStart());

        menu.Items.Add(capture);
        menu.Items.Add(translate);
        menu.Items.Add(closePins);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("设置…", "Settings…"), null, (_, _) => ShowSettings());
        menu.Items.Add(autoStart);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("退出", "Exit"), null, (_, _) => ExitThread());
        menu.Opening += (_, _) =>
        {
            autoStart.Checked = AutoStart.Enabled;
            closePins.Visible = pins.Count > 0;
        };

        var old = tray.ContextMenuStrip;
        tray.ContextMenuStrip = menu;
        old?.Dispose();
        tray.Text = $"ClairSnap · {HotkeyBox.Format(settings.HotkeyKeys)}";
    }

    /// <summary>注册两个快捷键，有冲突时返回一句说明，否则返回 null。</summary>
    string? ApplyHotkeys() => Register(settings.HotkeyKeys, settings.TranslateHotkeyKeys);

    string? Register(Keys capture, Keys translate)
    {
        var problems = new List<string>();
        if (!hotkeys.Register(CaptureId, capture, StartCapture))
            problems.Add(HotkeyBox.Format(capture));
        if (!hotkeys.Register(TranslateId, translate, TranslateSelection))
            problems.Add(HotkeyBox.Format(translate));
        if (problems.Count == 0) return null;
        var keys = string.Join(L.T("、", ", "), problems);
        return L.T($"快捷键 {keys} 被别的程序占用了。右键图标 → 设置，换一个。",
                   $"Shortcut {keys} is taken by another app. Right-click the icon → Settings to change it.");
    }

    void Balloon(string text) => tray.ShowBalloonTip(4000, "ClairSnap", text, ToolTipIcon.None);

    /// <summary>又双击了一次 exe：告诉用户它已经在托盘里了。</summary>
    public void OnSecondInstance() => ui.Post(_ => Balloon(L.T(
        $"ClairSnap 已经在托盘里运行了。按 {HotkeyBox.Format(settings.HotkeyKeys)} 截图。",
        $"ClairSnap is already running in the tray. Press {HotkeyBox.Format(settings.HotkeyKeys)} to capture.")), null);

    void StartCapture()
    {
        if (overlay != null || settingsForm != null) return;
        overlay = new CaptureOverlay(settings);
        overlay.Extract += (img, rect, translate) => ResultForm.FromImage(img, rect, settings, translate).Show();
        overlay.Pin += (img, rect) =>
        {
            var pin = new PinForm(img, rect, settings);
            pins.Add(pin);
            pin.FormClosed += (_, _) => { pins.Remove(pin); pin.Dispose(); };
            pin.Show();
        };
        overlay.FormClosed += (_, _) => { overlay?.Dispose(); overlay = null; };
        overlay.Show();
    }

    async void TranslateSelection()
    {
        if (grabbing || settingsForm != null) return;
        grabbing = true;
        try
        {
            var text = await Selection.GetSelectedTextAsync();
            OpenTranslator(text);
        }
        catch (Exception ex)
        {
            Log.Error("selection", ex);
            OpenTranslator(null);
        }
        finally { grabbing = false; }
    }

    void OpenTranslator(string? text)
    {
        // 窗口出现在鼠标旁边。
        var at = new Rectangle(Cursor.Position, new Size(1, 1));
        ResultForm.FromText(text, at, settings).Show();
    }

    void ShowSettings()
    {
        if (settingsForm != null) { settingsForm.Activate(); return; }

        // 设置期间先放开快捷键，否则录快捷键时按下去会直接触发截图。
        hotkeys.UnregisterAll();
        using (settingsForm = new SettingsForm(settings.Clone(), Register))
        {
            if (settingsForm.ShowDialog() == DialogResult.OK)
            {
                settings.CopyFrom(settingsForm.Result);
                L.Apply(settings.UiLanguage);
                if (!settings.TrySave()) Balloon(L.T("设置没存上，详情见日志。", "Couldn't save settings. See the log for details."));
            }
        }
        settingsForm = null;
        BuildMenu();
        if (ApplyHotkeys() is string problem) Balloon(problem);
    }

    void ToggleAutoStart()
    {
        try { AutoStart.Enabled = !AutoStart.Enabled; }
        catch (Exception ex)
        {
            Log.Error("autostart", ex);
            Balloon(L.T("改不了开机自启：", "Couldn't change auto-start: ") + ex.Message);
        }
    }

    protected override void ExitThreadCore()
    {
        foreach (var p in pins.ToList()) p.Close();
        tray.Visible = false;
        tray.Dispose();
        hotkeys.Dispose();
        base.ExitThreadCore();
    }
}
