namespace ClairSnap;

/// <summary>常驻托盘：持有快捷键，负责把截图、结果窗口、设置串起来。</summary>
sealed class TrayApp : ApplicationContext
{
    readonly NotifyIcon tray;
    readonly HotkeyWindow hotkey = new();
    readonly ToolStripMenuItem captureItem, autoStartItem;
    Settings settings;
    CaptureOverlay? overlay;
    SettingsForm? settingsForm;

    public TrayApp()
    {
        bool firstRun = !Settings.Exists;
        settings = Settings.Load();

        captureItem = new ToolStripMenuItem("截图", null, (_, _) => StartCapture());
        autoStartItem = new ToolStripMenuItem("开机自启", null, (_, _) => ToggleAutoStart());
        var menu = new ContextMenuStrip();
        menu.Items.Add(captureItem);
        menu.Items.Add("设置…", null, (_, _) => ShowSettings());
        menu.Items.Add(autoStartItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => autoStartItem.Checked = AutoStart.Enabled;

        tray = new NotifyIcon { Icon = Ui.AppIcon, Text = "ClairSnap", ContextMenuStrip = menu, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) StartCapture(); };

        hotkey.Pressed += StartCapture;
        bool ok = ApplyHotkey();

        if (firstRun)
        {
            try { settings.Save(); } catch { }
            if (ok) Balloon($"按 {HotkeyBox.Format(settings.HotkeyKeys)} 截图。右键这个图标可以打开设置。");
        }
    }

    bool ApplyHotkey()
    {
        var keys = settings.HotkeyKeys;
        captureItem.ShortcutKeyDisplayString = HotkeyBox.Format(keys);
        tray.Text = $"ClairSnap · {HotkeyBox.Format(keys)}";
        if (hotkey.Register(keys)) return true;
        Balloon($"快捷键 {HotkeyBox.Format(keys)} 被别的程序占用了。右键图标 → 设置，换一个。");
        return false;
    }

    void Balloon(string text) => tray.ShowBalloonTip(4000, "ClairSnap", text, ToolTipIcon.None);

    void StartCapture()
    {
        if (overlay != null || settingsForm != null) return;
        overlay = new CaptureOverlay(settings);
        overlay.Extract += (img, rect, translate) => new ResultForm(img, rect, settings, translate).Show();
        overlay.FormClosed += (_, _) => { overlay?.Dispose(); overlay = null; };
        overlay.Show();
    }

    void ShowSettings()
    {
        if (settingsForm != null) { settingsForm.Activate(); return; }

        // 设置期间先放开快捷键，否则录快捷键时按下去会直接触发截图。
        hotkey.Unregister();
        using (settingsForm = new SettingsForm(settings.Clone(), keys => hotkey.Register(keys)))
        {
            if (settingsForm.ShowDialog() == DialogResult.OK)
            {
                settings = settingsForm.Result;
                try { settings.Save(); } catch (Exception ex) { Balloon("设置没存上：" + ex.Message); }
            }
        }
        settingsForm = null;
        ApplyHotkey();
    }

    void ToggleAutoStart()
    {
        try { AutoStart.Enabled = !AutoStart.Enabled; }
        catch (Exception ex) { Balloon("改不了开机自启：" + ex.Message); }
    }

    protected override void ExitThreadCore()
    {
        tray.Visible = false;
        tray.Dispose();
        hotkey.Dispose();
        base.ExitThreadCore();
    }
}
