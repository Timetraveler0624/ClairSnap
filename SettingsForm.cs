namespace ClairSnap;

sealed class SettingsForm : Form
{
    sealed record EffortItem(string Value, string Label)
    {
        public override string ToString() => Label;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Settings Result { get; }
    readonly Func<Keys, bool> tryRegister;

    readonly HotkeyBox hotkeyBox = new();
    readonly TextBox folderBox = new(), urlBox = new(), keyBox = new() { UseSystemPasswordChar = true };
    readonly CheckBox autoStartBox = new() { Text = "开机时自动启动", AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
    readonly ComboBox modelBox = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly ComboBox effortBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox langBox = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly Label modelInfo = new() { AutoSize = true, ForeColor = Ui.Muted, Margin = new Padding(0, 0, 0, 6) };
    readonly Button refreshBtn = Ui.Button("获取");
    readonly TableLayoutPanel grid;

    /// <param name="tryRegister">用新组合尝试注册全局快捷键，被占用时返回 false。</param>
    public SettingsForm(Settings settings, Func<Keys, bool> tryRegister)
    {
        Result = settings;
        this.tryRegister = tryRegister;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font(Ui.FontFamily, 9.5f);
        Text = "ClairSnap 设置";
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

        var folderBtn = Ui.Button("…");
        folderBtn.Click += (_, _) => PickFolder();
        refreshBtn.Click += async (_, _) => await RefreshModelsAsync();

        Section("截图");
        Row("快捷键", hotkeyBox);
        Row("保存位置", Inline(folderBox, folderBtn));
        Row("", autoStartBox);
        Section("翻译");
        Row("接口地址", urlBox);
        Row("API Key", keyBox);
        Row("模型", Inline(modelBox, refreshBtn));
        Row("", modelInfo);
        Row("思考强度", effortBox);
        Row("译成", langBox);

        var ok = Ui.Button("保存", primary: true);
        var cancel = Ui.Button("取消");
        ok.Click += (_, _) => Commit();
        cancel.DialogResult = DialogResult.Cancel;
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0, 14, 0, 0), WrapContents = false };
        buttons.Controls.AddRange(new Control[] { cancel, ok });
        grid.Controls.Add(buttons, 0, grid.RowCount);
        grid.SetColumnSpan(buttons, 2);
        grid.RowCount++;

        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(grid);
        ResumeLayout(true);

        // 填入当前值
        hotkeyBox.Combo = settings.HotkeyKeys;
        folderBox.Text = settings.SaveFolder;
        autoStartBox.Checked = AutoStart.Enabled;
        urlBox.Text = settings.BaseUrl;
        keyBox.Text = settings.ApiKey;
        FillModels(settings.Model);
        modelBox.TextChanged += (_, _) => UpdateModelInfo();
        langBox.Items.AddRange(new object[] { "简体中文", "English", "日本語", "繁體中文" });
        langBox.Text = settings.TargetLanguage;
    }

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

    void Row(string label, Control input)
    {
        if (label.Length > 0)
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 14, 0) }, 0, grid.RowCount);
        if (input is TextBox or ComboBox) input.Margin = new Padding(0, 3, 0, 3);
        input.Dock = input is Label or CheckBox ? DockStyle.None : DockStyle.Fill;
        grid.Controls.Add(input, 1, grid.RowCount);
        grid.RowCount++;
    }

    static Control Inline(Control main, Button side)
    {
        var p = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = Padding.Empty };
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        main.Dock = DockStyle.Fill;
        main.Margin = new Padding(0, 3, 0, 3);
        side.Anchor = AnchorStyles.Left;
        p.Controls.Add(main, 0, 0);
        p.Controls.Add(side, 1, 0);
        return p;
    }

    void PickFolder()
    {
        using var dlg = new FolderBrowserDialog { InitialDirectory = folderBox.Text, UseDescriptionForTitle = true, Description = "截图默认保存到" };
        if (dlg.ShowDialog(this) == DialogResult.OK) folderBox.Text = dlg.SelectedPath;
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
        modelInfo.Text = m is null ? "点「获取」从接口读取模型列表和能力" : Describe(m);

        var keep = (effortBox.SelectedItem as EffortItem)?.Value ?? Result.Effort;
        effortBox.Items.Clear();
        effortBox.Items.Add(new EffortItem("", "不发送（用接口默认）"));
        effortBox.Items.Add(new EffortItem("none", "none · 关闭思考，最快"));
        var levels = m is { EffortLevels.Count: > 0 } ? m.EffortLevels : new List<string> { "low", "medium", "high" };
        foreach (var level in levels)
            effortBox.Items.Add(new EffortItem(level, level == m?.DefaultEffort ? $"{level} · 默认" : level));

        var match = effortBox.Items.Cast<EffortItem>().FirstOrDefault(x => x.Value == keep);
        effortBox.SelectedItem = match ?? effortBox.Items[1];
    }

    static string Describe(ModelInfo m)
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(m.Name)) parts.Add(m.Name);
        if (m.ContextWindow is long ctx)
            parts.Add(ctx >= 1_000_000 ? $"上下文 {ctx / 1048576.0:0.#}M" : $"上下文 {ctx / 1024}K");
        if (m.InputModalities.Contains("image")) parts.Add("能看图");
        return string.Join("  ·  ", parts);
    }

    async Task RefreshModelsAsync()
    {
        if (string.IsNullOrWhiteSpace(keyBox.Text)) { modelInfo.Text = "先填 API Key"; return; }
        refreshBtn.Enabled = false;
        modelInfo.Text = "读取中…";
        try
        {
            Result.Models = await Llm.ListModelsAsync(urlBox.Text, keyBox.Text.Trim(), CancellationToken.None);
            var keep = modelBox.Text.Trim();
            FillModels(Result.Models.Any(x => x.Id == keep) ? keep : Result.Models.FirstOrDefault()?.Id ?? keep);
        }
        catch (Exception ex)
        {
            modelInfo.Text = "读取失败：" + ex.Message;
        }
        finally
        {
            refreshBtn.Enabled = true;
        }
    }

    // ───────────── 保存 ─────────────

    void Commit()
    {
        var combo = hotkeyBox.Combo;
        var warning = HotkeyBox.Warning(combo);
        if (warning != null)
        {
            if ((combo & Keys.KeyCode) == Keys.None)
            {
                MessageBox.Show(this, warning, "快捷键", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var answer = MessageBox.Show(this, warning + "\n\n还是要用它吗？", "快捷键", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
        }
        if (!tryRegister(combo))
        {
            MessageBox.Show(this, $"「{HotkeyBox.Format(combo)}」被别的程序占用了，换一个吧。", "快捷键", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Result.HotkeyKeys = combo;
        Result.SaveFolder = folderBox.Text.Trim();
        Result.BaseUrl = urlBox.Text.Trim();
        Result.ApiKey = keyBox.Text.Trim();
        Result.Model = modelBox.Text.Trim();
        Result.Effort = (effortBox.SelectedItem as EffortItem)?.Value ?? "";
        Result.TargetLanguage = langBox.Text.Trim() is { Length: > 0 } lang ? lang : "简体中文";
        try { AutoStart.Enabled = autoStartBox.Checked; } catch { }

        DialogResult = DialogResult.OK;
    }
}
