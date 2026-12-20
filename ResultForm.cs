namespace ClairSnap;

/// <summary>
/// 提取文字 / 翻译的结果窗口。两种来源：截图（先 OCR）或划词（直接拿到文字）。
/// 原文可编辑，改完按「翻译」或 Ctrl+Enter 重翻。
/// </summary>
sealed class ResultForm : Form
{
    readonly Bitmap? image;
    readonly Settings settings;
    readonly Rectangle anchor;
    readonly bool translateMode;
    readonly CancellationTokenSource cts = new();

    readonly TableLayoutPanel layout;
    readonly TextBox src, dst;
    readonly Panel dstWrap;
    readonly Label status;
    readonly Button translateBtn;
    bool translating;

    /// <summary>截图来源：先识别文字，translate 为真时接着翻译。</summary>
    public static ResultForm FromImage(Bitmap image, Rectangle anchor, Settings settings, bool translate) =>
        new(image, null, anchor, settings, translate);

    /// <summary>划词来源：text 为空时给一个空窗口，可以直接粘贴或输入。</summary>
    public static ResultForm FromText(string? text, Rectangle anchor, Settings settings) =>
        new(null, text ?? "", anchor, settings, true);

    ResultForm(Bitmap? image, string? text, Rectangle anchor, Settings settings, bool translate)
    {
        this.image = image;
        this.anchor = anchor;
        this.settings = settings;
        translateMode = translate;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font(Ui.FontFamily, 10f);
        Text = translate ? L.T("翻译 · ClairSnap", "Translate · ClairSnap") : L.T("提取文字 · ClairSnap", "Text · ClairSnap");
        Icon = Ui.AppIcon;
        BackColor = Ui.Paper;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        KeyPreview = true;
        MinimumSize = new Size(360, 220);
        int w = settings.ResultWidth >= 360 ? settings.ResultWidth : 520;
        int h = settings.ResultHeight >= 220 ? settings.ResultHeight : 440;
        ClientSize = new Size(w, translate ? h : Math.Min(h, 280));

        src = Box();
        if (text != null) src.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
        dst = Box();
        dst.ReadOnly = true;
        dst.PlaceholderText = L.T("译文会出现在这里", "The translation will appear here");

        var srcWrap = Wrap(src);
        dstWrap = Wrap(dst);
        dstWrap.Visible = translate;

        status = new Label { AutoSize = true, ForeColor = Ui.Muted, Anchor = AnchorStyles.Left, Margin = new Padding(2, 0, 0, 0) };

        var copySrc = Ui.Button(L.T("复制原文", "Copy source"));
        translateBtn = Ui.Button(L.T("翻译", "Translate"));
        var copyDst = Ui.Button(L.T("复制译文", "Copy translation"), primary: true);
        copySrc.Click += (_, _) => CopyText(src.Text, L.T("原文已复制", "Source copied"));
        translateBtn.Click += async (_, _) => await TranslateAsync();
        copyDst.Click += (_, _) => CopyText(dst.Text, L.T("译文已复制", "Translation copied"));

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
        Activate();
        src.Select(0, 0); // 获得焦点时不要全选原文
        try
        {
            if (image != null)
            {
                status.Text = L.T("识别中…", "Recognizing…");
                string text = await Ocr.RecognizeAsync(image, settings.OcrLanguage);
                if (IsDisposed) return;
                src.Text = text;
                if (string.IsNullOrWhiteSpace(text))
                {
                    status.Text = L.T("没认出文字", "No text found");
                    return;
                }
                status.Text = L.T($"{CountChars(text)} 字", $"{CountChars(text)} characters");
                src.SelectionStart = 0;
            }
            if (translateMode && src.Text.Trim().Length > 0) await TranslateAsync();
            else if (image == null)
            {
                status.Text = L.T("没取到选中的文字。粘贴或输入后按 Ctrl+Enter 翻译", "Nothing selected. Paste or type, then Ctrl+Enter");
                src.Focus();
            }
        }
        catch (Exception ex)
        {
            Log.Error("ocr", ex);
            if (!IsDisposed) status.Text = L.T("识别失败：", "Recognition failed: ") + ex.Message;
        }
    }

    static int CountChars(string s) => s.Count(c => !char.IsWhiteSpace(c));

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

        ShowTranslation();
        dst.Clear();
        translating = true;
        translateBtn.Enabled = false;
        string busy = L.T("翻译中…", "Translating…"), thinking = L.T("思考中…", "Thinking…");
        status.Text = busy;
        try
        {
            var engine = await Translator.RunAsync(text, settings, new TranslateCallbacks(
                OnText: piece =>
                {
                    if (IsDisposed) return;
                    if (status.Text != busy) status.Text = busy;
                    dst.AppendText(piece.Replace("\r\n", "\n").Replace("\n", "\r\n"));
                },
                OnThinking: () => { if (!IsDisposed && status.Text != thinking) status.Text = thinking; }),
                cts.Token);
            if (!IsDisposed) status.Text = L.T("完成", "Done") + " · " + engine;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested) { }
        catch (OperationCanceledException)
        {
            if (!IsDisposed) status.Text = L.T("翻译超时了", "Translation timed out");
        }
        catch (Exception ex)
        {
            Log.Error("translate", ex);
            if (!IsDisposed) status.Text = L.T("翻译失败：", "Translation failed: ") + ex.Message;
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
        status.Text = Clip.SetText(text) ? done : L.T("剪贴板被占用，没复制上", "Clipboard is busy, not copied");
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyData == Keys.Escape) Close();
        else if (e.KeyData == (Keys.Control | Keys.Enter)) { e.SuppressKeyPress = true; _ = TranslateAsync(); }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // 记住窗口大小（只记带译文的窗口，那是用户真正会去拖的）。存成 96 DPI 下的逻辑像素。
        if ((translateMode || dstWrap.Visible) && WindowState == FormWindowState.Normal)
        {
            float s = DeviceDpi / 96f;
            int w = (int)(ClientSize.Width / s), h = (int)(ClientSize.Height / s);
            if (w != settings.ResultWidth || h != settings.ResultHeight)
            {
                settings.ResultWidth = w;
                settings.ResultHeight = h;
                settings.TrySave();
            }
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        cts.Cancel();
        image?.Dispose();
        base.OnFormClosed(e);
    }
}
