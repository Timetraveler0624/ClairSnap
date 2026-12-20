using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ClairSnap;

/// <summary>
/// 贴图：把截图钉在屏幕最上层。
/// 拖动移动；滚轮缩放；Ctrl + 滚轮调透明度；右上角 ×、双击或 Esc 关闭；右键菜单里有复制、保存、关闭全部。
/// </summary>
sealed class PinForm : Form
{
    readonly Bitmap image;
    readonly Settings settings;
    float zoom = 1f;
    Point dragFrom;
    bool dragging;
    string? badge;
    readonly System.Windows.Forms.Timer badgeTimer = new() { Interval = 900 };
    Font? badgeFont;
    // 右上角的关闭按钮：鼠标进到贴图里才出现。
    bool hover, hoverClose, pressClose;

    public PinForm(Bitmap image, Rectangle onScreen, Settings settings)
    {
        this.image = image;
        this.settings = settings;

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        Text = L.T("贴图 · ClairSnap", "Pin · ClairSnap");
        Icon = Ui.AppIcon;
        Bounds = onScreen;
        Cursor = Cursors.SizeAll;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);

        badgeTimer.Tick += (_, _) => { badgeTimer.Stop(); badge = null; Invalidate(); };
        ContextMenuStrip = BuildMenu();
    }

    // 系统自带的窗口投影，让贴图从背景里浮起来一点。
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(L.T("复制", "Copy"), null, (_, _) => Copy());
        menu.Items.Add(L.T("保存…", "Save…"), null, (_, _) => Save());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("原始大小", "Actual size"), null, (_, _) => SetZoom(1f, new Point(Width / 2, Height / 2)));
        var opacity = new ToolStripMenuItem(L.T("透明度", "Opacity"));
        foreach (var v in new[] { 100, 80, 60, 40 })
        {
            var item = new ToolStripMenuItem($"{v}%", null, (_, _) => SetOpacity(v / 100.0));
            opacity.DropDownItems.Add(item);
        }
        opacity.DropDownOpening += (_, _) =>
        {
            foreach (ToolStripMenuItem i in opacity.DropDownItems)
                i.Checked = i.Text == $"{(int)Math.Round(Opacity * 100)}%";
        };
        menu.Items.Add(opacity);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("关闭", "Close"), null, (_, _) => Close());
        var closeAll = new ToolStripMenuItem(L.T("关闭全部贴图", "Close all pins"), null, (_, _) => CloseAll());
        menu.Items.Add(closeAll);
        menu.Opening += (_, _) => closeAll.Visible = Application.OpenForms.OfType<PinForm>().Count() > 1;
        return menu;
    }

    public static void CloseAll()
    {
        foreach (var p in Application.OpenForms.OfType<PinForm>().ToList()) p.Close();
    }

    Rectangle CloseRect
    {
        get
        {
            float s = DeviceDpi / 96f;
            int size = Math.Min((int)(22 * s), Math.Min(Width, Height) / 3);
            int m = (int)(6 * s);
            return new Rectangle(Width - size - m, m, size, size);
        }
    }

    void DrawClose(Graphics g)
    {
        var r = CloseRect;
        if (r.Width < 10) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(Color.FromArgb(hoverClose ? 235 : 150, Ui.Ink)))
            g.FillEllipse(brush, r);
        float c = r.Width * 0.18f;
        float x0 = r.Left + r.Width / 2f, y0 = r.Top + r.Height / 2f;
        using var pen = new Pen(Ui.Light, Math.Max(1.4f, r.Width / 14f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, x0 - c, y0 - c, x0 + c, y0 + c);
        g.DrawLine(pen, x0 - c, y0 + c, x0 + c, y0 - c);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var all = ClientRectangle;
        if (zoom == 1f)
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(image, all, all, GraphicsUnit.Pixel);
        }
        else
        {
            g.InterpolationMode = zoom < 1f ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, all, new Rectangle(Point.Empty, image.Size), GraphicsUnit.Pixel);
        }
        g.CompositingMode = CompositingMode.SourceOver;

        // 一圈细边，贴在浅色背景上也分得清边界。
        using (var pen = new Pen(Color.FromArgb(90, 128, 128, 128)))
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

        if (badge != null) DrawBadge(g);
        if (hover) DrawClose(g);
    }

    void DrawBadge(Graphics g)
    {
        float s = DeviceDpi / 96f;
        badgeFont ??= new Font(Ui.FontFamily, 12f * s, FontStyle.Regular, GraphicsUnit.Pixel);
        var size = TextRenderer.MeasureText(g, badge, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
        int padX = (int)(8 * s), padY = (int)(4 * s), m = (int)(6 * s);
        var box = new Rectangle(m, m, size.Width + padX * 2, size.Height + padY * 2);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(Color.FromArgb(220, Ui.Ink)))
        using (var path = Ui.RoundRect(box, 5 * s))
            g.FillPath(brush, path);
        TextRenderer.DrawText(g, badge, badgeFont, box, Ui.Light, Ui.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    void ShowBadge(string text)
    {
        badge = text;
        badgeTimer.Stop();
        badgeTimer.Start();
        Invalidate();
    }

    // ───────────── 缩放与透明度 ─────────────

    /// <summary>以 pivot（窗口内坐标）为不动点缩放：鼠标指着哪里，哪里就停在鼠标下。</summary>
    void SetZoom(float value, Point pivot)
    {
        value = Math.Clamp(value, 0.1f, 8f);
        if (Math.Abs(value - 1f) < 0.04f) value = 1f;
        int w = Math.Max(24, (int)Math.Round(image.Width * value));
        int h = Math.Max(24, (int)Math.Round(image.Height * value));
        float fx = Width > 0 ? pivot.X / (float)Width : 0.5f, fy = Height > 0 ? pivot.Y / (float)Height : 0.5f;
        var screenPivot = PointToScreen(pivot);
        zoom = value;
        Bounds = new Rectangle((int)(screenPivot.X - fx * w), (int)(screenPivot.Y - fy * h), w, h);
        ShowBadge($"{Math.Round(zoom * 100)}%");
    }

    void SetOpacity(double value)
    {
        Opacity = Math.Clamp(value, 0.2, 1.0);
        ShowBadge(L.T($"透明度 {Math.Round(Opacity * 100)}%", $"Opacity {Math.Round(Opacity * 100)}%"));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int steps = Math.Sign(e.Delta);
        if (steps == 0) return;
        if (ModifierKeys.HasFlag(Keys.Control)) SetOpacity(Opacity + steps * 0.1);
        else SetZoom(zoom * (steps > 0 ? 1.1f : 1 / 1.1f), e.Location);
    }

    // ───────────── 鼠标与键盘 ─────────────

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (hover && CloseRect.Contains(e.Location)) { pressClose = true; return; }
        dragging = true;
        dragFrom = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragging) { Location = new Point(Left + e.X - dragFrom.X, Top + e.Y - dragFrom.Y); return; }
        bool overClose = CloseRect.Contains(e.Location);
        if (!hover || overClose != hoverClose)
        {
            hover = true;
            hoverClose = overClose;
            Cursor = overClose ? Cursors.Hand : Cursors.SizeAll;
            Invalidate(CloseRect);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = hoverClose = false;
        Invalidate(CloseRect);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        dragging = false;
        if (pressClose)
        {
            pressClose = false;
            if (CloseRect.Contains(e.Location)) Close();
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && !CloseRect.Contains(e.Location)) Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyData)
        {
            case Keys.Escape: Close(); break;
            case Keys.Control | Keys.C: Copy(); break;
            case Keys.Control | Keys.S: Save(); break;
            case Keys.Control | Keys.D0: SetZoom(1f, new Point(Width / 2, Height / 2)); break;
        }
    }

    protected override void WndProc(ref Message m)
    {
        // 拖到另一块缩放不同的屏幕上时，保持截图的像素尺寸不变，不让系统帮着缩放。
        if (m.Msg == Dpi.WM_DPICHANGED) { m.Result = IntPtr.Zero; return; }
        base.WndProc(ref m);
    }

    void Copy()
    {
        if (Clip.SetImage(image)) ShowBadge(L.T("已复制", "Copied"));
    }

    void Save()
    {
        if (ImageFile.SaveWithDialog(this, image, settings)) ShowBadge(L.T("已保存", "Saved"));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            image.Dispose();
            badgeTimer.Dispose();
            badgeFont?.Dispose();
        }
        base.Dispose(disposing);
    }
}

