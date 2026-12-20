namespace ClairSnap;

sealed class SettingsForm : Form
{
    sealed record Item(string Value, string Label)
    {
        public override string ToString() => Label;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Settings Result { get; }
    readonly Func<Keys, Keys, string?> tryRegister;

    readonly HotkeyBox hotkeyBox = new();
    readonly HotkeyBox translateHotkeyBox = new() { AllowNone = true };
    readonly TextBox folderBox = new(), urlBox = new(), keyBox = new() { UseSystemPasswordChar = true };
    readonly CheckBox autoStartBox = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
    readonly ComboBox ocrBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox engineBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox presetBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox modelBox = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly ComboBox effortBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox langBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox uiLangBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly Label modelInfo = new() { AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(0, 0, 0, 6) };
    readonly Label engineInfo = new() { AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(0, 0, 0, 6), MaximumSize = new Size(360, 0) };
    readonly Button refreshBtn = Ui.Button("");
    readonly Button revealBtn = Ui.Button("");
    /// <summary>界面上正在显示哪个接口地址的 Key / 模型（规范化后）。</summary>
    string profileUrl = "";
    readonly TableLayoutPanel grid;
    readonly List<Control> llmRows = new();

    /// <param name="tryRegister">用新组合尝试注册两个全局快捷键，成功返回 null，失败返回原因。</param>
    public SettingsForm(Settings settings, Func<Keys, Keys, string?> tryRegister)
    {
        Result = settings;
        this.tryRegister = tryRegister;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font(Ui.FontFamily, 9.5f);
        Text = L.T("ClairSnap 设置", "ClairSnap Settings");
        Icon = Ui.AppIcon;
        BackColor = Ui.Paper;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(18, 10, 18, 14);

        grid = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));

        autoStartBox.Text = L.T("开机时自动启动", "Start with Windows");
        refreshBtn.Text = L.T("获取", "Fetch");
        var folderBtn = Ui.Button("…");
        folderBtn.Click += (_, _) => PickFolder();
        refreshBtn.Click += async (_, _) => await RefreshModelsAsync();
        revealBtn.Text = L.T("显示", "Show");
        revealBtn.Click += (_, _) =>
        {
            keyBox.UseSystemPasswordChar = !keyBox.UseSystemPasswordChar;
            revealBtn.Text = keyBox.UseSystemPasswordChar ? L.T("显示", "Show") : L.T("隐藏", "Hide");
        };

        Section(L.T("截图", "Capture"));
        Row(L.T("快捷键", "Shortcut"), hotkeyBox);
        Row(L.T("保存位置", "Save to"), Inline(folderBox, folderBtn));
        Row("", autoStartBox);

        Section(L.T("文字", "Text"));
        Row(L.T("识别语言", "OCR language"), ocrBox);
        Row(L.T("划词翻译", "Translate selection"), translateHotkeyBox);
        Row("", Hint(L.T("选中文字后按下这个快捷键。Backspace 清除。", "Select text anywhere, then press this shortcut. Backspace to clear.")));

        Section(L.T("翻译", "Translation"));
        Row(L.T("译成", "Translate to"), langBox);
        Row(L.T("翻译引擎", "Engine"), engineBox);
        Row("", engineInfo);
        llmRows.AddRange(Row(L.T("服务商", "Provider"), presetBox));
        llmRows.AddRange(Row(L.T("接口地址", "Base URL"), urlBox));
        llmRows.AddRange(Row("API Key", Inline(keyBox, revealBtn)));
        llmRows.AddRange(Row(L.T("模型", "Model"), Inline(modelBox, refreshBtn)));
        llmRows.AddRange(Row("", modelInfo));
        llmRows.AddRange(Row(L.T("思考强度", "Reasoning"), effortBox));

        Section(L.T("界面", "Interface"));
        Row(L.T("语言", "Language"), uiLangBox);

