namespace ClairSnap;

/// <summary>提取文字 / 翻译的结果窗口。原文可编辑，改完再翻译。</summary>
sealed class ResultForm : Form
{
    readonly Bitmap image;
    readonly Settings settings;
    readonly Rectangle anchor;
    readonly bool autoTranslate;
    readonly CancellationTokenSource cts = new();

    readonly TableLayoutPanel layout;
    readonly TextBox src, dst;
    readonly Panel dstWrap;
    readonly Label status;
    readonly Button translateBtn;
    bool translating;

    public ResultForm(Bitmap image, Rectangle anchor, Settings settings, bool translate)
    {
        this.image = image;
        this.anchor = anchor;
        this.settings = settings;
        autoTranslate = translate;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font(Ui.FontFamily, 10f);
        Text = translate ? "翻译 · ClairSnap" : "提取文字 · ClairSnap";
        Icon = Ui.AppIcon;
        BackColor = Ui.Paper;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        KeyPreview = true;
        MinimumSize = new Size(360, 220);
        ClientSize = new Size(520, translate ? 440 : 280);

        src = Box();
        dst = Box();
        dst.ReadOnly = true;
        dst.PlaceholderText = "译文会出现在这里";

        var srcWrap = Wrap(src);
        dstWrap = Wrap(dst);
        dstWrap.Visible = translate;

        status = new Label { AutoSize = true, ForeColor = Ui.Muted, Anchor = AnchorStyles.Left, Margin = new Padding(2, 0, 0, 0) };

        var copySrc = Ui.Button("复制原文");
        translateBtn = Ui.Button("翻译");
        var copyDst = Ui.Button("复制译文", primary: true);
        copySrc.Click += (_, _) => CopyText(src.Text, "原文已复制");
        translateBtn.Click += async (_, _) => await TranslateAsync();
        copyDst.Click += (_, _) => CopyText(dst.Text, "译文已复制");

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = Padding.Empty, Anchor = AnchorStyles.Right };
        buttons.Controls.AddRange(new Control[] { copySrc, translateBtn, copyDst });

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 4, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(status, 0, 0);
        footer.Controls.Add(buttons, 1, 0);

        layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(translate ? new RowStyle(SizeType.Percent, 50) : new RowStyle(SizeType.Absolute, 0));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(srcWrap, 0, 0);
        layout.Controls.Add(dstWrap, 0, 1);
        layout.Controls.Add(footer, 0, 2);
        Controls.Add(layout);
        ResumeLayout(false);
    }

    static TextBox Box() => new()
    {
        Multiline = true,
        BorderStyle = BorderStyle.None,
        ScrollBars = ScrollBars.Vertical,
        BackColor = Color.White,
        Dock = DockStyle.Fill,
        Font = new Font(Ui.FontFamily, 10.5f),
    };

    static Panel Wrap(Control inner)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10, 8, 6, 8), Margin = new Padding(0, 0, 0, 8) };
        p.Controls.Add(inner);
        return p;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // 放在选区旁边：优先右侧，其次下方，最后夹回屏幕工作区内。
        var area = Screen.FromRectangle(anchor).WorkingArea;
        int gap = (int)(12 * DeviceDpi / 96f);
        var p = new Point(anchor.Right + gap, anchor.Top);
        if (p.X + Width > area.Right) p = new Point(anchor.Left, anchor.Bottom + gap);
        p.X = Math.Clamp(p.X, area.Left, Math.Max(area.Left, area.Right - Width));
        p.Y = Math.Clamp(p.Y, area.Top, Math.Max(area.Top, area.Bottom - Height));
        Location = p;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        status.Text = "识别中…";
        try
        {
            src.Text = await Ocr.RecognizeAsync(image);
        }
        catch (Exception ex)
        {
            status.Text = "识别失败：" + ex.Message;
            return;
        }
        if (IsDisposed) return;
        if (string.IsNullOrWhiteSpace(src.Text))
        {
            status.Text = "没认出文字";
            return;
        }
        status.Text = $"{src.Text.Replace("\r\n", "").Length} 字";
        src.SelectionStart = 0;
        if (autoTranslate) await TranslateAsync();
    }

    void ShowTranslation()
    {
        if (dstWrap.Visible) return;
        dstWrap.Visible = true;
        layout.RowStyles[1] = new RowStyle(SizeType.Percent, 50);
        var area = Screen.FromControl(this).WorkingArea;
        Height = Math.Min(Height + (int)(180 * DeviceDpi / 96f), area.Height);
        if (Bottom > area.Bottom) Top = Math.Max(area.Top, area.Bottom - Height);
    }

    async Task TranslateAsync()
    {
        if (translating) return;
        var text = src.Text.Trim();
        if (text.Length == 0) return;
        if (string.IsNullOrEmpty(settings.ApiKey))
        {
            status.Text = "还没填 API Key：右键托盘图标 → 设置";
            return;
        }

        ShowTranslation();
        dst.Clear();
        translating = true;
        translateBtn.Enabled = false;
        status.Text = "翻译中…";
        try
        {
            await Llm.TranslateAsync(text, settings,
                onText: piece =>
                {
                    if (status.Text != "翻译中…") status.Text = "翻译中…";
                    dst.AppendText(piece.Replace("\r\n", "\n").Replace("\n", "\r\n"));
                },
                onThinking: () => { if (status.Text != "思考中…") status.Text = "思考中…"; },
                cts.Token);
            status.Text = "完成";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (!IsDisposed) status.Text = "翻译失败：" + ex.Message;
        }
        finally
        {
            translating = false;
            if (!IsDisposed) translateBtn.Enabled = true;
        }
    }

    void CopyText(string text, string done)
    {
        if (string.IsNullOrEmpty(text)) return;
        Clipboard.SetText(text);
        status.Text = done;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyData == Keys.Escape) Close();
        else if (e.KeyData == (Keys.Control | Keys.Enter)) { e.SuppressKeyPress = true; _ = TranslateAsync(); }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        cts.Cancel();
        image.Dispose();
        base.OnFormClosed(e);
    }
}