/// <summary>“另存为”对话框 + 保存。截图遮罩和贴图共用。</summary>
static class ImageFile
{
    public static bool SaveWithDialog(IWin32Window owner, Image img, Settings settings)
    {
        var folder = settings.SaveFolderOrDefault;
        try { Directory.CreateDirectory(folder); } catch { }
        using var dlg = new SaveFileDialog
        {
            Filter = L.T("PNG 图片|*.png|JPEG 图片|*.jpg", "PNG image|*.png|JPEG image|*.jpg"),
            FileName = $"ClairSnap_{DateTime.Now:yyyyMMdd_HHmmss}.png",
            InitialDirectory = Directory.Exists(folder) ? folder : "",
            AddExtension = true,
        };
        if (dlg.ShowDialog(owner) != DialogResult.OK) return false;

        try
        {
            img.Save(dlg.FileName, dlg.FilterIndex == 2 ? ImageFormat.Jpeg : ImageFormat.Png);
        }
        catch (Exception ex)
        {
            Log.Error("save", ex);
            MessageBox.Show(owner, L.T("没存上：", "Couldn't save: ") + ex.Message, "ClairSnap", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        var chosen = Path.GetDirectoryName(dlg.FileName);
        if (!string.IsNullOrEmpty(chosen) && chosen != settings.SaveFolder)
        {
            settings.SaveFolder = chosen;
            settings.TrySave();
        }
        return true;
    }
}