        var ok = Ui.Button(L.T("保存", "Save"), primary: true);
        var cancel = Ui.Button(L.T("取消", "Cancel"));
        ok.Click += (_, _) => Commit();
        cancel.DialogResult = DialogResult.Cancel;
        var logLink = new LinkLabel { Text = L.T("打开日志", "Open log"), AutoSize = true, Anchor = AnchorStyles.Left, LinkColor = Ui.Muted, ActiveLinkColor = Ui.Ink, Margin = new Padding(0, 14, 0, 0) };
        logLink.LinkClicked += (_, _) => OpenLog();
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0, 14, 0, 0), WrapContents = false };
        buttons.Controls.AddRange(new Control[] { cancel, ok });
        grid.Controls.Add(logLink, 0, grid.RowCount);
        grid.Controls.Add(buttons, 1, grid.RowCount);
        grid.RowCount++;

        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(grid);
        // 别让快捷键框一打开就处在录入状态。
        Shown += (_, _) => ActiveControl = ok;

        // 填入当前值
        hotkeyBox.Combo = settings.HotkeyKeys;
        translateHotkeyBox.Combo = settings.TranslateHotkeyKeys;
        folderBox.Text = settings.SaveFolderOrDefault;
        autoStartBox.Checked = AutoStart.Enabled;

        ocrBox.Items.Add(new Item("", L.T("自动", "Auto")));
        foreach (var (tag, name) in Ocr.Languages()) ocrBox.Items.Add(new Item(tag, name));
        Select(ocrBox, settings.OcrLanguage);

        langBox.Items.AddRange(Lang.All);
        langBox.SelectedItem = Lang.Find(settings.TargetLanguage) ?? Lang.All[0];

        engineBox.Items.Add(new Item(Settings.EngineFree, L.T("免费机翻（无需 Key）", "Free machine translation (no key)")));
        engineBox.Items.Add(new Item(Settings.EngineLlm, L.T("大模型（OpenAI 兼容接口）", "LLM (OpenAI-compatible API)")));
        Select(engineBox, settings.Engine ?? Settings.EngineFree);
        engineBox.SelectedIndexChanged += (_, _) => UpdateEngine();

        presetBox.Items.AddRange(Llm.Presets);
        presetBox.Items.Add(new Llm.Preset(L.T("自定义", "Custom"), ""));
        urlBox.Text = settings.BaseUrl;
        SyncPreset();
        presetBox.SelectionChangeCommitted += (_, _) =>
        {
            if (presetBox.SelectedItem is Llm.Preset { Url.Length: > 0 } p) urlBox.Text = p.Url;
            SwitchProfile();
        };
        urlBox.TextChanged += (_, _) => SyncPreset();
        // 手动改地址时，等离开输入框再换，免得每敲一个字就换一次。
        urlBox.Leave += (_, _) => SwitchProfile();

        profileUrl = Settings.NormalizeUrl(settings.BaseUrl);
        keyBox.Text = settings.ApiKey;
        FillModels(settings.Model);
        modelBox.TextChanged += (_, _) => UpdateModelInfo();

        uiLangBox.Items.Add(new Item("auto", L.T("跟随系统", "System default")));
        uiLangBox.Items.Add(new Item("zh", "中文"));
        uiLangBox.Items.Add(new Item("en", "English"));
        Select(uiLangBox, settings.UiLanguage);

        UpdateEngine();
        ResumeLayout(true);
    }

    static void Select(ComboBox box, string value) =>
        box.SelectedItem = box.Items.Cast<Item>().FirstOrDefault(i => i.Value == value) ?? box.Items[0];

    static string Value(ComboBox box) => (box.SelectedItem as Item)?.Value ?? "";

    static Label Hint(string text) => new() { Text = text, AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(0, 0, 0, 6), MaximumSize = new Size(360, 0) };

    void Section(string title)
    {
        var label = new Label
        {
            Text = title,
            AutoSize = true,
            ForeColor = Ui.Muted,
            Font = new Font(Ui.FontFamily, 9f, FontStyle.Bold),
            Margin = new Padding(0, grid.RowCount == 0 ? 4 : 16, 0, 6),
        };
        grid.Controls.Add(label, 0, grid.RowCount);
        grid.SetColumnSpan(label, 2);
        grid.RowCount++;
    }

    /// <summary>加一行，返回这一行里的控件（用来整行显示 / 隐藏）。</summary>
    Control[] Row(string label, Control input)
    {
        var controls = new List<Control>();
        if (label.Length > 0)
        {
            var l = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 14, 0) };
            grid.Controls.Add(l, 0, grid.RowCount);
            controls.Add(l);
        }
        if (input is TextBox or ComboBox) input.Margin = new Padding(0, 3, 0, 3);
        input.Dock = input is Label or CheckBox ? DockStyle.None : DockStyle.Fill;
        grid.Controls.Add(input, 1, grid.RowCount);
        controls.Add(input);
        grid.RowCount++;
        return controls.ToArray();
    }

    static Control Inline(Control main, Button side)
    {
        var p = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = Padding.Empty };
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        main.Dock = DockStyle.Fill;
        main.Margin = new Padding(0, 3, 0, 3);
        // 侧边的小按钮和输入框一样高，不把这一行撑高。
        side.AutoSize = false;
        side.Padding = Padding.Empty;
        side.Margin = new Padding(6, 3, 0, 3);
        side.Width = Math.Max(32, TextRenderer.MeasureText(side.Text, side.Font).Width + 18);
        side.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
        p.Controls.Add(main, 0, 0);
        p.Controls.Add(side, 1, 0);
        return p;
    }

    void PickFolder()
    {
        using var dlg = new FolderBrowserDialog { InitialDirectory = folderBox.Text, UseDescriptionForTitle = true, Description = L.T("截图默认保存到", "Save screenshots to") };
        if (dlg.ShowDialog(this) == DialogResult.OK) folderBox.Text = dlg.SelectedPath;
    }

    static void OpenLog()
    {
        try
        {
            Directory.CreateDirectory(Settings.Dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Settings.Dir) { UseShellExecute = true });
        }
        catch { }
    }

    // ───────────── 翻译引擎 ─────────────

    void UpdateEngine()
    {
        bool llm = Value(engineBox) == Settings.EngineLlm;
        SuspendLayout();
        foreach (var c in llmRows) c.Visible = llm;
        engineInfo.Text = llm
            ? L.T("要翻译的文字会发给你填的接口。本地模型（Ollama 等）不用填 Key。",
                  "Text to translate is sent to the endpoint you set. Local models (Ollama etc.) need no key.")
            : L.T("用微软 / 谷歌的网页翻译接口，装上就能用。要翻译的文字会发给它们。",
                  "Uses Microsoft / Google web translation. Works out of the box; text to translate is sent to them.");
        ResumeLayout(true);
    }

    void SyncPreset()
    {
        var url = urlBox.Text.Trim().TrimEnd('/');
        var match = presetBox.Items.Cast<Llm.Preset>().FirstOrDefault(p => p.Url.Length > 0 && p.Url.TrimEnd('/') == url);
        presetBox.SelectedItem = match ?? presetBox.Items[^1];
    }

    // ───────────── 每个服务商各存一份 Key 和模型 ─────────────

    /// <summary>把界面上当前的 Key / 模型记到 profileUrl 名下。</summary>
    void StashProfile()
    {
        if (profileUrl.Length == 0) return;
        Result.Providers[profileUrl] = new ProviderProfile
        {
            ApiKeyProtected = Settings.Protect(keyBox.Text.Trim()),
            Model = modelBox.Text.Trim(),
            Effort = (effortBox.SelectedItem as Item)?.Value ?? "",
            Models = Result.Models,
        };
    }

    /// <summary>接口地址变了：先把旧的那份收好，再换上新地址自己的（没有就空着）。</summary>
    void SwitchProfile()
    {
        var url = Settings.NormalizeUrl(urlBox.Text);
        if (url == profileUrl) return;
        StashProfile();
        profileUrl = url;
        var p = Result.Providers.GetValueOrDefault(url) ?? new ProviderProfile();
        keyBox.Text = Settings.Unprotect(p.ApiKeyProtected);
        Result.Models = p.Models;
        Result.Effort = p.Effort;
        effortBox.SelectedItem = null;
        FillModels(p.Model);
    }

    // ───────────── 模型与思考强度 ─────────────

    void FillModels(string current)
    {
        modelBox.Items.Clear();
        foreach (var m in Result.Models) modelBox.Items.Add(m.Id);
        if (current.Length > 0 && !modelBox.Items.Contains(current)) modelBox.Items.Add(current);
        modelBox.Text = current;
        UpdateModelInfo();
    }

    void UpdateModelInfo()
    {
        var m = Result.Models.FirstOrDefault(x => x.Id == modelBox.Text.Trim());
        modelInfo.Text = m is null ? L.T("点「获取」从接口读取模型列表", "Click Fetch to load the model list") : Describe(m);

        var keep = (effortBox.SelectedItem as Item)?.Value ?? Result.Effort;
        effortBox.Items.Clear();
        effortBox.Items.Add(new Item("", L.T("不发送（用接口默认）", "Don't send (API default)")));
        effortBox.Items.Add(new Item("none", L.T("none · 关闭思考，最快", "none · no thinking, fastest")));
        var levels = m is { EffortLevels.Count: > 0 } ? m.EffortLevels : new List<string> { "low", "medium", "high" };
        foreach (var level in levels.Where(l => l != "none"))
            effortBox.Items.Add(new Item(level, level == m?.DefaultEffort ? $"{level} · {L.T("默认", "default")}" : level));

        var match = effortBox.Items.Cast<Item>().FirstOrDefault(x => x.Value == keep);
        effortBox.SelectedItem = match ?? effortBox.Items[0];
    }

    static string Describe(ModelInfo m)
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(m.Name)) parts.Add(m.Name);
        if (m.ContextWindow is long ctx)
            parts.Add(ctx >= 1_000_000 ? L.T($"上下文 {ctx / 1048576.0:0.#}M", $"{ctx / 1048576.0:0.#}M context") : L.T($"上下文 {ctx / 1024}K", $"{ctx / 1024}K context"));
        if (m.InputModalities.Contains("image")) parts.Add(L.T("能看图", "vision"));
        return string.Join("  ·  ", parts);
    }

    async Task RefreshModelsAsync()
    {
        SwitchProfile();
        refreshBtn.Enabled = false;
        modelInfo.Text = L.T("读取中…", "Loading…");
        try
        {
            Result.Models = await Llm.ListModelsAsync(urlBox.Text, keyBox.Text.Trim(), CancellationToken.None);
            var keep = modelBox.Text.Trim();
            FillModels(Result.Models.Any(x => x.Id == keep) ? keep : Result.Models.FirstOrDefault()?.Id ?? keep);
        }
        catch (Exception ex)
        {
            modelInfo.Text = L.T("读取失败：", "Failed: ") + ex.Message;
        }
        finally
        {
            refreshBtn.Enabled = true;
        }
    }

    // ───────────── 保存 ─────────────

    bool CheckHotkey(Keys combo, bool allowNone)
    {
        if (allowNone && (combo & Keys.KeyCode) == Keys.None) return true;
        var warning = HotkeyBox.Warning(combo);
        if (warning == null) return true;
        if ((combo & Keys.KeyCode) == Keys.None)
        {
            MessageBox.Show(this, warning, L.T("快捷键", "Shortcut"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        var answer = MessageBox.Show(this, warning + L.T("\n\n还是要用它吗？", "\n\nUse it anyway?"), L.T("快捷键", "Shortcut"),
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        return answer == DialogResult.Yes;
    }

    void Commit()
    {
        SwitchProfile();
        var capture = hotkeyBox.Combo;
        var translate = translateHotkeyBox.Combo;
        if (!CheckHotkey(capture, false) || !CheckHotkey(translate, true)) return;
        if (capture == translate)
        {
            MessageBox.Show(this, L.T("截图和划词翻译不能用同一个快捷键。", "Capture and translate-selection need different shortcuts."),
                L.T("快捷键", "Shortcut"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (tryRegister(capture, translate) is string error)
        {
            MessageBox.Show(this, error, L.T("快捷键", "Shortcut"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Result.HotkeyKeys = capture;
        Result.TranslateHotkeyKeys = translate;
        Result.SaveFolder = folderBox.Text.Trim();
        Result.OcrLanguage = Value(ocrBox);
        Result.TargetLanguage = (langBox.SelectedItem as Lang)?.Code ?? Lang.DefaultTarget;
        Result.Engine = Value(engineBox);
        Result.BaseUrl = urlBox.Text.Trim();
        Result.ApiKey = keyBox.Text.Trim();
        Result.Model = modelBox.Text.Trim();
        Result.Effort = (effortBox.SelectedItem as Item)?.Value ?? "";
        StashProfile();
        Result.UiLanguage = Value(uiLangBox);
        try { AutoStart.Enabled = autoStartBox.Checked; } catch (Exception ex) { Log.Error("autostart", ex); }

        DialogResult = DialogResult.OK;
    }
}
